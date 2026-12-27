# SharpVG

An F# library for building SVG graphics and animations, and for parsing and editing existing SVG.

```bash
dotnet add package SharpVG
```

Targets .NET Standard 2.1, .NET 8 and .NET 9, and needs FSharp.Core 8.0.100 or later.

_[Pull requests](https://github.com/ChrisNikkel/SharpVG/pulls) and [suggestions](https://github.com/ChrisNikkel/SharpVG/issues) are greatly appreciated._

[Source code on GitHub](https://github.com/ChrisNikkel/SharpVG)

![.NET Core](https://github.com/ChrisNikkel/SharpVG/workflows/.NET%20Core/badge.svg)

## Why SharpVG?

  - Emit SVG from simple F# pipelines, so graphics and animations are easy to generate and distribute
  - All basic SVG elements: [line](https://github.com/ChrisNikkel/SharpVG/wiki/Line), [circle](https://github.com/ChrisNikkel/SharpVG/wiki/Circle), [ellipse](https://github.com/ChrisNikkel/SharpVG/wiki/Ellipse), [rect](https://github.com/ChrisNikkel/SharpVG/wiki/Rect), [text](https://github.com/ChrisNikkel/SharpVG/wiki/Text) with tspan and textPath, [polygon](https://github.com/ChrisNikkel/SharpVG/wiki/Polygon), [polyline](https://github.com/ChrisNikkel/SharpVG/wiki/polyLine), [path](https://github.com/ChrisNikkel/SharpVG/wiki/Path), [image](https://github.com/ChrisNikkel/SharpVG/wiki/Image) and [groups](https://github.com/ChrisNikkel/SharpVG/wiki/Group)
  - **Animation**: attribute, transform and motion-path animation, keyframe (`values`) animation with `keySplines` easing, and full [timing](https://github.com/ChrisNikkel/SharpVG/wiki/Timing) control
  - **Paint and effects**: [gradients](https://github.com/ChrisNikkel/SharpVG/wiki/Gradient), [patterns](https://github.com/ChrisNikkel/SharpVG/wiki/Pattern), [masks](https://github.com/ChrisNikkel/SharpVG/wiki/Mask), [clip paths](https://github.com/ChrisNikkel/SharpVG/wiki/ClipPath), [markers](https://github.com/ChrisNikkel/SharpVG/wiki/Marker) and [filter effects](https://github.com/ChrisNikkel/SharpVG/wiki/Filter) with chaining
  - **Reuse**: [defs](https://github.com/ChrisNikkel/SharpVG/wiki/SvgDefinitions), [symbols](https://github.com/ChrisNikkel/SharpVG/wiki/Symbol), [use](https://github.com/ChrisNikkel/SharpVG/wiki/Use) and reusable named styles
  - **Parsing and editing**: load SVG from strings, files, streams, SVGZ or HTML pages with [SvgParser](https://github.com/ChrisNikkel/SharpVG/wiki/SvgParser), edit it with find, map and replace helpers, and write it back. Unknown elements round-trip faithfully.
  - **Safe output**: text and attributes are escaped, and `SvgParser.sanitize` removes script and active content from untrusted SVG
  - No understanding of SVG is required, and it's as easy as using seq, list or array
  - No dependencies other than FSharp.Core
  - Cross platform on Windows, Linux and macOS

## SharpVG Goals
  - To enable easy cross platform graphics in F#
  - To create simple and clear DSL
  - To reduce invalid state and runtime problems

## Examples

```F#
let position = Point.ofInts (10, 10)
let area = Area.ofInts (50, 50)
let strokeColor = Color.ofName Colors.Blue
let fillColor = Color.ofName Colors.Cyan
let penWidth = Length.ofInt 3
let strokePen = Pen.createWithOpacityAndWidth strokeColor 1.0 penWidth
let fillPen = Pen.create fillColor
let style = Style.createWithPen strokePen |> Style.withFillPen fillPen

Rect.create position area
  |> Element.createWithStyle style
  |> printf "%O"
```

```html
<rect stroke="blue" stroke-width="3" fill="cyan" opacity="1" fill-opacity="1" x="10" y="10" width="50" height="50"/>
```

```F#
let center = Point.ofInts (60, 60)
let radius = Length.ofInt 50
let strokeColor = Color.ofName Colors.Indigo
let fillColor = Color.ofName Colors.Violet
let penWidth = Length.ofInt 3
let strokePen = Pen.createWithOpacityAndWidth strokeColor 1.0 penWidth
let fillPen = Pen.create fillColor
let style = Style.createWithPen strokePen |> Style.withFillPen fillPen

Circle.create center radius
  |> Element.createWithStyle style
  |> Svg.ofElement
  |> Svg.toHtml "Example"
  |> printf "%s"
```

```html
<!DOCTYPE html>
<html>
<head>
<title>Example</title>
</head>
<body>
<svg xmlns="http://www.w3.org/2000/svg"><circle stroke="indigo" stroke-width="3" fill="violet" opacity="1" fill-opacity="1" r="50" cx="60" cy="60"/></svg>
</body>
</html>
```

## Building SharpVG

Clone the repository:
```bash
git clone https://github.com/ChrisNikkel/SharpVG.git
cd SharpVG
```

Start the build:
```bash
dotnet build
```

Run the tests:
```bash
dotnet test Tests
```

Run tests with code coverage (output in `TestResults/`):
```bash
dotnet test Tests --collect:"XPlat Code Coverage" --results-directory ./TestResults
```
Coverage is also collected in CI; download the `coverage-results` artifact from the workflow run to inspect it.

Run the examples:
```bash
dotnet run --project Examples/Triangle/Triangle.fsproj
dotnet run --project Examples/Life/Life.fsproj
```

Run the Fable (browser) example, a live SVG clock built from the SharpVG source (the NuGet package does not include Fable sources, and `SvgParser` is .NET only):
```bash
dotnet tool restore
dotnet fable Examples/FableClock/src --watch
python3 -m http.server   # in a second terminal, from the repo root
# open http://localhost:8000/Examples/FableClock/
```
See [Documentation/FableTutorial.md](Documentation/FableTutorial.md) for a full walkthrough.

Explore interactively:
```bash
dotnet build
dotnet fsi -r:SharpVG/bin/Debug/net9.0/SharpVG.dll
```
```F#
open SharpVG;;
let radius = Length.ofInt 10;;
Circle.create Point.origin radius |> printf "%O";;
Circle.create Point.origin radius |> Element.create |> Svg.ofElement |> Svg.toHtml "Example";;
#quit;;
```

Explore interactively with a [Verso Notebook](https://github.com/DataficationSDK/Verso) (requires .NET 10):

In VS Code, install the [Verso Notebook](https://marketplace.visualstudio.com/items?itemName=Datafication.verso-notebook) extension and open the notebook:
```bash
code --install-extension Datafication.verso-notebook
code Examples/Notebooks/SharpVG.verso
```

Or run it in your browser with the Verso CLI:
```bash
dotnet tool install -g Verso.Cli
verso serve Examples/Notebooks/SharpVG.verso
```

## Documentation

Read the documentation [here](https://github.com/ChrisNikkel/SharpVG/wiki).

## Support

Please submit bugs and feature requests [here](https://github.com/ChrisNikkel/SharpVG/issues).

## Library License

The library is available under the MIT license. For more information see the [license file](https://github.com/ChrisNikkel/SharpVG/blob/master/LICENSE.md).

## Maintainer(s)

  - [@ChrisNikkel](https://github.com/ChrisNikkel)
