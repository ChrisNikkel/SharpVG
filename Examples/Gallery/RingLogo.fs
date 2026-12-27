/// A ring logo: text set on a circular path turns slowly around a faceted hexagon.
module Gallery.RingLogo

open System
open SharpVG
open Gallery.Common

type Settings =
    {
        RingText: string
        Monogram: string
        Gem: Color
        Accent: Color
        /// Seconds per full turn of the ring text. Zero holds it still.
        TurnSeconds: float
    }

let defaults =
    {
        RingText = "SHARPVG • VECTOR GRAPHICS IN F# • ANIMATED • "
        Monogram = "F#"
        Gem = Color.ofHex 0x2f80ed
        Accent = Color.ofHex 0xe2574c
        TurnSeconds = 24.0
    }

let private size = 320
let private middle = float size / 2.0
let private ink = Color.ofHex 0x26304a

let private hexagon (radius: float) =
    [ 0 .. 5 ]
    |> List.map (fun corner ->
        let angle = Math.PI / 3.0 * float corner - Math.PI / 2.0
        Point.ofFloats (middle + radius * cos angle, middle + radius * sin angle))

/// Lighten (amount > 0) or darken (amount < 0) a hex color.
let private shade (color: Color) (amount: float) =
    match color with
    | Hex value ->
        let adjust channel =
            let level = float channel
            let target = if amount >= 0.0 then 255.0 else 0.0
            byte (level + (target - level) * abs amount)
        Color.ofValues (adjust ((value >>> 16) &&& 0xff), adjust ((value >>> 8) &&& 0xff), adjust (value &&& 0xff))
    | other -> other

/// Six triangles from the center to each edge, alternating shades, read as a cut gem.
let private facets gem =
    let corners = hexagon 78.0
    let center = Point.ofFloats (middle, middle)
    let amounts = [ 0.0; 0.25; -0.25; 0.15; -0.12; 0.35 ]
    List.zip3 corners (List.tail corners @ [ List.head corners ]) amounts
    |> List.map (fun (corner, nextCorner, amount) ->
        let fillColor = shade gem amount
        let style = Style.createWithFill fillColor
        Polygon.ofList [ center; corner; nextCorner ] |> Element.createWithStyle style)

let private monogram (text: string) =
    let position = Point.ofFloats (middle, middle + 16.0)
    let white = Color.ofName Colors.White
    let style = Style.createWithFill white
    let fontSize = if text.Length <= 2 then 46.0 else max 18.0 (92.0 / float text.Length)
    Text.create position text
    |> Text.withFont "Georgia, serif" fontSize
    |> Text.withFontWeight BoldWeight
    |> Text.withAnchor TextAnchor.Middle
    |> Element.createWithStyle style

let render settings =
    // The path the ring text follows lives in defs and is referenced by id.
    let ringPath = circlePath middle middle 118.0 |> Element.createWithName "ringPath"
    let ringText =
        let href = HRef.ofId "ringPath"
        let textPath = TextPath.create href settings.RingText
        let position = Point.origin
        let style = Style.createWithFill ink
        let text =
            Text.create position ""
            |> Text.withFont "Helvetica, Arial, sans-serif" 19.0
            |> Text.withFontWeight BoldWeight
            |> Text.withLetterSpacing 3.0
            |> Text.addTextPath textPath
            |> Element.createWithStyle style
        if settings.TurnSeconds > 0.0 then
            let pivot = Length.ofFloat middle
            let startAngle = Transform.createRotate 0.0 pivot pivot
            let endAngle = Transform.createRotate 360.0 pivot pivot
            let turn = Animation.createTransform (loop settings.TurnSeconds) startAngle endAngle
            text |> Element.withAnimation turn
        else
            text
    let rings =
        [ 98.0, ink, 2.0; 140.0, settings.Accent, 3.0 ]
        |> List.map (fun (radius, color, penWidth) ->
            let center = Point.ofFloats (middle, middle)
            let circleRadius = Length.ofFloat radius
            let style = strokeOnly color penWidth
            Circle.create center circleRadius |> Element.createWithStyle style)
    let definitions = SvgDefinitions.empty |> SvgDefinitions.addElement ringPath
    let elements = rings @ facets settings.Gem @ [ monogram settings.Monogram; ringText ]
    Svg.ofElementsWithDefinitions definitions elements |> canvas size size

let demo =
    {
        Name = "ring-logo"
        Title = "Ring logo"
        Description = "Text set on a circular path (textPath referencing a path in defs) turns slowly around a faceted hexagon built from six shaded triangles."
        Svg = render defaults
    }
