namespace SharpVG

open System.Text

type Visibility =
    | Visible
    | Hidden
    | Collapse
with
    override this.ToString() =
        match this with
        | Visible -> "visible"
        | Hidden -> "hidden"
        | Collapse -> "collapse"

type Display =
    | Inline
    | DisplayNone
with
    override this.ToString() =
        match this with
        | Inline -> "inline"
        | DisplayNone -> "none"

type StrokeLinecap =
    | ButtLinecap
    | RoundLinecap
    | SquareLinecap
with
    override this.ToString() =
        match this with
        | ButtLinecap -> "butt"
        | RoundLinecap -> "round"
        | SquareLinecap -> "square"

type StrokeLinejoin =
    | MiterLinejoin
    | RoundLinejoin
    | BevelLinejoin
with
    override this.ToString() =
        match this with
        | MiterLinejoin -> "miter"
        | RoundLinejoin -> "round"
        | BevelLinejoin -> "bevel"

type FillRule =
    | NonZero
    | EvenOdd
with
    override this.ToString() =
        match this with
        | NonZero -> "nonzero"
        | EvenOdd -> "evenodd"

type PaintLayer =
    | FillLayer
    | StrokeLayer
    | MarkersLayer
with
    override this.ToString() =
        match this with
        | FillLayer -> "fill"
        | StrokeLayer -> "stroke"
        | MarkersLayer -> "markers"

type VectorEffect =
    | VectorEffectNone
    | NonScalingStroke
    | NonScalingSize
    | NonRotation
    | FixedPosition
with
    override this.ToString() =
        match this with
        | VectorEffectNone -> "none"
        | NonScalingStroke -> "non-scaling-stroke"
        | NonScalingSize -> "non-scaling-size"
        | NonRotation -> "non-rotation"
        | FixedPosition -> "fixed-position"

type ShapeRendering =
    | ShapeRenderingAuto
    | OptimizeSpeed
    | CrispEdges
    | GeometricPrecision
with
    override this.ToString() =
        match this with
        | ShapeRenderingAuto -> "auto"
        | OptimizeSpeed -> "optimizeSpeed"
        | CrispEdges -> "crispEdges"
        | GeometricPrecision -> "geometricPrecision"

type Style =
    {
        Fill : Color option;
        Stroke : Color option;
        StrokeWidth : Length option;
        Opacity: float option;
        FillOpacity: float option;
        Name: string option;
        StrokeLinecap: StrokeLinecap option;
        StrokeLinejoin: StrokeLinejoin option;
        StrokeDashArray: float list option;
        StrokeDashOffset: float option;
        FillRule: FillRule option;
        ClipPath: string option;
        Filter: string option;
        MarkerStart: string option;
        MarkerMid: string option;
        MarkerEnd: string option;
        StrokeMiterLimit: float option;
        Mask: string option;
        Visibility: Visibility option;
        Display: Display option;
        PaintOrder: PaintLayer list option;
        VectorEffect: VectorEffect option;
        ShapeRendering: ShapeRendering option;
    }
