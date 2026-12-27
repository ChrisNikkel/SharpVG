/// A small orrery: planets travel tilted elliptical orbits around a glowing sun under twinkling stars.
module Gallery.Orrery

open SharpVG
open Gallery.Common

let private width, height = 420, 320
let private centerX, centerY = 210.0, 160.0
let private night = Color.ofHex 0x0b1026

let private sunGradient =
    let stops =
        [
            GradientStop.create 0.0 (Color.ofHex 0xfff6c2)
            GradientStop.create 0.55 (Color.ofHex 0xffc145)
            GradientStop.create 1.0 (Color.ofHex 0xf06b1d)
        ]
    let center = Point.ofFloats (0.5, 0.5)
    let radius = Length.ofFloat 0.5
    RadialGradient.create "sunFill" center radius stops |> Gradient.ofRadial

/// Blur a copy of the sun and merge it under the original for a soft glow.
let private glow =
    let blur = FilterEffect.createGaussianBlur 6.0
    let merge = FilterEffect.createMerge [ ResultRef "step0"; SourceGraphic ]
    Filter.ofChain [ blur; merge ] |> Filter.withId "sunGlow"

let private sun =
    let center = Point.ofFloats (centerX, centerY)
    let radius = Length.ofFloat 26.0
    let fill = Color.ofUrl "sunFill"
    let style = Style.createWithFill fill |> Style.withFilter "sunGlow"
    let sizes = [ "26"; "28"; "26" ]
    let pulse =
        Animation.createAnimationWithValues (loop 3.0) AttributeType.XML "r" sizes
        |> Animation.withKeyTimes [ 0.0; 0.5; 1.0 ]
        |> Animation.withKeySplines [ easeInOut; easeInOut ]
    Circle.create center radius |> Element.createWithStyle style |> Element.withAnimation pulse

type private Planet =
    {
        Name: string
        OrbitX: float
        OrbitY: float
        Size: float
        Color: Color
        Period: float
        Phase: float
    }

let private planets =
    [
        {
            Name = "Ash"
            OrbitX = 70.0
            OrbitY = 26.0
            Size = 5.0
            Color = Color.ofHex 0xc9b8a6
            Period = 3.5
            Phase = 0.15
        }
        {
            Name = "Tide"
            OrbitX = 120.0
            OrbitY = 46.0
            Size = 9.0
            Color = Color.ofHex 0x4fa3e0
            Period = 6.5
            Phase = 0.55
        }
        {
            Name = "Ember"
            OrbitX = 180.0
            OrbitY = 70.0
            Size = 13.0
            Color = Color.ofHex 0xe0a35c
            Period = 11.0
            Phase = 0.8
        }
    ]

let private orbitLine planet =
    let orbit = ellipsePath centerX centerY planet.OrbitX planet.OrbitY
    let faint = Color.ofHex 0x5a6aa8
    let style = strokeOnly faint 1.0 |> Style.withStrokeDashArray [ 3.0; 5.0 ] |> Style.withOpacity 0.6
    orbit |> Element.createWithStyle style |> Element.withClass "orbit"

/// Timing for one trip around the orbit. A negative begin starts the planet part way round.
let private orbitTiming planet =
    let offset = seconds (-planet.Period * planet.Phase)
    loop planet.Period |> Timing.withBegin offset

/// Each planet sits at the origin and rides its orbit path with animateMotion.
let private planetBody planet =
    let orbit = ellipsePath centerX centerY planet.OrbitX planet.OrbitY
    let travel = Animation.createMotion (orbitTiming planet) orbit (Some CalculationMode.Paced)
    let center = Point.origin
    let radius = Length.ofFloat planet.Size
    let style = Style.createWithFill planet.Color
    // Classes and data attributes give the page script something to hook into.
    Circle.create center radius
    |> Element.createWithStyle style
    |> Element.withClass "planet"
    |> Element.withAttribute "data-name" planet.Name
    |> Element.withAttribute "data-period" (string planet.Period)
    |> Element.withAttribute "data-orbit" (string planet.OrbitX)
    |> Element.withAnimation travel

/// A ring around the outer planet travels with it on the same orbit.
let private planetRing planet =
    let orbit = ellipsePath centerX centerY planet.OrbitX planet.OrbitY
    let travel = Animation.createMotion (orbitTiming planet) orbit (Some CalculationMode.Paced)
    let center = Point.origin
    let radius = Point.ofFloats (planet.Size * 2.0, planet.Size * 0.55)
    let ringColor = Color.ofHex 0xf3d9a8
    let style = strokeOnly ringColor 2.0
    Ellipse.create center radius |> Element.createWithStyle style |> Element.withAnimation travel

let private stars =
    let random = System.Random 7
    [ 1 .. 40 ]
    |> List.map (fun index ->
        let center = Point.ofFloats (random.NextDouble () * float width, random.NextDouble () * float height)
        let radius = Length.ofFloat (0.6 + random.NextDouble () * 1.2)
        let starColor = Color.ofName Colors.White
        let style = Style.createWithFill starColor
        let beginTime = seconds (random.NextDouble () * 3.0)
        let timing = loop (2.0 + random.NextDouble () * 2.0) |> Timing.withBegin beginTime
        let twinkle =
            Animation.createAnimationWithValues timing AttributeType.XML "opacity" [ "1"; "0.2"; "1" ]
            |> Animation.withKeyTimes [ 0.0; 0.5; 1.0 ]
            |> Animation.withKeySplines [ easeInOut; easeInOut ]
        Circle.create center radius |> Element.createWithStyle style |> Element.withAnimation twinkle)

let demo =
    let background =
        let position = Point.origin
        let area = Area.ofInts (width, height)
        let style = Style.createWithFill night
        Rect.create position area |> Element.createWithStyle style
    let outerPlanet = List.last planets
    let elements =
        [ background ] @ stars @ (planets |> List.map orbitLine) @ [ sun ] @ (planets |> List.map planetBody) @ [ planetRing outerPlanet ]
    let definitions =
        SvgDefinitions.empty
        |> SvgDefinitions.addGradient sunGradient
        |> SvgDefinitions.addFilter glow
    let svg = Svg.ofElementsWithDefinitions definitions elements |> canvas width height
    {
        Name = "orrery"
        Title = "Orrery"
        Description = "Planets ride tilted elliptical orbits (animateMotion along arc paths) around a radial-gradient sun with a blur-and-merge glow filter, under stars that twinkle on eased keySplines."
        Svg = svg
    }
