module SharpVG.Benchmarks.Suites

open System
open System.IO
open System.Text
open SharpVG
open SharpVG.Benchmarks.Runner

let private palette =
    [|
        Color.ofHex 0x4fa3e0
        Color.ofHex 0xf2836b
        Color.ofHex 0x2bb3a3
        Color.ofHex 0xf5c04a
        Color.ofHex 0x7a6ff0
    |]

let private buildStyledShapes (count: int) =
    let strokeColor = Color.ofName Colors.Black
    let penWidth = Length.ofInt 1
    let strokePen = Pen.createWithWidth strokeColor penWidth
    let styles =
        palette
        |> Array.map (fun fillColor -> Style.createWithPen strokePen |> Style.withFill fillColor)

    let elements =
        [
            for i in 0 .. count - 1 do
                let style = styles.[i % styles.Length]
                let x = (i % 100) * 12
                let y = (i / 100) * 12
                match i % 3 with
                | 0 ->
                    let center = Point.ofInts (x, y)
                    let radius = Length.ofInt 5
                    yield Circle.create center radius |> Element.createWithStyle style
                | 1 ->
                    let position = Point.ofInts (x, y)
                    let area = Area.ofInts (10, 8)
                    yield Rect.create position area |> Element.createWithStyle style
                | _ ->
                    let startPoint = Point.ofInts (x, y)
                    let endPoint = Point.ofInts (x + 10, y + 8)
                    yield Line.create startPoint endPoint |> Element.createWithStyle style
        ]
    let canvasArea = Area.ofInts (1200, 1200)
    let viewBox = ViewBox.create Point.origin canvasArea
    elements |> Svg.ofList |> Svg.withSize canvasArea |> Svg.withViewBox viewBox

let private buildNamedStyleSvg (count: int) =
    let strokeColor = Color.ofName Colors.Black
    let penWidth = Length.ofInt 1
    let styles =
        palette
        |> Array.mapi (fun idx fillColor ->
            let name = sprintf "cls%d" idx
            Style.createNamed fillColor strokeColor penWidth 1.0 1.0 name)

    let elements =
        [
            for i in 0 .. count - 1 do
                let style = styles.[i % styles.Length]
                let center = Point.ofInts ((i % 100) * 10, (i / 100) * 10)
                let radius = Length.ofInt 4
                yield Circle.create center radius |> Element.createWithStyle style
        ]
    elements |> Svg.ofList

let private buildGroupedTreeSvg (groupCount: int) (elementsPerGroup: int) =
    let strokeColor = Color.ofHex 0x334155
    let fillColor = Color.ofHex 0x38bdf8
    let penWidth = Length.ofInt 1
    let strokePen = Pen.createWithWidth strokeColor penWidth
    let style = Style.createWithPen strokePen |> Style.withFill fillColor

    let groups =
        [
            for g in 0 .. groupCount - 1 do
                let translateX = Length.ofInt ((g % 10) * 100)
                let translateY = Length.ofInt ((g / 10) * 100)
                let transform = Transform.createTranslate translateX |> Transform.withY translateY
                let children =
                    [
                        for e in 0 .. elementsPerGroup - 1 do
                            let position = Point.ofInts ((e % 10) * 9, (e / 10) * 9)
                            let area = Area.ofInts (7, 7)
                            yield Rect.create position area |> Element.createWithStyle style
                    ]
                let groupName = sprintf "group-%d" g
                yield
                    children
                    |> Group.ofList
                    |> Group.withName groupName
                    |> Group.withTransform transform
        ]
    groups
    |> List.fold (fun svg group -> Svg.addGroup group svg) (Svg.ofList [])

