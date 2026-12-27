module AnimateExample

open System
open SharpVG
open Helpers.File

let private easeInOut = "0.42 0 0.58 1"

let private infiniteRepetition =
    {
        RepeatCount = RepeatCountValue.Indefinite
        RepeatDuration = None
    }

let private loopTiming (seconds: float) =
    let duration = TimeSpan.FromSeconds(seconds)
    Timing.createImmediate
    |> Timing.withDuration duration
    |> Timing.withRepetition infiniteRepetition

let private panelCard x y title =
    let position = Point.ofInts (x, y)
    let area = Area.ofInts (290, 155)
    let cornerRadius = Point.ofInts (10, 10)
    let fillColor = Color.ofHex 0x161b2e
    let strokeColor = Color.ofHex 0x2c3554
    let penWidth = Length.ofInt 1
    let strokePen = Pen.createWithWidth strokeColor penWidth
    let cardStyle = Style.createWithPen strokePen |> Style.withFill fillColor
    let card =
        Rect.create position area
        |> Rect.withCornerRadius cornerRadius
        |> Element.createWithStyle cardStyle

    let labelPosition = Point.ofInts (x + 14, y + 24)
    let labelColor = Color.ofHex 0x9aa8d6
    let labelStyle = Style.createWithFill labelColor
    let label =
        Text.create labelPosition title
        |> Text.withFont "system-ui, sans-serif" 13.0
        |> Element.createWithStyle labelStyle

    [ card; label ]

/// Panel 1: Attribute animation with keyframe values and keySplines easing.
let private pulsingCirclePanel () =
    let cardElements = panelCard 20 20 "1. Attribute Animation (values + keySplines)"
    let center = Point.ofInts (165, 105)
    let radius = Length.ofInt 24
    let fillColor = Color.ofHex 0x4fa3e0
    let strokeColor = Color.ofHex 0xdbeafe
    let penWidth = Length.ofInt 2
    let strokePen = Pen.createWithWidth strokeColor penWidth
    let style = Style.createWithPen strokePen |> Style.withFill fillColor

    let timing = loopTiming 2.4
    let keyTimes = [ 0.0; 0.5; 1.0 ]
    let keySplines = [ easeInOut; easeInOut ]

    let radiusValues = [ "22"; "42"; "22" ]
    let pulseRadius =
        Animation.createAnimationWithValues timing AttributeType.XML "r" radiusValues
        |> Animation.withKeyTimes keyTimes
        |> Animation.withKeySplines keySplines

    let colorValues = [ "#4fa3e0"; "#f2836b"; "#4fa3e0" ]
    let pulseColor =
        Animation.createAnimationWithValues timing AttributeType.XML "fill" colorValues
        |> Animation.withKeyTimes keyTimes
        |> Animation.withKeySplines keySplines

    let circle =
        Circle.create center radius
        |> Element.createWithStyle style
        |> Element.withAnimations [ pulseRadius; pulseColor ]

    cardElements @ [ circle ]

/// Panel 2: Transform animation combining rotation and translation with Additive.Sum.
let private transformPanel () =
    let cardElements = panelCard 330 20 "2. Transform Animation (animateTransform)"
    let position = Point.ofInts (445, 75)
    let area = Area.ofInts (60, 60)
    let cornerRadius = Point.ofInts (8, 8)
    let fillColor = Color.ofHex 0xf5c04a
    let strokeColor = Color.ofHex 0xfff3b0
    let penWidth = Length.ofInt 2
    let strokePen = Pen.createWithWidth strokeColor penWidth
    let style = Style.createWithPen strokePen |> Style.withFill fillColor

    let pivotX = Length.ofInt 475
    let pivotY = Length.ofInt 105
    let rotateStart = Transform.createRotate 0.0 pivotX pivotY
    let rotateEnd = Transform.createRotate 360.0 pivotX pivotY
    let rotateTiming = loopTiming 4.0
    let spin =
        Animation.createTransform rotateTiming rotateStart rotateEnd
        |> Animation.withAdditive Additive.Sum

    let zeroX = Length.ofInt 0
    let lowY = Length.ofInt -10
    let highY = Length.ofInt 10
    let bobPositions =
        [
            Transform.createTranslate zeroX |> Transform.withY lowY
            Transform.createTranslate zeroX |> Transform.withY highY
            Transform.createTranslate zeroX |> Transform.withY lowY
        ]
    let bobTiming = loopTiming 2.0
    let bob =
        Animation.createTransformWithValues bobTiming bobPositions
        |> Animation.withKeyTimes [ 0.0; 0.5; 1.0 ]
        |> Animation.withKeySplines [ easeInOut; easeInOut ]
        |> Animation.withAdditive Additive.Sum

    let square =
        Rect.create position area
        |> Rect.withCornerRadius cornerRadius
        |> Element.createWithStyle style
        |> Element.withAnimations [ bob; spin ]

    cardElements @ [ square ]

