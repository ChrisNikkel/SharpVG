namespace SharpVG

open System.Collections.Generic
open System.Text

type Group = {
    Name: ElementId option
    Body: Body
    Transforms: seq<Transform>
}
with
    static member internal AppendTo (sb: StringBuilder) (group: Group) =
        sb.Append("<g") |> ignore
        match group.Name with
        | Some name ->
            sb.Append(' ') |> ignore
            Attribute.appendNameValue sb "id" name
        | None -> ()
        Transforms.appendAttributeTo sb group.Transforms |> ignore
        sb.Append('>') |> ignore
        for item in group.Body do
            match item with
            | Element e -> Element.appendTo sb e
            | Group g -> Group.AppendTo sb g
        sb.Append("</g>") |> ignore

    static member ToTag group =
        let bodySb = StringBuilder()
        for item in group.Body do
            match item with
            | Element e -> Element.appendTo bodySb e
            | Group g -> Group.AppendTo bodySb g
        let body = bodySb.ToString()

        let attributes =
            [
                group.Name |> Option.map (Attribute.createXML "id")
                (if group.Transforms |> Seq.isEmpty then None else Some (group.Transforms |> Transforms.toAttribute))
            ]
            |> List.choose id

        (if attributes |> List.isEmpty then Tag.create "g" else Tag.create "g" |> (Tag.withAttributes attributes)) |> Tag.withBody body

    override this.ToString() =
        let sb = StringBuilder(128)
        Group.AppendTo sb this
        sb.ToString()

and GroupElement =
    | Group of Group
    | Element of Element
and Body =
    seq<GroupElement>

module Group =
    let empty =
        { Name = None; Body = AppendSeq.empty<GroupElement>; Transforms = AppendSeq.empty }

    let create =
        empty

    let ofSeq seq =
        {
            Name = None
            Body = seq |> Seq.map Element |> Seq.toArray :> seq<GroupElement>
            Transforms = AppendSeq.empty
        }

    let ofList list =
        {
            Name = None
            Body = list |> List.map Element |> Array.ofList :> seq<GroupElement>
            Transforms = AppendSeq.empty
        }

    let ofArray array =
        {
            Name = None
            Body = array |> Array.map Element :> seq<GroupElement>
            Transforms = AppendSeq.empty
        }

    let withBody body (group:Group) =
        { group with Body = body }

    let withTransforms transforms (group:Group) =
        { group with Transforms = transforms }

    let withTransform transform (group:Group) =
        { group with Transforms = [| transform |] }

    let withName name (group:Group) =
        { group with Name = Option.ofObj name }

    let addTransform transform group =
        group |> withTransforms (AppendSeq.prependOne transform group.Transforms)

    let addElements elements group =
        group |> withBody (AppendSeq.appendMany (elements |> Seq.map Element) group.Body)

    let addElement element group =
        group |> withBody (AppendSeq.appendOne (Element element) group.Body)

    let asCartesian x y group =
        group
        |> withTransform (Transform.createScale (UserSpace 1.0) |> Transform.withY (UserSpace -1.0))
        |> addTransform (Transform.createTranslate x |> Transform.withY y)

    let rec mapElements (f: Element -> Element) (group: Group) : Group =
        { group with
            Body =
                group.Body
                |> Seq.map (function
                    | Element e when not (Element.isRaw e) -> Element (f e)
                    | Group g   -> Group (mapElements f g)
                    | other -> other)
                |> Seq.toArray :> seq<GroupElement> }

    let rec findById (id: ElementId) (group: Group) : Element option =
        group.Body |> Seq.tryPick (function
            | Element e when e.Name = Some id -> Some e
            | Group g -> findById id g
            | _ -> None)

    let rec removeById (id: ElementId) (group: Group) : Group =
        { group with
            Body =
                group.Body
                |> Seq.choose (function
                    | Element e when e.Name = Some id -> None
                    | Group g -> Some (Group (removeById id g))
                    | other -> Some other)
                |> Seq.toArray :> seq<GroupElement> }

    let rec removeWhere (predicate: Element -> bool) (group: Group) : Group =
        { group with
            Body =
                group.Body
                |> Seq.choose (function
                    | Element e when not (Element.isRaw e) && predicate e -> None
                    | Group g -> Some (Group (removeWhere predicate g))
                    | other -> Some other)
                |> Seq.toArray :> seq<GroupElement> }

    let rec internal collectNamedStyles (acc: HashSet<Style>) (group: Group) =
        for item in group.Body do
            match item with
            | Element e ->
                match e.Style with
                | Some s when Style.isNamed s -> acc.Add(s) |> ignore
                | _ -> ()
            | Group g -> collectNamedStyles acc g

    let rec toStyleSet group =
        let acc = HashSet<Style>()
        let rec collect g =
            for item in g.Body do
                match item with
                | Element e ->
                    match e.Style with
                    | Some s -> acc.Add(s) |> ignore
                    | None -> ()
                | Group child -> collect child
        collect group
        Set.ofSeq acc

    let internal appendTo (sb: StringBuilder) (group: Group) =
        Group.AppendTo sb group

    let toTag group =
        Group.ToTag group

    let toString (group : Group) =
        group.ToString()

module Body =
    let internal appendTo (sb: StringBuilder) (body: Body) =
        for item in body do
            match item with
            | Group g -> Group.appendTo sb g
            | Element e -> Element.appendTo sb e

    let toString body =
        let sb = StringBuilder(256)
        appendTo sb body
        sb.ToString()

    let internal collectNamedStyles (acc: HashSet<Style>) (body: Body) =
        for item in body do
            match item with
            | Group g -> Group.collectNamedStyles acc g
            | Element e ->
                match e.Style with
                | Some s when Style.isNamed s -> acc.Add(s) |> ignore
                | _ -> ()

    let toStyles body =
        let acc = HashSet<Style>()
        for item in body do
            match item with
            | Group g ->
                for s in Group.toStyleSet g do
                    acc.Add(s) |> ignore
            | Element e ->
                match e.Style with
                | Some s -> acc.Add(s) |> ignore
                | None -> ()
        Set.ofSeq acc |> Set.toSeq