with
    static member private MapToString f style =
        [
            style.Stroke |> Option.map (Color.toString >> (f "stroke"));
            style.StrokeWidth |> Option.map (Length.toString >> (f "stroke-width"));
            style.Fill |> Option.map (Color.toString >> (f "fill"));
            style.Opacity |> Option.map (string >> (f "opacity"));
            style.FillOpacity |> Option.map (string >> (f "fill-opacity"));
            style.StrokeLinecap |> Option.map (fun lc -> f "stroke-linecap" (lc.ToString()));
            style.StrokeLinejoin |> Option.map (fun lj -> f "stroke-linejoin" (lj.ToString()));
            style.StrokeDashArray |> Option.map (fun da -> f "stroke-dasharray" (da |> List.map string |> String.concat ","));
            style.StrokeDashOffset |> Option.map (string >> (f "stroke-dashoffset"));
            style.FillRule |> Option.map (fun fr -> f "fill-rule" (fr.ToString()));
            style.ClipPath |> Option.map (fun id -> f "clip-path" ("url(#" + Markup.escapeCssIdentifier id + ")"));
            style.Filter |> Option.map (fun id -> f "filter" ("url(#" + Markup.escapeCssIdentifier id + ")"));
            style.MarkerStart |> Option.map (fun id -> f "marker-start" ("url(#" + Markup.escapeCssIdentifier id + ")"));
            style.MarkerMid |> Option.map (fun id -> f "marker-mid" ("url(#" + Markup.escapeCssIdentifier id + ")"));
            style.MarkerEnd |> Option.map (fun id -> f "marker-end" ("url(#" + Markup.escapeCssIdentifier id + ")"));
            style.StrokeMiterLimit |> Option.map (string >> (f "stroke-miterlimit"));
            style.Mask |> Option.map (fun id -> f "mask" ("url(#" + Markup.escapeCssIdentifier id + ")"));
            style.Visibility |> Option.map (fun v -> f "visibility" (v.ToString()));
            style.Display |> Option.map (fun d -> f "display" (d.ToString()));
            style.PaintOrder |> Option.map (fun layers -> f "paint-order" (if List.isEmpty layers then "normal" else layers |> List.map (fun l -> l.ToString()) |> String.concat " "));
            style.VectorEffect |> Option.map (fun ve -> f "vector-effect" (ve.ToString()));
            style.ShapeRendering |> Option.map (fun sr -> f "shape-rendering" (sr.ToString()));
        ] |> List.choose id

    static member ToAttributes style =
        Style.MapToString Attribute.createCSS style

    static member internal AppendAttributesTo (sb: StringBuilder) (style: Style) =
        let inline appendAttr name value =
            sb.Append(' ') |> ignore
            Attribute.appendNameValue sb name value
        match style.Stroke with | Some v -> appendAttr "stroke" (Color.toString v) | None -> ()
        match style.StrokeWidth with | Some v -> appendAttr "stroke-width" (Length.toString v) | None -> ()
        match style.Fill with | Some v -> appendAttr "fill" (Color.toString v) | None -> ()
        match style.Opacity with | Some v -> appendAttr "opacity" (string v) | None -> ()
        match style.FillOpacity with | Some v -> appendAttr "fill-opacity" (string v) | None -> ()
        match style.StrokeLinecap with | Some v -> appendAttr "stroke-linecap" (v.ToString()) | None -> ()
        match style.StrokeLinejoin with | Some v -> appendAttr "stroke-linejoin" (v.ToString()) | None -> ()
        match style.StrokeDashArray with
        | Some da ->
            sb.Append(" stroke-dasharray=\"") |> ignore
            let mutable first = true
            for d in da do
                if not first then sb.Append(',') |> ignore
                first <- false
                sb.Append(string d) |> ignore
            sb.Append('"') |> ignore
        | None -> ()
        match style.StrokeDashOffset with | Some v -> appendAttr "stroke-dashoffset" (string v) | None -> ()
        match style.FillRule with | Some v -> appendAttr "fill-rule" (v.ToString()) | None -> ()
        match style.ClipPath with | Some id -> appendAttr "clip-path" ("url(#" + Markup.escapeCssIdentifier id + ")") | None -> ()
        match style.Filter with | Some id -> appendAttr "filter" ("url(#" + Markup.escapeCssIdentifier id + ")") | None -> ()
        match style.MarkerStart with | Some id -> appendAttr "marker-start" ("url(#" + Markup.escapeCssIdentifier id + ")") | None -> ()
        match style.MarkerMid with | Some id -> appendAttr "marker-mid" ("url(#" + Markup.escapeCssIdentifier id + ")") | None -> ()
        match style.MarkerEnd with | Some id -> appendAttr "marker-end" ("url(#" + Markup.escapeCssIdentifier id + ")") | None -> ()
        match style.StrokeMiterLimit with | Some v -> appendAttr "stroke-miterlimit" (string v) | None -> ()
        match style.Mask with | Some id -> appendAttr "mask" ("url(#" + Markup.escapeCssIdentifier id + ")") | None -> ()
        match style.Visibility with | Some v -> appendAttr "visibility" (v.ToString()) | None -> ()
        match style.Display with | Some v -> appendAttr "display" (v.ToString()) | None -> ()
        match style.PaintOrder with
        | Some layers ->
            if List.isEmpty layers then
                appendAttr "paint-order" "normal"
            else
                sb.Append(" paint-order=\"") |> ignore
                let mutable first = true
                for l in layers do
                    if not first then sb.Append(' ') |> ignore
                    first <- false
                    sb.Append(l.ToString()) |> ignore
                sb.Append('"') |> ignore
        | None -> ()
        match style.VectorEffect with | Some v -> appendAttr "vector-effect" (v.ToString()) | None -> ()
        match style.ShapeRendering with | Some v -> appendAttr "shape-rendering" (v.ToString()) | None -> ()

    static member internal HasAttribute (name: string) (style: Style) =
        match name with
        | "stroke" -> style.Stroke.IsSome
        | "stroke-width" -> style.StrokeWidth.IsSome
        | "fill" -> style.Fill.IsSome
        | "opacity" -> style.Opacity.IsSome
        | "fill-opacity" -> style.FillOpacity.IsSome
        | "stroke-linecap" -> style.StrokeLinecap.IsSome
        | "stroke-linejoin" -> style.StrokeLinejoin.IsSome
        | "stroke-dasharray" -> style.StrokeDashArray.IsSome
        | "stroke-dashoffset" -> style.StrokeDashOffset.IsSome
        | "fill-rule" -> style.FillRule.IsSome
        | "clip-path" -> style.ClipPath.IsSome
        | "filter" -> style.Filter.IsSome
        | "marker-start" -> style.MarkerStart.IsSome
        | "marker-mid" -> style.MarkerMid.IsSome
        | "marker-end" -> style.MarkerEnd.IsSome
        | "stroke-miterlimit" -> style.StrokeMiterLimit.IsSome
        | "mask" -> style.Mask.IsSome
        | "visibility" -> style.Visibility.IsSome
        | "display" -> style.Display.IsSome
        | "paint-order" -> style.PaintOrder.IsSome
        | "vector-effect" -> style.VectorEffect.IsSome
        | "shape-rendering" -> style.ShapeRendering.IsSome
        | _ -> false

    static member ToString style =
        let stylePartToString name value = name + ":" + value
        Style.MapToString stylePartToString style  |> String.concat ";"

    static member ToCssString style =
        match style.Name with
        | Some name when not (Markup.isSafeCssSelector name) ->
            invalidArg "style" (sprintf "Unsafe style name for a CSS selector: %A" name)
        | _ -> ()
        let cssName =
            match style.Name with
            | Some name  when name.Contains(".") -> name
            | Some name -> ("." + name) + " "
            | None -> ""
        cssName + "{" + (style |> Style.ToString) + "}"
    static member ToTag style =
        Tag.create "style"
        |> Tag.withAttribute (Attribute.createCSS "type" "text/css")
        |> Tag.withBody (Tag.toCData (Style.ToCssString style))

    override this.ToString() =
        this |> Style.ToString

