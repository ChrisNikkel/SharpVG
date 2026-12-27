namespace SharpVG

open System.Text

type PathPositioning =
    | Relative
    | Absolute

type EllipticalArcPathParameters =
    {
        Radius: Point
        RotationXAxis: float
        LargeArc: bool
        Sweep: bool
        Point: Point
    }

type ParameterizedPathPart =
    | HorizontalLineTo of Length seq
    | VerticalLineTo of Length seq
    | MoveTo of Point seq
    | LineTo of Point seq
    | CubicBezierCurveTo of (Point * Point * Point) seq
    | SmoothCubicBezierCurveTo of (Point * Point) seq
    | QuadraticBezierCurveTo of (Point * Point) seq
    | SmoothQuadraticBezierCurveTo of Point seq
    | EllipticalArcCurveTo of EllipticalArcPathParameters seq

type PathPart =
    | RelativePathPart of PathPositioning * ParameterizedPathPart
    | ClosePath

type Path =
    {
        PathParts: PathPart seq
    }
with
    static member ToDataString path =
        let sb = StringBuilder()
        let mutable firstPart = true
        for part in path.PathParts do
            if not firstPart then
                sb.Append(' ') |> ignore
            firstPart <- false
            match part with
            | ClosePath ->
                sb.Append('Z') |> ignore
            | RelativePathPart (positioning, parameters) ->
                let letter =
                    match parameters with
                    | MoveTo _ -> if positioning = Absolute then 'M' else 'm'
                    | LineTo _ -> if positioning = Absolute then 'L' else 'l'
                    | HorizontalLineTo _ -> if positioning = Absolute then 'H' else 'h'
                    | VerticalLineTo _ -> if positioning = Absolute then 'V' else 'v'
                    | CubicBezierCurveTo _ -> if positioning = Absolute then 'C' else 'c'
                    | SmoothCubicBezierCurveTo _ -> if positioning = Absolute then 'S' else 's'
                    | QuadraticBezierCurveTo _ -> if positioning = Absolute then 'Q' else 'q'
                    | SmoothQuadraticBezierCurveTo _ -> if positioning = Absolute then 'T' else 't'
                    | EllipticalArcCurveTo _ -> if positioning = Absolute then 'A' else 'a'
                sb.Append(letter) |> ignore
                let mutable firstParam = true
                match parameters with
                | HorizontalLineTo lengths
                | VerticalLineTo lengths ->
                    for len in lengths do
                        if not firstParam then sb.Append(' ') |> ignore
                        firstParam <- false
                        Length.appendTo sb len
                | MoveTo points
                | LineTo points
                | SmoothQuadraticBezierCurveTo points ->
                    for pt in points do
                        if not firstParam then sb.Append(' ') |> ignore
                        firstParam <- false
                        Point.appendTo sb pt
                | QuadraticBezierCurveTo pointPairs
                | SmoothCubicBezierCurveTo pointPairs ->
                    for p1, p2 in pointPairs do
                        if not firstParam then sb.Append(' ') |> ignore
                        firstParam <- false
                        Point.appendTo sb p1
                        sb.Append(' ') |> ignore
                        Point.appendTo sb p2
                | CubicBezierCurveTo pointTriplets ->
                    for p1, p2, p3 in pointTriplets do
                        if not firstParam then sb.Append(' ') |> ignore
                        firstParam <- false
                        Point.appendTo sb p1
                        sb.Append(' ') |> ignore
                        Point.appendTo sb p2
                        sb.Append(' ') |> ignore
                        Point.appendTo sb p3
                | EllipticalArcCurveTo arcParams ->
                    for ap in arcParams do
                        if not firstParam then sb.Append(' ') |> ignore
                        firstParam <- false
                        Point.appendTo sb ap.Radius
                        sb.Append(' ').Append(string ap.RotationXAxis).Append(' ')
                          .Append(if ap.LargeArc then '1' else '0')
                          .Append(',')
                          .Append(if ap.Sweep then '1' else '0')
                          .Append(' ') |> ignore
                        Point.appendTo sb ap.Point
        sb.ToString()

    static member ToTag path =
        Tag.create "path"
            |> Tag.withAttribute (Attribute.createXML "d" (path |> Path.ToDataString))

    override this.ToString() =
        this |> Path.ToTag |> Tag.toString

