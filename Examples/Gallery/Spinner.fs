/// A loading indicator: arcs turn at different speeds while the core breathes.
module Gallery.Spinner

open System
open SharpVG
open Gallery.Common

type Settings =
    {
        Arcs: int
        Thickness: float
        /// Multiplies every animation's speed. 2.0 is twice as fast.
        Speed: float
        Colors: Color list
        ShowCore: bool
    }

let palettes =
    [
        "Tropical", [ 0x2bb3a3; 0xf2836b; 0xf5c04a; 0x7a6ff0; 0xe25c8c ]
        "Ocean", [ 0x0b4f6c; 0x01baef; 0x20bf55; 0x5fd4c4; 0x9ad1d4 ]
        "Ember", [ 0x9e2a2b; 0xe09f3e; 0xfff3b0; 0x540b0e; 0xd6483e ]
        "Mono", [ 0x22262e; 0x4a5160; 0x7a8394; 0xa9b1c0; 0xd5dae3 ]
    ]

let paletteColors name =
    palettes |> List.tryFind (fun (paletteName, _) -> paletteName = name) |> Option.map snd |> Option.defaultValue (snd palettes.Head) |> List.map Color.ofHex

let defaults =
    {
        Arcs = 3
        Thickness = 10.0
        Speed = 1.0
        Colors = paletteColors "Tropical"
        ShowCore = true
    }

let private size = 240
let private middle = float size / 2.0

/// A circle whose stroke is dashed so only part of it shows, turned by an eased rotation.
/// Arcs alternate direction, and inner arcs are shorter and faster.
let private arc settings index =
    let count = max 1 settings.Arcs
    let ringGap = 70.0 / float count
    let radius = 96.0 - ringGap * float index
    let coverage = 0.65 - 0.4 * float index / float count
    let period = (2.4 - 1.4 * float index / float count) / settings.Speed
    let clockwise = index % 2 = 0
    let color = settings.Colors.[index % settings.Colors.Length]
    let circumference = 2.0 * Math.PI * radius
    let visible = circumference * coverage
    let style =
        strokeOnly color (min settings.Thickness (ringGap * 0.8))
        |> Style.withStrokeLinecap RoundLinecap
        |> Style.withStrokeDashArray [ visible; circumference - visible ]
    let pivot = Length.ofFloat middle
    let turn = if clockwise then 360.0 else -360.0
    let startAngle = 70.0 * float index
    let angles = [ startAngle; startAngle + turn * 0.5; startAngle + turn ]
    let rotations = angles |> List.map (fun angle -> Transform.createRotate angle pivot pivot)
    let spin =
        Animation.createTransformWithValues (loop period) rotations
        |> Animation.withKeyTimes [ 0.0; 0.5; 1.0 ]
        |> Animation.withKeySplines [ easeInOut; easeInOut ]
    let center = Point.ofFloats (middle, middle)
    let circleRadius = Length.ofFloat radius
    Circle.create center circleRadius |> Element.createWithStyle style |> Element.withAnimation spin

let private core settings =
    let center = Point.ofFloats (middle, middle)
    let radius = Length.ofFloat 14.0
    let coreColor = Color.ofHex 0x37405c
    let style = Style.createWithFill coreColor
    let breathe =
        Animation.createAnimationWithValues (loop (1.2 / settings.Speed)) AttributeType.XML "r" [ "12"; "20"; "12" ]
        |> Animation.withKeyTimes [ 0.0; 0.5; 1.0 ]
        |> Animation.withKeySplines [ easeInOut; easeInOut ]
    Circle.create center radius |> Element.createWithStyle style |> Element.withAnimation breathe

let render settings =
    let arcs = [ 0 .. max 1 settings.Arcs - 1 ] |> List.map (arc settings)
    let centerDot = if settings.ShowCore then [ core settings ] else []
    arcs @ centerDot |> Svg.ofList |> canvas size size

let demo =
    {
        Name = "spinner"
        Title = "Loading spinner"
        Description = "Dashed arcs rotate at different speeds and directions with eased keySplines while the core breathes. No script, just SMIL animation."
        Svg = render defaults
    }
