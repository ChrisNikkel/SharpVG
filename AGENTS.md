# AGENTS.md

This file provides guidance to AI coding agents working in this repository.

## Commands

```bash
# Build
dotnet build
dotnet build --configuration Release

# Test
dotnet test Tests
dotnet test Tests/Tests.fsproj --configuration Release --no-build

# Test with coverage (output in TestResults/)
dotnet test Tests --collect:"XPlat Code Coverage" --results-directory ./TestResults

# Run examples
dotnet run --project Examples/Triangle/Triangle.fsproj
dotnet run --project Examples/Life/Life.fsproj
dotnet run --project Examples/Animate/Animate.fsproj

# Performance benchmarks (Release build; compare against Benchmarks/baseline.json)
dotnet run --project Benchmarks/Benchmarks.fsproj --configuration Release -- --baseline Benchmarks/baseline.json --max-alloc-regression 0.15
# Update baseline after intentional perf improvements
dotnet run --project Benchmarks/Benchmarks.fsproj --configuration Release -- --update-baseline Benchmarks/baseline.json

# Fable (browser) examples (Fable is a local dotnet tool in .config/dotnet-tools.json)
dotnet tool restore
dotnet fable Examples/FableClock/src
./Examples/Gallery/build.sh

# NuGet package smoke test (verifies minimum FSharp.Core 8.0.100 compatibility)
.github/scripts/package-smoke-test.sh
```

## Architecture

SharpVG is an F# library (`netstandard2.1`, `net8.0`, `net9.0`; `FSharp.Core >= 8.0.100`) that produces, parses, and edits SVG output. The compilation order in `SharpVG/SharpVG.fsproj` reflects the dependency layers:

**Primitives**:
`Markup` → `ElementId` → `Attribute` → `Tag` → `Length`, `Point`, `Area`, `Color`, `PreserveAspectRatio`

**Shapes** (depend on primitives): `Path`, `Polygon`, `Polyline`, `Image`, `Circle`, `Ellipse`, `Line`, `Rect`, `Text`, `Script`

**Styling/behavior**: `Pen`, `Style`, `Timing`, `Transform`, `Animation`, `FilterEffect`, `Filter`, `Gradient`, `ViewBox`

**Composition & parsing**: `RawElement`, `Element`, `Anchor`, `Symbol`, `Use`, `Group`, `ClipPath`, `Mask`, `Pattern`, `Marker`, `SvgDefinitions`, `Graphic`, `Svg`, `SvgParser`

### Fable compatibility

SharpVG is also compiled to JavaScript from source via Fable (`Examples/FableClock`, `Examples/Gallery/Web`). Keep core library modules Fable-compatible, and guard .NET-only APIs (like `System.Xml.Linq` and file I/O in `SvgParser.fs`) with `#if !FABLE_COMPILER`.

### Key rendering pattern

Shapes implement `static member ToTag: ^T -> Tag`. `Element.create` uses an F# SRTP constraint to call `ToTag` on any shape, wrapping it into an `Element` record. `Element.ToFullTag` then injects style attributes, transforms, and animations as children/attributes before final `Tag.toString` renders the SVG string.

`Graphic` is a DU that unifies all shapes so they can be stored in heterogeneous collections and converted to `Element` uniformly.

### Typical usage pipeline

```
Shape.create → Element.createWithStyle style → Svg.ofElement → Svg.toHtml "Title"
```

`Svg` is the top-level renderer; it wraps elements/groups into `<svg>` tags or full HTML pages.

### Tests

Tests live in `Tests/` and use xUnit + FsCheck (property-based testing). `BasicChecks.fs` provides shared helpers (`checkBodylessTag`, `checkTag`) that verify structural correctness of SVG output. Individual test files follow the pattern `Test<Module>.fs`, alongside `TestRoundTrip.fs`, `TestSecurity.fs`, `TestReadme.fs`, and `SvgCheck.fs`.

## Code standards

**Named bindings:** Do not use inline construction inside API calls in examples (e.g. no `Point.ofInts (x, y)` or `Length.ofInt n` inside the call). Define values with `let` first, then use the variable. Tuples of named bindings are fine when appropriate (e.g. `(startPoint, endPoint)` for a line).

**Standard names** (use consistently; always prefer full words over abbreviations — `duration` not `dur`, `position` not `pos`, `width` not `w`):

- **Points**: `center` (circle/ellipse center), `position` (rect/shape position), `pathPoint1`, `pathPoint2`, `startingPoint` for path motion. For lines: `startPoint`, `endPoint` (or `fromPoint`, `toPoint`).
- **Areas/sizes**: `area` (rect size), `size` when referring to dimensions.
- **Lengths**: `radius` (circle), `penWidth` (stroke), `pivot` (rotate center when a single length is reused for x/y).
- **Time**: `beginTime`, `duration`, `repeatDuration`.
- **Style**: `strokeColor`, `fillColor`, `strokePen`, `fillPen`, `style`.
- **Transform**: `translateX`, `translateY` (or `offsetX`, `offsetY`); `transform` for the composed value.

**API:** Use tuple form for `Point.ofInts` and `Area.ofInts`: `(x, y)` and `(w, h)`.

**Valid SVG:** Every doc example must be runnable and produce valid SVG (no orphan animations or incomplete snippets).

### Testing

**Doc-proof tests:** For each non-trivial code example in the user documentation (the [SharpVG wiki](https://github.com/ChrisNikkel/SharpVG.wiki), typically checked out at `~/Code/SharpVG.wiki`), there should be a test that runs the same logic and asserts on output (e.g. `Assert.Contains` for expected tags/attributes).

**Naming:** Name facts like `"Module wiki - short description"` or `"Wiki: Group — Creating groups example"`. Keep a brief comment above the fact pointing to the wiki page and section.

**Coverage:** Use the same variable names (`center`, `radius`, `position`, `area`, etc.) as the docs so examples and tests stay in sync.

### Changelog

When adding or changing public API behavior, add an entry to `CHANGELOG.md` under the `Unreleased` section. Use the existing format: `### Added`, `### Changed`, `### Fixed`, `### Removed` subsections as appropriate.

### Coding (library / tests)

- **F# style**: Match existing style (modules, `let` bindings, pipelines).
- **SharpVG API**: Use `Point.ofInts (x, y)` and `Area.ofInts (w, h)` (tuple form), not the curried form.
- **Record construction**: `Field = value` with one space on each side of `=`. Opening `{` always on its own line; closing `}` always on its own line. Never put a multi-field record on one line (e.g. no `{ Field = value; Field2 = value2 }`).

### Mermaid diagrams

- **Never use `\n` inside node labels** — it renders as a literal backslash-n. Use `<br/>` for line breaks within a label, or split the text across multiple nodes instead.