let private buildLargePolygon (pointCount: int) =
    let points =
        [
            for i in 0 .. pointCount - 1 do
                let angle = 2.0 * Math.PI * float i / float pointCount
                let radius = 400.0 + 40.0 * Math.Sin(angle * 12.0)
                let x = 500.0 + radius * Math.Cos(angle)
                let y = 500.0 + radius * Math.Sin(angle)
                yield Point.ofFloats (x, y)
        ]
    let fillColor = Color.ofHex 0x4fa3e0
    let strokeColor = Color.ofHex 0x0b1026
    let penWidth = Length.ofInt 2
    let strokePen = Pen.createWithWidth strokeColor penWidth
    let style = Style.createWithPen strokePen |> Style.withFill fillColor
    Polygon.ofList points, style

let private buildLargeSvgString (targetApproxShapes: int) =
    let sb = StringBuilder(1024 * 1024)
    sb.Append("""<svg xmlns="http://www.w3.org/2000/svg" width="1200" height="1200" viewBox="0 0 1200 1200">""") |> ignore
    sb.Append("""<defs><linearGradient id="g1" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#4fa3e0"/><stop offset="1" stop-color="#f2836b"/></linearGradient></defs>""") |> ignore
    sb.Append("""<style>.dot { stroke: #111827; stroke-width: 1; } .box { fill: #2bb3a3; }</style>""") |> ignore
    for i in 0 .. targetApproxShapes - 1 do
        let x = (i % 100) * 12
        let y = (i / 100) * 12
        if i % 2 = 0 then
            sb.Append(sprintf """<circle id="c%d" class="dot" cx="%d" cy="%d" r="5" fill="#4fa3e0"/>""" i x y) |> ignore
        else
            sb.Append(sprintf """<rect id="r%d" class="box" x="%d" y="%d" width="10" height="8" rx="2" ry="2"/>""" i x y) |> ignore
    sb.Append("</svg>") |> ignore
    sb.ToString()

let private buildMultiDocStreamBytes (docCount: int) =
    let sb = StringBuilder(docCount * 256)
    for i in 0 .. docCount - 1 do
        sb.Append("""<?xml version="1.0" encoding="utf-8"?>""") |> ignore
        sb.Append('\n') |> ignore
        sb.Append(sprintf """<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64"><circle cx="%d" cy="%d" r="12" fill="#4fa3e0"/><rect x="4" y="4" width="20" height="10" stroke="#0b1026"/></svg>""" (10 + i % 40) (10 + i % 40)) |> ignore
        sb.Append('\n') |> ignore
    Encoding.UTF8.GetBytes(sb.ToString())

