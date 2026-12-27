namespace SharpVG

open System.Collections.Generic
open System.Text

type SvgDefinitionsContent =
    | ElementDef of Element
    | GroupDef of Group
    | GradientDef of Gradient
    | ClipPathDef of ClipPath
    | MarkerDef of Marker
    | FilterDef of Filter
    | MaskDef of Mask
    | PatternDef of Pattern
    | SymbolDef of Symbol
    | RawDef of RawElement

type SvgDefinitions = {
    Contents: seq<SvgDefinitionsContent>
}
with
    static member internal AppendTo (sb: StringBuilder) (definitions: SvgDefinitions) =
        sb.Append("<defs>") |> ignore
        for item in definitions.Contents do
            match item with
            | ElementDef e -> Element.appendTo sb e
            | GroupDef g -> Group.appendTo sb g
            | GradientDef g -> sb.Append(Gradient.toString g) |> ignore
            | ClipPathDef cp -> sb.Append(ClipPath.toString cp) |> ignore
            | MarkerDef m -> sb.Append(Marker.toString m) |> ignore
            | FilterDef f -> sb.Append(Filter.toString f) |> ignore
            | MaskDef m -> sb.Append(Mask.toString m) |> ignore
            | PatternDef p -> sb.Append(Pattern.toString p) |> ignore
            | SymbolDef s -> sb.Append(Symbol.toString s) |> ignore
            | RawDef r -> RawElement.appendTo sb r
        sb.Append("</defs>") |> ignore

    static member ToTag definitions =
        let bodySb = StringBuilder()
        for item in definitions.Contents do
            match item with
            | ElementDef e -> Element.appendTo bodySb e
            | GroupDef g -> Group.appendTo bodySb g
            | GradientDef g -> bodySb.Append(Gradient.toString g) |> ignore
            | ClipPathDef cp -> bodySb.Append(ClipPath.toString cp) |> ignore
            | MarkerDef m -> bodySb.Append(Marker.toString m) |> ignore
            | FilterDef f -> bodySb.Append(Filter.toString f) |> ignore
            | MaskDef m -> bodySb.Append(Mask.toString m) |> ignore
            | PatternDef p -> bodySb.Append(Pattern.toString p) |> ignore
            | SymbolDef s -> bodySb.Append(Symbol.toString s) |> ignore
            | RawDef r -> RawElement.appendTo bodySb r
        Tag.create "defs"
        |> Tag.withBody (bodySb.ToString())

    override this.ToString() =
        let sb = StringBuilder(128)
        SvgDefinitions.AppendTo sb this
        sb.ToString()

module SvgDefinitions =
    let empty = { Contents = AppendSeq.empty }

    let create = empty

    let withContents contents (definitions: SvgDefinitions) =
        { definitions with Contents = contents }

    let addElement element (definitions: SvgDefinitions) =
        { definitions with Contents = AppendSeq.appendOne (ElementDef element) definitions.Contents }

    let addGroup group (definitions: SvgDefinitions) =
        { definitions with Contents = AppendSeq.appendOne (GroupDef group) definitions.Contents }

    let addGradient gradient (definitions: SvgDefinitions) =
        { definitions with Contents = AppendSeq.appendOne (GradientDef gradient) definitions.Contents }

    let addClipPath clipPath (definitions: SvgDefinitions) =
        { definitions with Contents = AppendSeq.appendOne (ClipPathDef clipPath) definitions.Contents }

    let addMarker marker (definitions: SvgDefinitions) =
        { definitions with Contents = AppendSeq.appendOne (MarkerDef marker) definitions.Contents }

    let addFilter filter (definitions: SvgDefinitions) =
        { definitions with Contents = AppendSeq.appendOne (FilterDef filter) definitions.Contents }

    let addMask mask (definitions: SvgDefinitions) =
        { definitions with Contents = AppendSeq.appendOne (MaskDef mask) definitions.Contents }

    let addPattern pattern (definitions: SvgDefinitions) =
        { definitions with Contents = AppendSeq.appendOne (PatternDef pattern) definitions.Contents }

    let addSymbol symbol (definitions: SvgDefinitions) =
        { definitions with Contents = AppendSeq.appendOne (SymbolDef symbol) definitions.Contents }

    let addElements elements (definitions: SvgDefinitions) =
        { definitions with Contents = AppendSeq.appendMany (elements |> Seq.map ElementDef) definitions.Contents }

    let internal collectNamedStyles (acc: HashSet<Style>) (definitions: SvgDefinitions) =
        for item in definitions.Contents do
            match item with
            | ElementDef e ->
                match e.Style with
                | Some s when Style.isNamed s -> acc.Add(s) |> ignore
                | _ -> ()
            | GroupDef g -> Group.collectNamedStyles acc g
            | SymbolDef sym ->
                for e in sym.Elements do
                    match e.Style with
                    | Some s when Style.isNamed s -> acc.Add(s) |> ignore
                    | _ -> ()
            | _ -> ()

    let toStyles (definitions: SvgDefinitions) =
        let acc = HashSet<Style>()
        for item in definitions.Contents do
            match item with
            | ElementDef e ->
                match e.Style with
                | Some s -> acc.Add(s) |> ignore
                | None -> ()
            | GroupDef g ->
                for s in Group.toStyleSet g do
                    acc.Add(s) |> ignore
            | SymbolDef sym ->
                for e in sym.Elements do
                    match e.Style with
                    | Some s -> acc.Add(s) |> ignore
                    | None -> ()
            | _ -> ()
        Set.ofSeq acc |> Set.toSeq

    let internal appendTo (sb: StringBuilder) (definitions: SvgDefinitions) =
        SvgDefinitions.AppendTo sb definitions

    let toTag =
        SvgDefinitions.ToTag

    let toString (definitions: SvgDefinitions) =
        definitions.ToString()