module Path =

    let empty = { PathParts = AppendSeq.empty }

    let addHorizontalLinesTo pathPositioning lengths path =
        { path with PathParts = AppendSeq.appendOne (RelativePathPart(pathPositioning, HorizontalLineTo(lengths))) path.PathParts }

    let addHorizontalLineTo pathPositioning length path =
        addHorizontalLinesTo pathPositioning [| length |] path

    let addVerticalLinesTo pathPositioning lengths path =
        { path with PathParts = AppendSeq.appendOne (RelativePathPart(pathPositioning, VerticalLineTo(lengths))) path.PathParts }

    let addVerticalLineTo pathPositioning length path =
        addVerticalLinesTo pathPositioning [| length |] path

    let addMovesTo pathPositioning points path =
        { path with PathParts = AppendSeq.appendOne (RelativePathPart(pathPositioning, MoveTo(points))) path.PathParts }

    let addMoveTo pathPositioning point path =
        addMovesTo pathPositioning [| point |] path

    let addLinesTo pathPositioning points path =
        { path with PathParts = AppendSeq.appendOne (RelativePathPart(pathPositioning, LineTo(points))) path.PathParts }

    let addLineTo pathPositioning point path =
        addLinesTo pathPositioning [| point |] path

    let addSmoothCubicBezierCurvesTo pathPositioning pointPairs path =
        { path with PathParts = AppendSeq.appendOne (RelativePathPart(pathPositioning, SmoothCubicBezierCurveTo(pointPairs))) path.PathParts }

    let addSmoothCubicBezierCurveTo pathPositioning point1 point2 path =
        addSmoothCubicBezierCurvesTo pathPositioning [| (point1, point2) |] path

    let addCubicBezierCurvesTo pathPositioning pointTriplets path =
        { path with PathParts = AppendSeq.appendOne (RelativePathPart(pathPositioning, CubicBezierCurveTo(pointTriplets))) path.PathParts }

    let addCubicBezierCurveTo pathPositioning point1 point2 point3 path =
        addCubicBezierCurvesTo pathPositioning [| (point1, point2, point3) |] path

    let addQuadraticBezierCurvesTo pathPositioning pointPairs path =
        { path with PathParts = AppendSeq.appendOne (RelativePathPart(pathPositioning, QuadraticBezierCurveTo(pointPairs))) path.PathParts }

    let addQuadraticBezierCurveTo pathPositioning point1 point2 path =
        addQuadraticBezierCurvesTo pathPositioning [| (point1, point2) |] path

    let addSmoothQuadraticBezierCurvesTo pathPositioning points path =
        { path with PathParts = AppendSeq.appendOne (RelativePathPart(pathPositioning, SmoothQuadraticBezierCurveTo(points))) path.PathParts }

    let addSmoothQuadraticBezierCurveTo pathPositioning point path =
        addSmoothQuadraticBezierCurvesTo pathPositioning [| point |] path

    let addEllipticalArcCurvesTo pathPositioning ellipticalArcPathParameters path =
        { path with PathParts = AppendSeq.appendOne (RelativePathPart(pathPositioning, EllipticalArcCurveTo(ellipticalArcPathParameters))) path.PathParts }

    let addEllipticalArcCurveTo pathPositioning radius rotationXAxis largeArc sweep point path =
        addEllipticalArcCurvesTo pathPositioning [| { Radius = radius; RotationXAxis = rotationXAxis; LargeArc = largeArc; Sweep = sweep; Point = point } |] path

    let addClosePath path =
        { path with PathParts = AppendSeq.appendOne ClosePath path.PathParts }

    let toAttribute path =
        Attribute.createXML "path" (path |> Path.ToDataString)

    let toTag =
        Path.ToTag

    let toString (path : Path) =
        path.ToString()