/// Panel 3: Motion along a closed cubic Bezier figure-eight path (animateMotion).
let private motionPathPanel () =
    let cardElements = panelCard 20 190 "3. Motion Path (animateMotion)"
    let startingPoint = Point.ofInts (165, 280)
    let pathPoint1 = Point.ofInts (255, 225)
    let pathPoint2 = Point.ofInts (255, 335)
    let pathPoint3 = Point.ofInts (75, 225)
    let pathPoint4 = Point.ofInts (75, 335)

    let trackPath =
        Path.empty
        |> Path.addMoveTo Absolute startingPoint
        |> Path.addCubicBezierCurveTo Absolute pathPoint1 pathPoint2 startingPoint
        |> Path.addCubicBezierCurveTo Absolute pathPoint3 pathPoint4 startingPoint
        |> Path.addClosePath

    let trackColor = Color.ofHex 0x5a6aa8
    let penWidth = Length.ofInt 2
    let trackPen = Pen.createWithWidth trackColor penWidth
    let trackStyle =
        Style.createWithPen trackPen
        |> Style.withFillOpacity 0.0
        |> Style.withStrokeDashArray [ 4.0; 4.0 ]
    let track = trackPath |> Element.createWithStyle trackStyle

    let travelerCenter = Point.origin
    let travelerRadius = Length.ofInt 10
    let travelerColor = Color.ofHex 0x2bb3a3
    let travelerStyle = Style.createWithFill travelerColor
    let motionTiming = loopTiming 4.5
    let motion = Animation.createMotion motionTiming trackPath (Some CalculationMode.Paced)

    let traveler =
        Circle.create travelerCenter travelerRadius
        |> Element.createWithStyle travelerStyle
        |> Element.withAnimation motion

    cardElements @ [ track; traveler ]

/// Panel 4: Discrete stepped attribute changes using Animation.createSet.
let private setAnimationPanel () =
    let cardElements = panelCard 330 190 "4. Staged Reveal (set + freeze)"
    let lights =
        [
            405, Color.ofHex 0xef4444, 0.6
            475, Color.ofHex 0xf59e0b, 1.4
            545, Color.ofHex 0x22c55e, 2.2
        ]

    let lightElements =
        lights
        |> List.map (fun (x, activeColor, delaySeconds) ->
            let center = Point.ofInts (x, 280)
            let radius = Length.ofInt 22
            let dimColor = Color.ofHex 0x2a324d
            let strokeColor = Color.ofHex 0x475569
            let penWidth = Length.ofInt 2
            let strokePen = Pen.createWithWidth strokeColor penWidth
            let style = Style.createWithPen strokePen |> Style.withFill dimColor

            let beginTime = TimeSpan.FromSeconds(delaySeconds)
            let activeTiming =
                Timing.create beginTime
                |> Timing.withFinalState FinalState.Freeze

            let colorHex = Color.toString activeColor
            let activate = Animation.createSet activeTiming AttributeType.XML "fill" colorHex

            Circle.create center radius
            |> Element.createWithStyle style
            |> Element.withAnimation activate)

    cardElements @ lightElements

[<EntryPoint>]
let main _ =
    let fileName = getProgramPath + "Animate.html"
    let width, height = 640, 365
    let canvasArea = Area.ofInts (width, height)
    let viewBox = ViewBox.create Point.origin canvasArea

    let backgroundColor = Color.ofHex 0x0b1026
    let backgroundStyle = Style.createWithFill backgroundColor
    let background =
        Rect.create Point.origin canvasArea
        |> Element.createWithStyle backgroundStyle

    let elements =
        [ background ]
        @ pulsingCirclePanel ()
        @ transformPanel ()
        @ motionPathPanel ()
        @ setAnimationPanel ()

    elements
    |> Svg.ofList
    |> Svg.withSize canvasArea
    |> Svg.withViewBox viewBox
    |> Svg.withTitle "SharpVG Animation Showcase"
    |> Svg.toHtml "SharpVG Animate Example"
    |> saveToFile fileName

    printfn "Created %s" fileName
    0
