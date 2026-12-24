namespace SharpVG.Tests

open SharpVG
open Xunit

// Keeps the README examples (which are also the NuGet package page) in sync with real output.
module TestReadme =

    // README: Examples — rect with stroke and fill pens
    [<Fact>]
    let ``README - rect example output`` () =
        let position = Point.ofInts (10, 10)
        let area = Area.ofInts (50, 50)
        let strokeColor = Color.ofName Colors.Blue
        let fillColor = Color.ofName Colors.Cyan
        let penWidth = Length.ofInt 3
        let strokePen = Pen.createWithOpacityAndWidth strokeColor 1.0 penWidth
        let fillPen = Pen.create fillColor
        let style = Style.createWithPen strokePen |> Style.withFillPen fillPen
        let result = Rect.create position area |> Element.createWithStyle style |> sprintf "%O"
        Assert.Equal("<rect stroke=\"blue\" stroke-width=\"3\" fill=\"cyan\" opacity=\"1\" fill-opacity=\"1\" x=\"10\" y=\"10\" width=\"50\" height=\"50\"/>", result)

    // README: Examples — circle rendered to an HTML page
    [<Fact>]
    let ``README - circle html example output`` () =
        let center = Point.ofInts (60, 60)
        let radius = Length.ofInt 50
        let strokeColor = Color.ofName Colors.Indigo
        let fillColor = Color.ofName Colors.Violet
        let penWidth = Length.ofInt 3
        let strokePen = Pen.createWithOpacityAndWidth strokeColor 1.0 penWidth
        let fillPen = Pen.create fillColor
        let style = Style.createWithPen strokePen |> Style.withFillPen fillPen
        let result = Circle.create center radius |> Element.createWithStyle style |> Svg.ofElement |> Svg.toHtml "Example"
        let expected =
            "<!DOCTYPE html>\n<html>\n<head>\n<title>Example</title>\n</head>\n<body>\n"
            + "<svg xmlns=\"http://www.w3.org/2000/svg\"><circle stroke=\"indigo\" stroke-width=\"3\" fill=\"violet\" opacity=\"1\" fill-opacity=\"1\" r=\"50\" cx=\"60\" cy=\"60\"/></svg>"
            + "\n</body>\n</html>\n"
        Assert.Equal(expected, result)