type Styles =
    {
        Styles: seq<Style>
    }
with
    static member ToTag styles =
        Tag.create "style"
        |> Tag.withAttribute (Attribute.createCSS "type" "text/css")
        |> Tag.withBody (Tag.toCData (styles |> Seq.map Style.ToCssString |> String.concat " "))

module Style =
    let empty =
        { Fill = None; Stroke = None; StrokeWidth = None; Opacity = None; FillOpacity = None; Name = None;
          StrokeLinecap = None; StrokeLinejoin = None; StrokeDashArray = None; StrokeDashOffset = None;
          FillRule = None; ClipPath = None; Filter = None; MarkerStart = None; MarkerMid = None; MarkerEnd = None;
          StrokeMiterLimit = None; Mask = None; Visibility = None; Display = None;
          PaintOrder = None; VectorEffect = None; ShapeRendering = None }

    let withName name (style : Style) =
        if not (isNull name) && not (Markup.isSafeCssSelector name) then
            invalidArg "name" (sprintf "Unsafe style name for a CSS selector: %A" name)
        { style with Name = Option.ofObj name }

    let createWithPen pen =
        { empty with Stroke = Some(pen.Color); Opacity = Some(pen.Opacity); StrokeWidth = Some(pen.Width) }

    let withStrokePen pen style =
        { style with Stroke = Some(pen.Color); Opacity = Some(pen.Opacity); StrokeWidth = Some(pen.Width) }

    let withFillPen pen style =
        { style with Fill = Some(pen.Color); FillOpacity = Some(pen.Opacity) }

    let withFill fill style =
        { style with Fill = Some(fill) }

    let withStroke stroke (style : Style) =
        { style with Stroke = Some(stroke) }

    let withStrokeWidth strokeWidth style =
        { style with StrokeWidth = Some(strokeWidth) }

    let withOpacity opacity (style : Style) =
        { style with Opacity = Some(opacity) }

    let withFillOpacity opacity style =
        { style with FillOpacity = Some(opacity) }

    let create fill stroke strokeWidth opacity fillOpacity =
        { empty with Fill = Some(fill); Stroke = Some(stroke); StrokeWidth = Some(strokeWidth); Opacity = Some(opacity); FillOpacity = Some(fillOpacity) }

    let createNamed fill stroke strokeWidth opacity fillOpacity name =
        if not (isNull name) && not (Markup.isSafeCssSelector name) then
            invalidArg "name" (sprintf "Unsafe style name for a CSS selector: %A" name)
        {
            empty with
                Fill = Some(fill)
                Stroke = Some(stroke)
                StrokeWidth = Some(strokeWidth)
                Opacity = Some(opacity)
                FillOpacity = Some(fillOpacity)
                Name = Option.ofObj name
        }

    let createWithFill fill =
        empty |> withFill fill

    let createWithStroke stroke =
        empty |> withStroke stroke

    let createWithStrokeWidth strokeWidth =
        empty |> withStrokeWidth strokeWidth

    let createWithOpacity opacity =
        empty |> withOpacity opacity

    let createWithFillOpacity opacity =
        empty |> withFillOpacity opacity

    let withStrokeLinecap linecap style =
        { style with StrokeLinecap = Some linecap }

    let withStrokeLinejoin linejoin style =
        { style with StrokeLinejoin = Some linejoin }

    let withStrokeDashArray dashArray style =
        { style with StrokeDashArray = Some dashArray }

    let withStrokeDashOffset dashOffset style =
        { style with StrokeDashOffset = Some dashOffset }

    let withFillRule fillRule style =
        { style with FillRule = Some fillRule }

    let withClipPath id style =
        { style with ClipPath = Some id }

    let withFilter id style =
        { style with Filter = Some id }

    let withMarkerStart id style =
        { style with MarkerStart = Some id }

    let withMarkerMid id style =
        { style with MarkerMid = Some id }

    let withMarkerEnd id style =
        { style with MarkerEnd = Some id }

    let withStrokeMiterLimit limit style =
        { style with StrokeMiterLimit = Some limit }

    let withMask id style =
        { style with Mask = Some id }

    let withVisibility visibility style =
        { style with Visibility = Some visibility }

    let withDisplay display style =
        { style with Display = Some display }

    let withPaintOrder paintOrder style =
        { style with PaintOrder = Some paintOrder }

    let withVectorEffect vectorEffect style =
        { style with VectorEffect = Some vectorEffect }

    let withShapeRendering shapeRendering style =
        { style with ShapeRendering = Some shapeRendering }

    let createWithName name =
        empty |> withName name

    let isNamed style =
        style.Name.IsSome

    let toAttributes =
        Style.ToAttributes

    let toString =
        Style.ToString

    let toAttribute style =
        Attribute.createCSS "style" (toString style)

    let toCssString =
        Style.ToCssString

    /// Format this style as a CSS type-selector rule targeting all SVG elements with the given tag name
    /// (e.g. "circle" -> "circle {fill:orange;stroke:black}").
    let toElementCssString (elementName: string) (style: Style) =
        Markup.validateName "element" elementName
        elementName + " {" + Style.ToString style + "}"

    let toTag =
        Style.ToTag

module Styles =
    let toTag =
        Styles.ToTag

    let toString styles =
        styles |> toTag |> Tag.toString

    let named styles =
        styles |> Seq.filter Style.isNamed
