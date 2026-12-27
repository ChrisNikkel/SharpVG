namespace SharpVG.Tests

open SharpVG
open System
open Xunit
open FsCheck.Xunit

module TestAnimation =
    [<Fact>]
    let ``create transform animation`` () =
        let lengthA, lengthB, lengthC, lengthD, lengthE, lengthF = Length.ofInt 3, Length.ofInt 1, Length.ofInt -1, Length.ofInt 3, Length.ofInt 30, Length.ofInt 40
        let transform1 = Transform.createMatrix (lengthA, lengthB, lengthC, lengthD, lengthE, lengthF)
        let transform2 = Transform.createMatrix (lengthF, lengthE, lengthD, lengthC, lengthB, lengthA)
        let timing = Timing.create (TimeSpan(0, 0, 1))
        let animation = Animation.createTransform timing transform1 transform2

        Assert.Equal("<animateTransform attributeName=\"transform\" attributeType=\"XML\" type=\"matrix\" from=\"3 1 -1 3 30 40\" to=\"40 30 3 -1 1 3\" begin=\"1s\"/>", animation |> Animation.toString)


    [<Fact>]
    let ``create bouncing effect on orange circle`` () =
        let circle = Circle.create (Point.ofInts (50, 50)) (Length.ofInt 30)
        let style = Style.empty |> Style.withFill (Name Colors.Orange)
        let targetName = "orange-circle"
        let circleWithStyle = circle |> Element.createWithName targetName |> Element.withStyle style
        let timing = Timing.create (TimeSpan(0, 0, 0, 1)) |> Timing.withDuration (TimeSpan(0, 0, 3))
        let circleAnimation = Animation.createAnimation timing AttributeType.XML "cy" "50" "250" |> Element.create |> Element.withHref (HRef.ofId targetName)

        Assert.Equal("<circle id=\"orange-circle\" fill=\"orange\" r=\"30\" cx=\"50\" cy=\"50\"/>", circleWithStyle |> Element.toString)
        Assert.Equal("<animate href=\"#orange-circle\" attributeName=\"cy\" attributeType=\"XML\" from=\"50\" to=\"250\" begin=\"1s\" dur=\"3s\"/>", circleAnimation |> Element.toString)

    [<Fact>]
    let ``create animation with list of key times`` () =
        let circle = Circle.create (Point.ofInts (60, 10)) (Length.ofInt 10)
        let repetition =  { RepeatCount = RepeatCountValue.Indefinite ; RepeatDuration = None }  // TODO: Create helper for Repetition to avoid need to create records
        let timing = Timing.create (TimeSpan(0, 0, 0, 0)) |> Timing.withRepetition repetition |> Timing.withDuration (TimeSpan(0, 0, 0, 4))
        let animation = Animation.createAnimation timing AttributeType.XML "cx" "60" "110" |> Animation.withKeyTimes [ 0.0; 0.25; 0.5; 0.75; 1.0 ]
        let circleElementWithAnimation = circle |> Element.create |> (Element.withAnimation animation)

        Assert.Equal("<circle r=\"10\" cx=\"60\" cy=\"10\"><animate attributeName=\"cx\" attributeType=\"XML\" from=\"60\" to=\"110\" keyTimes=\"0;0.25;0.5;0.75;1\" repeatCount=\"indefinite\" begin=\"0s\" dur=\"4s\"/></circle>", circleElementWithAnimation |> Element.toString)

    // Wiki: Animation examples
    [<Fact>]
    let ``Animation wiki - transform animation example produces valid animateTransform`` () =
        let fromTransform = Transform.createRotate 0.0 (Length.ofInt 20) (Length.ofInt 20)
        let toTransform = Transform.createRotate 360.0 (Length.ofInt 20) (Length.ofInt 20)
        let timing = Timing.create (TimeSpan.FromSeconds 0.0) |> Timing.withDuration (TimeSpan.FromSeconds 2.0) |> Timing.withRepetition { RepeatCount = RepeatCountValue.Indefinite; RepeatDuration = None }
        let animation = Animation.createTransform timing fromTransform toTransform
        let rect = Rect.create (Point.ofInts (10, 10)) (Area.ofInts (40, 40)) |> Element.create |> Element.withAnimation animation
        let output = rect |> Element.toString
        Assert.Contains("animateTransform", output)
        Assert.Contains("type=\"rotate\"", output)
        Assert.Contains("from=\"0 20 20\"", output)
        Assert.Contains("to=\"360 20 20\"", output)
        Assert.Contains("repeatCount=\"indefinite\"", output)

    [<Fact>]
    let ``Animation wiki - set animation example produces valid set tag`` () =
        let timing = Timing.create (TimeSpan.FromSeconds 1.0)
        let animation = Animation.createSet timing AttributeType.XML "visibility" "hidden"
        let output = animation |> Animation.toString
        Assert.Contains("<set", output)
        Assert.Contains("attributeName=\"visibility\"", output)
        Assert.Contains("to=\"hidden\"", output)
        Assert.Contains("begin=\"1s\"", output)

    [<Fact>]
    let ``Animation wiki - motion animation example produces valid animateMotion`` () =
        let path = Path.empty |> Path.addMoveTo Absolute (Point.ofInts (50, 50)) |> Path.addLinesTo Absolute (seq { Point.ofInts (100, 100); Point.ofInts (200, 50) })
        let timing = Timing.create (TimeSpan.FromSeconds 0.0) |> Timing.withDuration (TimeSpan.FromSeconds 2.0) |> Timing.withRepetition { RepeatCount = RepeatCountValue.Indefinite; RepeatDuration = None }
        let animation = Animation.createMotion timing path (Some CalculationMode.Paced)
        let circle = Circle.create (Point.ofInts (50, 50)) (Length.ofInt 10) |> Element.create |> Element.withAnimation animation
        let output = circle |> Element.toString
        Assert.Contains("animateMotion", output)
        Assert.Contains("path=", output)
        Assert.Contains("calcMode=\"paced\"", output)

    [<Fact>]
    let ``createAnimationWithValues produces animate tag with values attribute`` () =
        let timing = Timing.create (TimeSpan.FromSeconds 0.0) |> Timing.withDuration (TimeSpan.FromSeconds 2.0)
        let animation = Animation.createAnimationWithValues timing AttributeType.XML "cx" ["10"; "50"; "90"]
        let output = animation |> Animation.toString
        Assert.Contains("<animate", output)
        Assert.Contains("attributeName=\"cx\"", output)
        Assert.Contains("values=\"10;50;90\"", output)
        Assert.DoesNotContain("from=", output)
        Assert.DoesNotContain("to=", output)

    [<Fact>]
    let ``createTransformWithValues produces animateTransform with values`` () =
        let timing = Timing.create (TimeSpan.FromSeconds 0.0) |> Timing.withDuration (TimeSpan.FromSeconds 2.0)
        let t1 = Transform.createRotate 0.0 (Length.ofInt 20) (Length.ofInt 20)
        let t2 = Transform.createRotate 180.0 (Length.ofInt 20) (Length.ofInt 20)
        let t3 = Transform.createRotate 360.0 (Length.ofInt 20) (Length.ofInt 20)
        let animation = Animation.createTransformWithValues timing [t1; t2; t3]
        let output = animation |> Animation.toString
        Assert.Contains("animateTransform", output)
        Assert.Contains("type=\"rotate\"", output)
        Assert.Contains("values=", output)

    [<Fact>]
    let ``Animation withKeySplines adds keySplines attribute`` () =
        let timing = Timing.create (TimeSpan.FromSeconds 0.0) |> Timing.withDuration (TimeSpan.FromSeconds 2.0)
        let animation = Animation.createAnimation timing AttributeType.XML "cx" "0" "100"
                        |> Animation.withKeySplines ["0.5 0 0.5 1"]
        let output = animation |> Animation.toString
        Assert.Contains("keySplines=\"0.5 0 0.5 1\"", output)

    [<Fact>]
    let ``Animation withAdditive sum`` () =
        let timing = Timing.create (TimeSpan.FromSeconds 0.0) |> Timing.withDuration (TimeSpan.FromSeconds 1.0)
        let animation = Animation.createAnimation timing AttributeType.XML "cy" "0" "100"
                        |> Animation.withAdditive Sum
        let output = animation |> Animation.toString
        Assert.Contains("additive=\"sum\"", output)

    [<Fact>]
    let ``Element addAnimation accumulates multiple animations`` () =
        let timing = Timing.create (TimeSpan.FromSeconds 0.0) |> Timing.withDuration (TimeSpan.FromSeconds 1.0)
        let a1 = Animation.createAnimation timing AttributeType.XML "cx" "0" "100"
        let a2 = Animation.createAnimation timing AttributeType.XML "cy" "0" "50"
        let result =
            Circle.create Point.origin (Length.ofInt 10)
            |> Element.create
            |> Element.withAnimation a1
            |> Element.addAnimation a2
            |> Element.toString
        Assert.Contains("attributeName=\"cx\"", result)
        Assert.Contains("attributeName=\"cy\"", result)

    [<Fact>]
    let ``Animation withAdditive replace`` () =
        let timing = Timing.create (TimeSpan.FromSeconds 0.0) |> Timing.withDuration (TimeSpan.FromSeconds 1.0)
        let animation = Animation.createAnimation timing AttributeType.XML "cy" "0" "100"
                        |> Animation.withAdditive Replace
        let output = animation |> Animation.toString
        Assert.Contains("additive=\"replace\"", output)

    [<Fact>]
    let ``CalculationMode discrete`` () =
        let path = Path.empty |> Path.addMoveTo Absolute Point.origin
        let timing = Timing.create (TimeSpan.FromSeconds 0.0) |> Timing.withDuration (TimeSpan.FromSeconds 1.0)
        let output = Animation.createMotion timing path (Some Discrete) |> Animation.toString
        Assert.Contains("calcMode=\"discrete\"", output)

    [<Fact>]
    let ``CalculationMode linear`` () =
        let path = Path.empty |> Path.addMoveTo Absolute Point.origin
        let timing = Timing.create (TimeSpan.FromSeconds 0.0) |> Timing.withDuration (TimeSpan.FromSeconds 1.0)
        let output = Animation.createMotion timing path (Some Linear) |> Animation.toString
        Assert.Contains("calcMode=\"linear\"", output)

    [<Fact>]
    let ``CalculationMode spline`` () =
        let path = Path.empty |> Path.addMoveTo Absolute Point.origin
        let timing = Timing.create (TimeSpan.FromSeconds 0.0) |> Timing.withDuration (TimeSpan.FromSeconds 1.0)
        let output = Animation.createMotion timing path (Some Spline) |> Animation.toString
        Assert.Contains("calcMode=\"spline\"", output)

    [<Fact>]
    let ``CalculationMode none omits attribute`` () =
        let path = Path.empty |> Path.addMoveTo Absolute Point.origin
        let timing = Timing.create (TimeSpan.FromSeconds 0.0) |> Timing.withDuration (TimeSpan.FromSeconds 1.0)
        let output = Animation.createMotion timing path None |> Animation.toString
        Assert.DoesNotContain("calcMode", output)

    [<Fact>]
    let ``withKeySplines implies calcMode spline`` () =
        let duration = TimeSpan.FromSeconds 2.0
        let timing = Timing.createImmediate |> Timing.withDuration duration
        let result =
            Animation.createAnimationWithValues timing AttributeType.XML "opacity" ["1"; "0"; "1"]
            |> Animation.withKeyTimes [0.0; 0.5; 1.0]
            |> Animation.withKeySplines ["0.42 0 0.58 1"; "0.42 0 0.58 1"]
            |> Animation.toString
        Assert.Contains("calcMode=\"spline\"", result)
        Assert.Contains("keySplines=\"0.42 0 0.58 1;0.42 0 0.58 1\"", result)

    [<Fact>]
    let ``withCalculationMode sets calcMode`` () =
        let duration = TimeSpan.FromSeconds 2.0
        let timing = Timing.createImmediate |> Timing.withDuration duration
        let result =
            Animation.createAnimationWithValues timing AttributeType.XML "opacity" ["1"; "0"; "1"]
            |> Animation.withCalculationMode CalculationMode.Discrete
            |> Animation.toString
        Assert.Contains("calcMode=\"discrete\"", result)

    [<Fact>]
    let ``animation without splines or mode has no calcMode`` () =
        let duration = TimeSpan.FromSeconds 2.0
        let timing = Timing.createImmediate |> Timing.withDuration duration
        let result = Animation.createAnimationWithValues timing AttributeType.XML "opacity" ["1"; "0"] |> Animation.toString
        Assert.DoesNotContain("calcMode", result)
