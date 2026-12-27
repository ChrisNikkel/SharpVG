module SharpVG.Benchmarks.Runner

open System
open System.Diagnostics
open System.IO
open System.Runtime.InteropServices
open System.Text
open System.Text.Json

type BenchmarkCase =
    {
        Name: string
        Category: string
        Description: string
        WarmupIterations: int
        MeasuredIterations: int
        MaxTimeBudgetMs: float
        Action: unit -> int
    }

type BenchmarkMeasurement =
    {
        Name: string
        Category: string
        Iterations: int
        MinMs: float
        MedianMs: float
        MeanMs: float
        P95Ms: float
        AllocatedBytes: int64
        MaxTimeBudgetMs: float
        Checksum: int
    }

type BenchmarkReport =
    {
        GeneratedUtc: string
        DotNetVersion: string
        OsDescription: string
        ProcessorCount: int
        Benchmarks: BenchmarkMeasurement list
    }

type RegressionConfig =
    {
        MaxAllocRegression: float option
        MaxTimeRegression: float option
        EnforceTimeBudgets: bool
    }

type ComparisonStatus =
    | Passed
    | Warned of string
    | Failed of string

type BenchmarkComparison =
    {
        Current: BenchmarkMeasurement
        Baseline: BenchmarkMeasurement option
        AllocDeltaFraction: float option
        TimeDeltaFraction: float option
        Status: ComparisonStatus
    }

let private round3 (value: float) = Math.Round(value, 3)

let private percentile (sorted: float array) (p: float) =
    if sorted.Length = 0 then
        0.0
    else
        let index = int (Math.Ceiling(p * float sorted.Length)) - 1
        sorted.[max 0 (min (sorted.Length - 1) index)]

let private median (sorted: float array) =
    let n = sorted.Length
    if n = 0 then
        0.0
    elif n % 2 = 1 then
        sorted.[n / 2]
    else
        (sorted.[n / 2 - 1] + sorted.[n / 2]) / 2.0

let private measureSingleOpAllocations (action: unit -> int) =
    let samples =
        [|
            for _ in 1 .. 3 do
                GC.Collect()
                GC.WaitForPendingFinalizers()
                GC.Collect()
                let before = GC.GetAllocatedBytesForCurrentThread()
                let checksum = action ()
                let after = GC.GetAllocatedBytesForCurrentThread()
                GC.KeepAlive(checksum)
                yield after - before
        |]
    Array.sortInPlace samples
    samples.[1]

let runCase (iterationOverride: int option) (bench: BenchmarkCase) : BenchmarkMeasurement =
    let warmup = max 1 bench.WarmupIterations
    let measured = iterationOverride |> Option.defaultValue (max 1 bench.MeasuredIterations)

    let mutable sink = 0
    for _ in 1 .. warmup do
        sink <- bench.Action ()

    let allocatedBytes = measureSingleOpAllocations bench.Action

    GC.Collect()
    GC.WaitForPendingFinalizers()
    GC.Collect()

    let ticksToMs = 1000.0 / float Stopwatch.Frequency
    let timings = Array.zeroCreate<float> measured

    for i in 0 .. measured - 1 do
        let startTicks = Stopwatch.GetTimestamp()
        let checksum = bench.Action ()
        let elapsedTicks = Stopwatch.GetTimestamp() - startTicks
        sink <- checksum
        timings.[i] <- float elapsedTicks * ticksToMs

    GC.KeepAlive(sink)

    Array.sortInPlace timings
    let sum = Array.sum timings
    {
        Name = bench.Name
        Category = bench.Category
        Iterations = measured
        MinMs = round3 timings.[0]
        MedianMs = round3 (median timings)
        MeanMs = round3 (sum / float measured)
        P95Ms = round3 (percentile timings 0.95)
        AllocatedBytes = allocatedBytes
        MaxTimeBudgetMs = bench.MaxTimeBudgetMs
        Checksum = sink
    }

let createReport (measurements: BenchmarkMeasurement list) : BenchmarkReport =
    {
        GeneratedUtc = DateTime.UtcNow.ToString("O")
        DotNetVersion = RuntimeInformation.FrameworkDescription
        OsDescription = RuntimeInformation.OSDescription
        ProcessorCount = Environment.ProcessorCount
        Benchmarks = measurements
    }

let private jsonOptions =
    let options = JsonSerializerOptions()
    options.WriteIndented <- true
    options

let saveReport (path: string) (report: BenchmarkReport) =
    let dir = Path.GetDirectoryName(path)
    if not (String.IsNullOrEmpty(dir)) then
        Directory.CreateDirectory(dir) |> ignore
    let json = JsonSerializer.Serialize(report, jsonOptions)
    File.WriteAllText(path, json + Environment.NewLine)

let loadReport (path: string) : BenchmarkReport =
    let json = File.ReadAllText(path)
    JsonSerializer.Deserialize<BenchmarkReport>(json, jsonOptions)

