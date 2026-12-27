/// A hiking trail that draws itself across a contour map while a hiker follows it.
module Gallery.TrailMap

open SharpVG
open Gallery.Common

type Settings =
    {
        /// Points the trail passes through, in map coordinates. The flag marks the last one.
        Waypoints: (float * float) list
        /// Seconds for one walk along the trail.
        Duration: float
    }

let defaults =
    {
        Waypoints = [ 36.0, 292.0; 176.0, 184.0; 286.0, 156.0; 380.0, 92.0 ]
        Duration = 6.0
    }

let width, height = 480, 320

let private sand = Color.ofHex 0xf4ecd8
let private contourGreen = Color.ofHex 0x8fae7e
let private lakeBlue = Color.ofHex 0x9cc9e0
let private trailBrown = Color.ofHex 0x8a4b2a
let private hikerRed = Color.ofHex 0xd6453d
let private peakX, peakY = 380.0, 92.0

let private contours =
    [ 1 .. 5 ]
    |> List.map (fun ring ->
        let ringSize = float ring
        let center = Point.ofFloats (peakX, peakY)
        let radius = Point.ofFloats (34.0 * ringSize, 22.0 * ringSize)
        let opacity = 1.0 - 0.14 * ringSize
        let style = strokeOnly contourGreen 1.5 |> Style.withOpacity opacity
        Ellipse.create center radius |> Element.createWithStyle style)

let private lake =
    let center = Point.ofFloats (330.0, 258.0)
    let radius = Point.ofFloats (62.0, 26.0)
    let style = Style.createWithFill lakeBlue
    Ellipse.create center radius |> Element.createWithStyle style

let private background =
    let position = Point.origin
    let area = Area.ofInts (width, height)
    let style = Style.createWithFill sand
    Rect.create position area |> Element.createWithStyle style

let private flagAt (x: float) (y: float) =
    let poleStart = Point.ofFloats (x, y)
    let poleEnd = Point.ofFloats (x, y - 34.0)
    let poleStyle = strokeOnly trailBrown 2.0
    let pole = Line.create poleStart poleEnd |> Element.createWithStyle poleStyle
    let flagPoints = [ Point.ofFloats (x, y - 34.0); Point.ofFloats (x + 24.0, y - 27.0); Point.ofFloats (x, y - 20.0) ]
    let pivotX = Length.ofFloat x
    let pivotY = Length.ofFloat (y - 27.0)
    let waves = [ 0.0; -10.0; 0.0 ] |> List.map (fun angle -> Transform.createRotate angle pivotX pivotY)
    let wave =
        Animation.createTransformWithValues (loop 1.6) waves
        |> Animation.withKeySplines [ easeInOut; easeInOut ]
        |> Animation.withKeyTimes [ 0.0; 0.5; 1.0 ]
    let flagStyle = Style.createWithFill hikerRed
    let flag = Polygon.ofList flagPoints |> Element.createWithStyle flagStyle |> Element.withAnimation wave
    [ pole; flag ]

let private waypointMarker (x: float, y: float) =
    let center = Point.ofFloats (x, y)
    let radius = Length.ofFloat 3.5
    let style = Style.createWithFill trailBrown |> Style.withOpacity 0.6
    Circle.create center radius |> Element.createWithStyle style

let render settings =
    let trail = smoothPath settings.Waypoints
    // A faint dashed route shows where the trail will go before it is drawn.
    let guide =
        let style = strokeOnly trailBrown 2.0 |> Style.withStrokeDashArray [ 4.0; 6.0 ] |> Style.withOpacity 0.35
        trail |> Element.createWithStyle style
    // The trail is drawn by animating stroke-dashoffset from 1 to 0 with pathLength="1".
    let drawnTrail =
        let reveal = Animation.createAnimation (loop settings.Duration) AttributeType.CSS "stroke-dashoffset" "1" "0"
        let style =
            strokeOnly trailBrown 4.0
            |> Style.withStrokeLinecap RoundLinecap
            |> Style.withStrokeDashArray [ 1.0 ]
            |> Style.withStrokeDashOffset 1.0
        trail |> Element.createWithStyle style |> Element.withAttribute "pathLength" "1" |> Element.withAnimation reveal
    let hiker =
        // Paced motion keeps the hiker level with the drawn line, which grows at a constant rate.
        let walk = Animation.createMotion (loop settings.Duration) trail (Some CalculationMode.Paced)
        let center = Point.origin
        let radius = Length.ofFloat 7.0
        let outlineColor = Color.ofName Colors.White
        let outlineWidth = Length.ofFloat 2.0
        let style = Style.createWithFill hikerRed |> Style.withStroke outlineColor |> Style.withStrokeWidth outlineWidth
        Circle.create center radius |> Element.createWithStyle style |> Element.withAnimation walk
    let flag =
        match List.tryLast settings.Waypoints with
        | Some (x, y) -> flagAt x y
        | None -> []
    let markers = settings.Waypoints |> List.map waypointMarker
    let route = if settings.Waypoints.Length >= 2 then [ guide; drawnTrail ] @ markers @ flag @ [ hiker ] else markers
    [ background; lake ] @ contours @ route |> Svg.ofList |> canvas width height

let demo =
    {
        Name = "trail-map"
        Title = "Trail map"
        Description = "A trail draws itself across a contour map (stroke-dashoffset with pathLength), a hiker follows it (animateMotion), and the summit flag waves with eased keySplines."
        Svg = render defaults
    }
