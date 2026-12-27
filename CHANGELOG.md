# Changelog

All notable changes to SharpVG will be documented in this file.

## Unreleased

### Added
- `Style.toElementCssString`, `Svg.withDefaultStyle`, and `Svg.withDefaultStyles` — emit default CSS element-type stylesheet rules (e.g., `circle { fill: orange; }`) inside `<svg><style>` without requiring class names on each element (issue #2).
- `SvgParser.ofSeq` and `SvgParser.ofSeqWith` — lazily parse multiple SVG documents from a stream (supporting concatenated `<svg>` elements as well as XML declarations, DOCTYPE prologs, comments, and whitespace between documents).
- `Examples/Animate` — animation showcase example demonstrating keyframe attribute animation (`values` + `keySplines`), additive `animateTransform`, `animateMotion`, and `set`.
- `Benchmarks/` — performance benchmark suite with deterministic managed allocation tracking, timing percentiles, baseline comparison (`Benchmarks/baseline.json`), and a CI regression gate in `.github/workflows/dotnetcore.yml`.

### Changed
- Upgraded `Examples/Notebooks` from the deprecated Polyglot Notebooks / .NET Interactive format (`SharpVG.dib`, `SharpVG.ipynb`) to a [Verso](https://github.com/DataficationSDK/Verso) notebook (`Examples/Notebooks/SharpVG.verso`), and removed the obsolete `Examples/Notebooks/NuGet.config`.
- Optimized SVG rendering and collection building with zero breaking API changes: single-pass `StringBuilder` serialization across `Svg`, `Group`, `Element`, `Tag`, `Attribute`, `Style`, `Path`, `Points`, and `RawElement`; fast-path XML/CSS escaping; `HashSet`-backed named-style collection instead of per-element `Set` trees; and an internal `AppendSeq` replacing `Seq.append` chains in `Path`, `Svg`, `Group`, `Element`, `SvgDefinitions`, `Anchor`, `Symbol`, `ClipPath`, `Mask`, `Marker`, and `Pattern` (cutting rendering allocations by 57–97% and speeding up large renders 2–18×).

### Security
- `SvgParser.sanitizeString` and `SvgParser.sanitize` now enforce the SVG namespace on root and child elements, strip non-SVG/non-xlink namespace declarations, flatten `<title>` and `<desc>` to plain text (blocking HTML5 integration-point mXSS), strip XML comments, unwrap CDATA to text, and reject `<style>` blocks containing `<`.
- `SvgParser.sanitizeString` now strips CSS comments and decodes CSS backslash escapes before inspecting styles, rejects `image-set(` and non-fragment `url(...)` targets in CSS and presentation attributes, restricts animation `href` to same-document `#` references, and requires a `;` or `,` delimiter after raster `data:image/*` MIME types.
- `Markup.isValidName` now enforces XML Name start/character rules (blocking `?`, `!`, leading digits, and multiple colons), and `Tag.create*` validates element names.
- `Style.createNamed` now validates the CSS selector eagerly, matching `Style.withName`.
- Fixed O(N²) CPU/memory bottlenecks and `Seq.append` stack-overflow crashes in `SvgParser` on large paths, many `<defs>` children, many sibling elements/warnings, unclosed CSS comments, and malformed HTML with unclosed `<svg>` tags.

### Fixed
- `Animation` now emits the standard `calcMode` attribute (with `Animation.withCalculationMode` and implicit `spline` when `keySplines` are set).
- `Color.ofHex` and `Color.ofSmallHex` now preserve leading zeros.
- `Attribute.toString` safely handles `null` values.
- `Svg.toStringForEditing` now splices the annotated body only before the final closing `</svg>` tag.

## [1.1.1] - 2026-12-24

### Fixed
- The package now requires `FSharp.Core` 8.0.100 or later instead of 10.1.402. Default projects on the .NET 8 and 9 SDKs got a downgrade warning and then crashed at startup.
- `dotnet pack` now always rebuilds first. `GeneratePackageOnBuild` made it skip the build and could package an outdated DLL.
- README (the NuGet package page) examples now match actual output, and the feature list covers animation, paint servers, filters, parsing and editing. Removed the claim that the NuGet package works with Fable; Fable works only from source.
- NuGet tags are now space-separated (`fsharp svg graphics vector-graphics animation svg-parser`), and the project URL points to GitHub over HTTPS.

### Added
- XML documentation files are included in the package, so doc comments show in IntelliSense.
- Symbol package (`.snupkg`) with Source Link, so debuggers can step into SharpVG source.
- CI package smoke test: packs SharpVG and runs it from a fresh app pinned to the lowest supported FSharp.Core.

## [1.1.0] - 2026-12-23

### Security
- `Text`, `TSpan` and `TextPath` bodies are now XML-escaped on output. Previously, text containing `<` or `&` produced invalid SVG and allowed markup injection (XSS) when rendering untrusted input. **Behavior change:** callers that passed pre-escaped entities (e.g. `&amp;`) or inline markup in text bodies will now see them escaped; pass plain text instead.
- `Svg.withTitle` and `Svg.withDescription` values are now XML-escaped on output.
- `<style>` and `<script>` CDATA content can no longer close the CDATA section early; any `]]>` is split safely.
- `SvgParser` no longer processes DTDs (`DtdProcessing.Ignore`, no XML resolver), preventing entity-expansion ("billion laughs") attacks. Documents with a standard SVG DOCTYPE still parse; custom entity references now fail to parse.
- `SvgParser.ofGzipStream` / `ofGzipFile` now cap decompressed size at `SvgParser.defaultMaxDecompressedBytes` (64 MiB) to prevent gzip bombs.
- CI workflow now runs with read-only `contents` permission.
- `SvgParser` rejects documents nested deeper than `SvgParser.maxDepth` (256) with an `Error`. Previously very deep nesting caused an uncatchable stack overflow that crashed the host process.
- `Attribute.create` (and so `Element.withAttribute`) and `RawElement.create` now throw `ArgumentException` for names containing whitespace, control characters or markup delimiters, preventing attribute/element injection.
- Text inside raw (unrecognized) elements is now XML-escaped on output. Previously parsing `&lt;script&gt;` inside an unknown element produced a live `<script>` tag.
- `Style.withName` and stylesheet rendering throw `ArgumentException` for names that could open a new CSS rule, comment or at-rule (`{ } ; < @ \ / " '`).
- Ids in `url(#id)` (clip-path, filter, mask, markers, `Color.Url`) are CSS-escaped when they contain characters that could end the value. Ordinary ids are unchanged.
- `Svg.toHtmlWithCss` escapes `</` in the CSS argument so it cannot close the `<style>` block.

### Added
- `Tag.escapeText` — escape a string for use as XML character data.
- `Tag.toCData` — wrap content in a CDATA section safely.
- `SvgParser.ofGzipStreamWithLimit` — parse SVGZ with a caller-specified decompressed size limit.
- `SvgParser.maxDepth` — maximum element nesting depth the parser accepts.
- `SvgParser.sanitize` (`Svg -> Result<Svg, ParseError>`) and `SvgParser.sanitizeString` (`string -> Result<string, ParseError>`) — remove script and active content from untrusted SVG: elements outside a safe allowlist (`script`, `foreignObject`, ...), `on*` handlers, `javascript:`/`vbscript:`/`data:` links, external `use` references, animations targeting `href`/`style`/handlers, and unsafe CSS. The parser itself still does not sanitize.
- `Markup` module — `isValidName`, `validateName`, `isSafeCssSelector`, `escapeCssIdentifier` helpers.

### Changed
- `Examples/FableClock` no longer uses npm/Vite; run it with `dotnet fable` and any static file server. Fable is pinned as a local .NET tool.

### Fixed
- Fable builds failed because `SvgParser` uses .NET-only APIs; it is now excluded when compiling with Fable (`FABLE_COMPILER`).

## [1.0.0] - 2026-08-22

### Added
- **Round-trip tests** — 28 tests covering all major SVG constructs; exposed and fixed several parser gaps
- **`HRef` type** (`IdRef of ElementId | UrlRef of string`) with `HRef.ofId`, `HRef.ofUrl`, `HRef.toString` — type-safe distinction between element-id references (`href="#id"`) and URL references; replaces bare `string` in href positions
- **`Timing.createImmediate`** — create timing with no `begin` attribute (animation starts immediately); `Timing.withBegin` sets begin on an existing `Timing`
- **`FilterEffect.createDiffuseLightingWithKernelUnitLength`** — variant of `createDiffuseLighting` that sets `kernelUnitLength`
- **`FilterEffect.withResult`** — set a `result` name on any filter effect (enables downstream effects to reference it)
- **`FilterEffect.withInput`** — set the primary `in` source on any effect that accepts one
- **`FilterEffectSource.ResultRef`** — reference a previous effect's result by name string
- **`Filter.ofChain`** — build a filter from a list of effects, automatically wiring `result`/`in` between steps
- **`Filter.ofEffects`** — build a filter from a list of effects without auto-wiring
- **SVG parsing** — `SvgParser` module for loading SVG into the SharpVG model:
  - `SvgParser.ofString`, `ofFile`, `ofStream` — parse SVG from string, file, or stream
  - `SvgParser.ofGzipStream`, `ofGzipFile` — parse SVGZ (gzip-compressed SVG)
  - `SvgParser.ofHtmlString`, `ofHtmlFile` — extract and parse all `<svg>` elements embedded in HTML (supports XHTML and HTML5)
  - `SvgParser.stripUnknown` — remove unrecognized elements from a parsed SVG
  - Recognized elements: `circle`, `ellipse`, `rect`, `line`, `path`, `polygon`, `polyline`, `text`, `image`, `g`, `use`, `a`, `linearGradient`, `radialGradient`, `clipPath`, `mask`, `pattern`, `marker`, `filter`, `symbol`
  - Unrecognized elements preserved as raw `Element` values (round-trip faithful); `Element.isRaw` / `Element.rawContent` to inspect
  - `ParseResult<T>` carries parsed value plus any non-fatal `ParseWarning` list
- **Mutation helpers** on `Svg`:
  - `Svg.mapElements`, `mapElementsWhere` — transform elements recursively
  - `Svg.findById`, `findAll` — locate elements by id or predicate
  - `Svg.replaceById` — replace a named element
  - `Svg.addElement`, `addElements`, `addGroup` — append to SVG body
  - `Svg.removeById`, `removeWhere` — remove elements from SVG body (recurses into groups)
- **Mutation helpers** on `Group`:
  - `Group.mapElements`, `findById` — transform or locate elements within a group
  - `Group.removeById`, `removeWhere` — remove elements from a group (recurses into nested groups)
- **Element attribute API**:
  - `Element.getAttribute`, `withAttribute`, `removeAttribute` — read, write, remove individual attributes
  - `Element.clearAnimations`, `removeAnimationWhere`, `mapAnimations` — animation editing helpers
  - `Element.isRaw`, `rawContent`, `ofRaw` — inspect and construct raw/passthrough elements
- **Editor rendering** on `Svg`:
  - `Svg.toStringForEditing`, `toHtmlForEditing` — render SVG with ephemeral `data-edit-id` attributes encoding each element's tree position; both `<g>` tags and leaf elements are annotated
  - `Svg.parseEditPath` — parse a `data-edit-id` string back to an `int list` path
  - `Svg.findAtEditPath`, `mapAtEditPath` — locate or transform the element at a given tree path
  - `Svg.findGroupAtEditPath`, `mapGroupAtEditPath` — locate or transform the group at a given tree path
- `SvgDefinitions.addSymbol` — add a `Symbol` to a definitions block
- `SymbolDef` case added to `SvgDefinitionsContent` DU
- **`<style>` block parsing** — CSS rules inside `<style>` elements (both direct children of `<svg>` and inside `<defs>`) are parsed and applied to matching elements:
  - Class selectors (`.foo`) matched against `element.Classes`
  - Element-type selectors (`circle`, `rect`, …) matched against the element's tag name
  - ID selectors (`#myId`) matched against the element's `id` attribute
  - Multi-selector rules (`circle, .foo { … }`) supported
  - CSS comments stripped before parsing
  - Inline style attributes take precedence over stylesheet rules (sheet fills in fields not already set)
  - Extended `tryParseCssProperty` to cover all `Style` record fields: `clip-path`, `filter`, `marker-start`, `marker-mid`, `marker-end`, `stroke-miterlimit`, `mask`, `paint-order`, `vector-effect`, `shape-rendering`
- **Parse mode** — `ParseMode` DU (`Lenient` | `Strict`) controls how unknown elements are handled:
  - `Lenient` (default): unknown elements silently preserved as raw passthrough values
  - `Strict`: unknown body and definition elements each produce a `ParseWarning`; the element is still parsed as a raw passthrough
  - All entry points now have a `…With` variant accepting a `ParseMode`: `SvgParser.ofStringWith`, `ofFileWith`, `ofStreamWith`, `ofGzipStreamWith`, `ofGzipFileWith`, `ofHtmlStringWith`, `ofHtmlFileWith`
  - Existing `ofString`, `ofFile`, etc. unchanged — they use `Lenient` mode

### Changed
- **`Timing.Begin`** changed from `TimeSpan` to `TimeSpan option`; `None` omits the `begin` attribute so the animation starts immediately
- **`Timing.withResart`** renamed to **`Timing.withRestart`** (typo fix)
- **`Element.Href`**, **`TextPath.Href`**, **`LinearGradient.Href`**, **`RadialGradient.Href`** changed from `string option` / `ElementId` to `HRef option` / `HRef`; `withHref` functions updated accordingly
- **`Attribute.createHref`** now takes `HRef` instead of `string` — `#` prefix is no longer added unconditionally; use `HRef.ofId` for element references
- **`SvgParser` filter effect parsing** — `<feGaussianBlur>`, `<feOffset>`, `<feBlend>`, `<feColorMatrix>`, `<feFlood>`, `<feTurbulence>`, `<feMorphology>`, `<feDropShadow>`, `<feComposite>`, `<feMerge>` are now parsed from `<filter>` children; `result` and `in` attributes preserved
- **`SvgParser` presentation attribute parsing** — `clip-path`, `filter`, `mask`, `marker-start`, `marker-mid`, `marker-end`, `stroke-miterlimit`, `paint-order`, `vector-effect`, `shape-rendering` now read as presentation attributes (not only from `style="..."`)
- **`SvgParser` symbol id preservation** — `<symbol id="...">` now stores the symbol as a named element so the id round-trips
- **`FilterEffect.Result`** field added (`string option`); `FilterEffect.ToTag` emits `result="..."` when set
- **`ColorMatrix.Matrix`** element type changed from `int` to `float` — matrix values can now represent fractional coefficients
- **`DiffuseLighting.KernelUnitLength`** changed from `float` to `float option`; `createDiffuseLighting` and `createDiffuseLightingWithInput` no longer take a `kernelUnitLength` argument (defaults to `None`)

## [0.1.0] - 2026-03-14

### Added
- Gradients (linear and radial) with full stop support
- Stroke styling (dash arrays, line caps, line joins, miter limit)
- Clip paths (`ClipPath` module)
- Markers (arrowheads and other path decorations)
- Masks (`Mask` module)
- Patterns (`Pattern` module)
- `tspan` support within `Text` elements
- Filter effects and filter primitives (`Filter`, `FilterEffect` modules)
- SVG definitions (`SvgDefinitions`) for reusable elements
- Values-based animation support (issue #43)
- Fable/browser example (`Examples/FableClock`)

### Fixed
- 11 SVG output correctness bugs found via combination and validation analysis
- Various attribute rendering issues across shapes and styles

### Changed
- Test line coverage increased from 49% to 77%, branch coverage from 34% to 64%
- XML-validated tests using `xmllint`
- Promoted from alpha to stable release

## [0.0.20] - 2024

### Added
- Named styles scoped to specific SVG element types
- `create with class` for elements
- Additional `Length` units: `cm`, `mm`, `pt`, `in`
- Support for SVG animations and transformations
- SVG definitions support

### Changed
- Improved documentation; API docs moved to SharpVG wiki
