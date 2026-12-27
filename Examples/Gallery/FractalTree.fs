/// A recursive tree, defined once in defs and placed with use, sways in the wind.
module Gallery.FractalTree

open System
open SharpVG
open Gallery.Common

type Settings =
    {
        Depth: int
        /// Angle between the two child branches, in degrees.
        Spread: float
        /// Extra turn applied to every split, in degrees. Positive leans right.
        Lean: float
        /// How much shorter each child branch is than its parent.
        Shrink: float
        /// Share of outer tips that get a blossom, from 0 to 1.
        Blossoms: float
        /// Sway amplitude in degrees. Zero holds the tree still.
        Wind: float
        Bark: Color
        Leaf: Color
    }

let defaults =
    {
        Depth = 8
        Spread = 43.0
        Lean = -2.5
        Shrink = 0.74
        Blossoms = 0.3
        Wind = 1.75
        Bark = Color.ofHex 0x5b3a29
        Leaf = Color.ofHex 0x3f9b4b
    }

let private width, height = 420, 360
let private baseX, baseY = 210.0, 330.0
let private blossomColors = [ 0xf7a1c4; 0xf9c6d8; 0xffffff; 0xf48fb1 ]

let private channels (color: Color) =
    match color with
    | Hex value -> float ((value >>> 16) &&& 0xff), float ((value >>> 8) &&& 0xff), float (value &&& 0xff)
    | _ -> 0.0, 0.0, 0.0

/// Blend from bark to leaf as the branches get thinner.
let private branchColor settings depth =
    let mix = float depth / float settings.Depth
    let (barkRed, barkGreen, barkBlue), (leafRed, leafGreen, leafBlue) = channels settings.Bark, channels settings.Leaf
    let blend fromValue toValue = byte (fromValue + (toValue - fromValue) * mix)
    Color.ofValues (blend barkRed leafRed, blend barkGreen leafGreen, blend barkBlue leafBlue)

let private blossom (random: SeededRandom) (x: float) (y: float) =
    let center = Point.ofFloats (x, y)
    let radius = Length.ofFloat (2.5 + random.Next () * 2.5)
    let fillColor = Color.ofHex blossomColors.[random.NextInt blossomColors.Length]
    let style = Style.createWithFill fillColor |> Style.withOpacity 0.9
    Circle.create center radius |> Element.createWithStyle style

/// Each branch splits in two, turned by the spread and the lean.
let rec private branches settings (random: SeededRandom) (x: float) (y: float) (angle: float) (length: float) (depth: int) : Element list =
    if depth > settings.Depth then
        []
    else
        let endX = x + length * cos angle
        let endY = y + length * sin angle
        let startPoint = Point.ofFloats (x, y)
        let endPoint = Point.ofFloats (endX, endY)
        let penWidth = max 0.8 (11.0 - float depth * (10.0 / float settings.Depth))
        let style = strokeOnly (branchColor settings depth) penWidth |> Style.withStrokeLinecap RoundLinecap
        let branch = Line.create startPoint endPoint |> Element.createWithStyle style
        let flowers =
            if depth >= settings.Depth - 1 && random.Next () < settings.Blossoms then [ blossom random endX endY ] else []
        let halfSpread = settings.Spread / 2.0 * Math.PI / 180.0
        let lean = settings.Lean * Math.PI / 180.0
        let childLength = length * settings.Shrink
        branch
        :: branches settings random endX endY (angle - halfSpread + lean) childLength (depth + 1)
        @ branches settings random endX endY (angle + halfSpread + lean) (childLength * 0.94) (depth + 1)
        @ flowers

let render settings =
    let random = SeededRandom 11
    let trunkAngle = -Math.PI / 2.0
    let trunkLength = 84.0 * (8.0 / float (max 8 settings.Depth))
    let tree =
        branches settings random baseX baseY trunkAngle trunkLength 0
        |> Group.ofList
        |> Group.withName "tree"
    // The tree is drawn once in defs; a use element shows it and carries the sway animation.
    let placement =
        {
            Name = "tree"
            Position = Point.origin
            Size = None
        }
    let pivotX = Length.ofFloat baseX
    let pivotY = Length.ofFloat baseY
    let angles = [ -settings.Wind; settings.Wind; -settings.Wind ]
    let sways = angles |> List.map (fun angle -> Transform.createRotate angle pivotX pivotY)
    let sway =
        Animation.createTransformWithValues (loop 5.0) sways
        |> Animation.withKeyTimes [ 0.0; 0.5; 1.0 ]
        |> Animation.withKeySplines [ easeInOut; easeInOut ]
    let swayingTree = Element.create placement |> Element.withAnimation sway
    let ground =
        let center = Point.ofFloats (baseX, baseY + 6.0)
        let radius = Point.ofFloats (150.0, 14.0)
        let groundColor = Color.ofHex 0xdfe8d0
        let style = Style.createWithFill groundColor
        Ellipse.create center radius |> Element.createWithStyle style
    let definitions = SvgDefinitions.empty |> SvgDefinitions.addGroup tree
    Svg.ofElementsWithDefinitions definitions [ ground; swayingTree ] |> canvas width height

let demo =
    {
        Name = "fractal-tree"
        Title = "Fractal tree"
        Description = "A recursive F# function grows the branches, shading bark into leaf green, with blossoms on the outer tips. The tree is defined once in defs, shown with use, and sways on an eased rotation."
        Svg = render defaults
    }