let allBenchmarks () : BenchmarkCase list =
    // Pre-built fixtures outside timed loops so each benchmark isolates its target workload.
    let shapes10k = buildStyledShapes 10000
    let namedStyle5k = buildNamedStyleSvg 5000
    let groupedTree5k = buildGroupedTreeSvg 100 50
    let polygon10k, polygonStyle = buildLargePolygon 10000
    // ~14,000 shapes produces ~1.0 MB of SVG markup (matches REQUIREMENTS.md NFR-3).
    let largeSvg1MB = buildLargeSvgString 14000
    let multiDocBytes200 = buildMultiDocStreamBytes 200
    let mutateSource5k = buildStyledShapes 5000
    let newStrokeColor = Color.ofHex 0xf97316

    [
        {
            Name = "BuildAndRender.Shapes_1000"
            Category = "Render"
            Description = "Construct and render 1,000 styled shapes (circle, rect, line)"
            WarmupIterations = 3
            MeasuredIterations = 15
            MaxTimeBudgetMs = 200.0
            Action = fun () ->
                let svg = buildStyledShapes 1000
                (Svg.toString svg).Length
        }
        {
            Name = "Render.Shapes_10000"
            Category = "Render"
            Description = "Render 10,000 pre-built styled shapes to an SVG string"
            WarmupIterations = 2
            MeasuredIterations = 8
            MaxTimeBudgetMs = 1000.0
            Action = fun () ->
                (Svg.toString shapes10k).Length
        }
        {
            Name = "Render.NamedStyles_5000"
            Category = "Render"
            Description = "Render 5,000 shapes using shared named CSS styles"
            WarmupIterations = 2
            MeasuredIterations = 10
            MaxTimeBudgetMs = 800.0
            Action = fun () ->
                (Svg.toString namedStyle5k).Length
        }
        {
            Name = "Render.GroupedTree_5000"
            Category = "Render"
            Description = "Render 100 transformed groups containing 50 shapes each"
            WarmupIterations = 2
            MeasuredIterations = 10
            MaxTimeBudgetMs = 800.0
            Action = fun () ->
                (Svg.toString groupedTree5k).Length
        }
        {
            Name = "Build.Path_500Segments"
            Category = "Build"
            Description = "Build a 500-segment path via Path.addLineTo and serialize it"
            WarmupIterations = 2
            MeasuredIterations = 10
            MaxTimeBudgetMs = 400.0
            Action = fun () ->
                let startPoint = Point.ofInts (0, 0)
                let path =
                    [ 1 .. 500 ]
                    |> List.fold (fun current i ->
                        let nextPoint = Point.ofInts (i * 2, (i * 7) % 100)
                        Path.addLineTo Absolute nextPoint current) (Path.empty |> Path.addMoveTo Absolute startPoint)
                (Path.toString path).Length
        }
        {
            Name = "Render.Polygon_10000Points"
            Category = "Render"
            Description = "Serialize a 10,000-vertex polygon into SVG"
            WarmupIterations = 2
            MeasuredIterations = 10
            MaxTimeBudgetMs = 500.0
            Action = fun () ->
                polygon10k
                |> Element.createWithStyle polygonStyle
                |> Svg.ofElement
                |> Svg.toString
                |> String.length
        }
        {
            Name = "Parse.LargeSvg_1MB"
            Category = "Parse"
            Description = "Parse a ~1 MB SVG document (~14,000 elements, defs, and CSS style block)"
            WarmupIterations = 2
            MeasuredIterations = 5
            MaxTimeBudgetMs = 2500.0
            Action = fun () ->
                match SvgParser.ofString largeSvg1MB with
                | Ok result -> result.Value.Body |> Seq.length
                | Error err -> failwithf "Unexpected parse error: %s" err.Message
        }
        {
            Name = "Parse.MultiDocStream_200"
            Category = "Parse"
            Description = "Stream-parse 200 concatenated SVG documents via SvgParser.ofSeq"
            WarmupIterations = 2
            MeasuredIterations = 10
            MaxTimeBudgetMs = 600.0
            Action = fun () ->
                use stream = new MemoryStream(multiDocBytes200, writable = false)
                SvgParser.ofSeq stream
                |> Seq.sumBy (function
                    | Ok _ -> 1
                    | Error err -> failwithf "Unexpected stream parse error: %s" err.Message)
        }
        {
            Name = "Sanitize.LargeSvg_1MB"
            Category = "Security"
            Description = "Sanitize a ~1 MB SVG document via SvgParser.sanitizeString"
            WarmupIterations = 2
            MeasuredIterations = 5
            MaxTimeBudgetMs = 2000.0
            Action = fun () ->
                match SvgParser.sanitizeString largeSvg1MB with
                | Ok cleaned -> cleaned.Length
                | Error err -> failwithf "Unexpected sanitize error: %s" err.Message
        }
        {
            Name = "Mutate.MapElements_5000"
            Category = "Mutate"
            Description = "Transform 5,000 elements via Svg.mapElements and render"
            WarmupIterations = 2
            MeasuredIterations = 8
            MaxTimeBudgetMs = 1000.0
            Action = fun () ->
                let updated =
                    mutateSource5k
                    |> Svg.mapElements (fun element ->
                        let style =
                            element.Style
                            |> Option.defaultValue Style.empty
                            |> Style.withStroke newStrokeColor
                        Element.withStyle style element)
                (Svg.toString updated).Length
        }
    ]