let compareAgainstBaseline (config: RegressionConfig) (baseline: BenchmarkReport option) (current: BenchmarkReport) : BenchmarkComparison list =
    let samePlatform =
        baseline
        |> Option.map (fun b -> b.OsDescription = current.OsDescription && b.ProcessorCount = current.ProcessorCount)
        |> Option.defaultValue false

    let baselineMap =
        baseline
        |> Option.map (fun b -> b.Benchmarks |> List.map (fun m -> m.Name, m) |> Map.ofList)
        |> Option.defaultValue Map.empty

    current.Benchmarks
    |> List.map (fun m ->
        let baseOpt = Map.tryFind m.Name baselineMap
        let allocDelta =
            baseOpt
            |> Option.bind (fun b ->
                if b.AllocatedBytes > 0L then
                    Some (float (m.AllocatedBytes - b.AllocatedBytes) / float b.AllocatedBytes)
                else
                    None)
        let timeDelta =
            baseOpt
            |> Option.bind (fun b ->
                if b.MedianMs > 0.0 then
                    Some ((m.MedianMs - b.MedianMs) / b.MedianMs)
                else
                    None)

        let failures = ResizeArray<string>()
        let warnings = ResizeArray<string>()

        match config.MaxAllocRegression, allocDelta with
        | Some limit, Some delta when delta > limit ->
            failures.Add(sprintf "alloc +%.1f%% (limit +%.1f%%)" (delta * 100.0) (limit * 100.0))
        | _ -> ()

        match config.MaxTimeRegression, timeDelta with
        | Some limit, Some delta when delta > limit ->
            failures.Add(sprintf "time +%.1f%% (limit +%.1f%%)" (delta * 100.0) (limit * 100.0))
        | None, Some delta when samePlatform && m.MedianMs >= 5.0 && delta > 0.35 ->
            warnings.Add(sprintf "time +%.1f%% vs baseline" (delta * 100.0))
        | _ -> ()

        if config.EnforceTimeBudgets && m.MedianMs > m.MaxTimeBudgetMs then
            failures.Add(sprintf "median %.2f ms > budget %.0f ms" m.MedianMs m.MaxTimeBudgetMs)

        let status =
            if failures.Count > 0 then
                Failed (String.concat "; " failures)
            elif warnings.Count > 0 then
                Warned (String.concat "; " warnings)
            else
                Passed

        {
            Current = m
            Baseline = baseOpt
            AllocDeltaFraction = allocDelta
            TimeDeltaFraction = timeDelta
            Status = status
        })

let formatBytes (bytes: int64) =
    if bytes >= 1024L * 1024L then
        sprintf "%.2f MB" (float bytes / (1024.0 * 1024.0))
    elif bytes >= 1024L then
        sprintf "%.1f KB" (float bytes / 1024.0)
    else
        sprintf "%d B" bytes

let formatDelta (delta: float option) =
    match delta with
    | None -> "—"
    | Some d ->
        let pct = d * 100.0
        if Math.Abs(pct) < 0.05 then "0.0%"
        elif pct > 0.0 then sprintf "+%.1f%%" pct
        else sprintf "%.1f%%" pct

let formatMarkdownSummary (report: BenchmarkReport) (comparisons: BenchmarkComparison list) : string =
    let sb = StringBuilder()
    sb.AppendLine("## SharpVG Performance Benchmarks") |> ignore
    sb.AppendLine() |> ignore
    sb.AppendLine(sprintf "- **Runtime:** %s (%d CPUs, %s)" report.DotNetVersion report.ProcessorCount report.OsDescription) |> ignore
    sb.AppendLine(sprintf "- **Recorded:** %s" report.GeneratedUtc) |> ignore
    sb.AppendLine() |> ignore
    sb.AppendLine("| Benchmark | Median (ms) | P95 (ms) | Time Δ | Budget (ms) | Allocated | Alloc Δ | Status |") |> ignore
    sb.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |") |> ignore

    for cmp in comparisons do
        let m = cmp.Current
        let statusText =
            match cmp.Status with
            | Passed -> "PASS"
            | Warned msg -> sprintf "WARN (%s)" msg
            | Failed msg -> sprintf "FAIL (%s)" msg
        sb.AppendLine(
            sprintf "| `%s` | %.2f | %.2f | %s | %.0f | %s | %s | %s |"
                m.Name
                m.MedianMs
                m.P95Ms
                (formatDelta cmp.TimeDeltaFraction)
                m.MaxTimeBudgetMs
                (formatBytes m.AllocatedBytes)
                (formatDelta cmp.AllocDeltaFraction)
                statusText)
        |> ignore

    let failures =
        comparisons
        |> List.choose (fun c ->
            match c.Status with
            | Failed msg -> Some (c.Current.Name, msg)
            | _ -> None)

    if not failures.IsEmpty then
        sb.AppendLine() |> ignore
        sb.AppendLine("### Regressions Detected") |> ignore
        for name, msg in failures do
            sb.AppendLine(sprintf "- **%s**: %s" name msg) |> ignore

    sb.ToString()

let printConsoleTable (report: BenchmarkReport) (comparisons: BenchmarkComparison list) =
    printfn "SharpVG Performance Benchmarks (%s, %d CPUs)" report.DotNetVersion report.ProcessorCount
    printfn "%-30s %9s %9s %8s %11s %8s  %s" "Benchmark" "Median" "P95" "Time Δ" "Allocated" "Alloc Δ" "Status"
    printfn "%s" (String.replicate 96 "-")
    for cmp in comparisons do
        let m = cmp.Current
        let statusText =
            match cmp.Status with
            | Passed -> "PASS"
            | Warned msg -> sprintf "WARN: %s" msg
            | Failed msg -> sprintf "FAIL: %s" msg
        printfn "%-30s %7.2fms %7.2fms %8s %11s %8s  %s"
            m.Name
            m.MedianMs
            m.P95Ms
            (formatDelta cmp.TimeDeltaFraction)
            (formatBytes m.AllocatedBytes)
            (formatDelta cmp.AllocDeltaFraction)
            statusText
