module Gallery.Common

open System
open SharpVG

/// A rendered gallery entry.
type Demo =
    {
        Name: string
        Title: string
        Description: string
        Svg: Svg
    }

let seconds (value: float) = TimeSpan.FromSeconds value

let forever = { RepeatCount = RepeatCountValue.Indefinite; RepeatDuration = None }

/// Timing that starts immediately and loops forever.
let loop (duration: float) =
    Timing.createImmediate
    |> Timing.withDuration (seconds duration)
    |> Timing.withRepetition forever

/// An ease-in-out curve for keySplines.
let easeInOut = "0.45 0 0.55 1"

/// Wrap a canvas size into an Svg with matching viewBox.
let canvas (width: int) (height: int) (svg: Svg) =
    let size = Area.ofInts (width, height)
    let viewBox = ViewBox.create Point.origin size
    svg |> Svg.withSize size |> Svg.withViewBox viewBox

/// A closed circular path (two half arcs) starting at the left edge, drawn clockwise.
let circlePath (centerX: float) (centerY: float) (radius: float) =
    let radiusPoint = Point.ofFloats (radius, radius)
    let leftPoint = Point.ofFloats (centerX - radius, centerY)
    let rightPoint = Point.ofFloats (centerX + radius, centerY)
    Path.empty
    |> Path.addMoveTo Absolute leftPoint
    |> Path.addEllipticalArcCurveTo Absolute radiusPoint 0.0 false true rightPoint
    |> Path.addEllipticalArcCurveTo Absolute radiusPoint 0.0 false true leftPoint
    |> Path.addClosePath

/// A closed elliptical path centered on (centerX, centerY).
let ellipsePath (centerX: float) (centerY: float) (radiusX: float) (radiusY: float) =
    let radiusPoint = Point.ofFloats (radiusX, radiusY)
    let leftPoint = Point.ofFloats (centerX - radiusX, centerY)
    let rightPoint = Point.ofFloats (centerX + radiusX, centerY)
    Path.empty
    |> Path.addMoveTo Absolute leftPoint
    |> Path.addEllipticalArcCurveTo Absolute radiusPoint 0.0 false true rightPoint
    |> Path.addEllipticalArcCurveTo Absolute radiusPoint 0.0 false true leftPoint
    |> Path.addClosePath

/// Stroke-only style (fill is made fully transparent).
let strokeOnly (color: Color) (width: float) =
    let penWidth = Length.ofFloat width
    Style.empty
    |> Style.withStroke color
    |> Style.withStrokeWidth penWidth
    |> Style.withFillOpacity 0.0

/// A small seeded random generator (Park-Miller). It uses float arithmetic that stays
/// exact in both .NET and JavaScript, so a demo draws the same picture in either.
type SeededRandom (seed: int) =
    let mutable state = float (max 1 (seed % 2147483646))
    /// Next value in [0, 1).
    member _.Next () =
        state <- (state * 16807.0) % 2147483647.0
        (state - 1.0) / 2147483646.0
    /// Next integer in [0, count).
    member this.NextInt (count: int) = int (this.Next () * float count) % count

/// A smooth path through the given points (Catmull-Rom converted to cubic Béziers).
let smoothPath (points: (float * float) list) =
    match points with
    | [] -> Path.empty
    | (startX, startY) :: _ ->
        let startPoint = Point.ofFloats (startX, startY)
        let anchors = Array.ofList points
        let last = anchors.Length - 1
        let at index = anchors.[max 0 (min last index)]
        [ 0 .. last - 1 ]
        |> List.fold (fun path index ->
            let (x0, y0), (x1, y1), (x2, y2), (x3, y3) = at (index - 1), at index, at (index + 1), at (index + 2)
            let control1 = Point.ofFloats (x1 + (x2 - x0) / 6.0, y1 + (y2 - y0) / 6.0)
            let control2 = Point.ofFloats (x2 - (x3 - x1) / 6.0, y2 - (y3 - y1) / 6.0)
            let endPoint = Point.ofFloats (x2, y2)
            path |> Path.addCubicBezierCurveTo Absolute control1 control2 endPoint) (Path.empty |> Path.addMoveTo Absolute startPoint)

/// Parse "#rrggbb" (as produced by an HTML color input) into a Color.
let colorOfHexString (value: string) =
    let digits = value.TrimStart '#'
    Color.ofHex (System.Convert.ToInt32 (digits, 16))
