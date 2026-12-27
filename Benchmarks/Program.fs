module SharpVG.Benchmarks.Program

open System
open System.Globalization
open System.IO
open SharpVG.Benchmarks.Runner
open SharpVG.Benchmarks.Suites

type private CliOptions =
    {
        Filter: string option
        OutputPath: string option
        MarkdownPath: string option
        BaselinePath: string option
        UpdateBaselinePath: string option
        MaxAllocRegression: float option
        MaxTimeRegression: float option
        IterationsOverride: int option
        EnforceTimeBudgets: bool
    }

let private defaultOptions =
    {
        Filter = None
        OutputPath = None
        MarkdownPath = None
        BaselinePath = None
        UpdateBaselinePath = None
        MaxAllocRegression = None
        MaxTimeRegression = None
        IterationsOverride = None
        EnforceTimeBudgets = true
    }

let private parseFloatArg name (raw: string) =
    match Double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture) with
    | true, value when value >= 0.0 -> value
    | _ -> failwithf "Invalid numeric value for %s: %s" name raw

let private parseIntArg name (raw: string) =
    match Int32.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture) with
    | true, value when value > 0 -> value
    | _ -> failwithf "Invalid positive integer for %s: %s" name raw

let private parseArgs (argv: string array) =
    let rec loop index options =
        if index >= argv.Length then
            options
        else
            let nextValue flag =
                if index + 1 >= argv.Length then
                    failwithf "Missing value for %s" flag
                argv.[index + 1]

            match argv.[index] with
            | "--filter" ->
                loop (index + 2) { options with Filter = Some (nextValue "--filter") }
            | "--output" ->
                loop (index + 2) { options with OutputPath = Some (nextValue "--output") }
            | "--markdown" ->
                loop (index + 2) { options with MarkdownPath = Some (nextValue "--markdown") }
            | "--baseline" ->
                loop (index + 2) { options with BaselinePath = Some (nextValue "--baseline") }
            | "--update-baseline" ->
                loop (index + 2) { options with UpdateBaselinePath = Some (nextValue "--update-baseline") }
            | "--max-alloc-regression" ->
                let limit = parseFloatArg "--max-alloc-regression" (nextValue "--max-alloc-regression")
                loop (index + 2) { options with MaxAllocRegression = Some limit }
            | "--max-time-regression" ->
                let limit = parseFloatArg "--max-time-regression" (nextValue "--max-time-regression")
                loop (index + 2) { options with MaxTimeRegression = Some limit }
            | "--iterations" ->
                let count = parseIntArg "--iterations" (nextValue "--iterations")
                loop (index + 2) { options with IterationsOverride = Some count }
            | "--no-budget-check" ->
                loop (index + 1) { options with EnforceTimeBudgets = false }
            | "--help" | "-h" ->
                printfn "SharpVG Performance Benchmark Suite"
                printfn "Options:"
                printfn "  --filter <substring>           Run only benchmarks whose name contains <substring>"
                printfn "  --output <path>                Write JSON report to <path>"
                printfn "  --markdown <path>              Write Markdown summary table to <path>"
                printfn "  --baseline <path>              Compare against baseline JSON report"
                printfn "  --update-baseline <path>       Save current results as the new baseline JSON"
                printfn "  --max-alloc-regression <frac>  Fail if allocated bytes grow by more than <frac> (e.g. 0.15 = 15%%)"
                printfn "  --max-time-regression <frac>   Fail if median time grows by more than <frac> (e.g. 0.25 = 25%%)"
                printfn "  --iterations <n>               Override measured iteration count"
                printfn "  --no-budget-check              Do not fail on per-benchmark MaxTimeBudgetMs"
                Environment.Exit(0)
                options
            | unknown ->
                failwithf "Unknown argument: %s (use --help for usage)" unknown

    loop 0 defaultOptions

[<EntryPoint>]
let main argv =
    let options = parseArgs argv

    let selected =
        allBenchmarks ()
        |> List.filter (fun bench ->
            match options.Filter with
            | None -> true
            | Some pattern -> bench.Name.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0)

    if selected.IsEmpty then
        eprintfn "No benchmarks matched filter."
        1
    else
        let measurements = selected |> List.map (runCase options.IterationsOverride)
        let report = createReport measurements

        let baseline =
            options.BaselinePath
            |> Option.map (fun path ->
                if not (File.Exists(path)) then
                    failwithf "Baseline file not found: %s" path
                loadReport path)

        let regressionConfig =
            {
                MaxAllocRegression = options.MaxAllocRegression
                MaxTimeRegression = options.MaxTimeRegression
                EnforceTimeBudgets = options.EnforceTimeBudgets
            }

        let comparisons = compareAgainstBaseline regressionConfig baseline report
        printConsoleTable report comparisons

        options.OutputPath |> Option.iter (fun path -> saveReport path report)
        options.UpdateBaselinePath |> Option.iter (fun path -> saveReport path report)
        options.MarkdownPath
        |> Option.iter (fun path ->
            let dir = Path.GetDirectoryName(path)
            if not (String.IsNullOrEmpty(dir)) then
                Directory.CreateDirectory(dir) |> ignore
            File.WriteAllText(path, formatMarkdownSummary report comparisons))

        let hasFailures =
            comparisons
            |> List.exists (fun c ->
                match c.Status with
                | Failed _ -> true
                | _ -> false)

        if hasFailures then 1 else 0
