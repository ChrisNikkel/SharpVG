namespace SharpVG

open System.Text

type ElementContent =
    | TagContent of Tag
    | RawContent of RawElement

type Element = {
        Name: ElementId option
        Classes: seq<string>
        Content: ElementContent
        Style: Style option
        Href: HRef option
        Transforms: seq<Transform>
        Animations: seq<Animation>
    }
with
    static member private emptyRawTag =
        {
            Name = ""
            Attributes = List.empty
            Body = None
        }

    static member ToTag element =
        match element.Content with
        | TagContent t -> t
        | RawContent _ -> Element.emptyRawTag

    static member ToFullTag element =
        let baseTag =
            match element.Content with
            | TagContent t -> t
            | RawContent _ -> Element.emptyRawTag

        let styleClass =
            match element.Style with
                | Some s -> s.Name
                | None -> None

        let classes =
            match styleClass with
                | Some n -> element.Classes |> Seq.append (Seq.singleton n)
                | None -> element.Classes

        let attributes =
            [
                    element.Name |> Option.map (Attribute.createCSS "id" >> List.singleton)
                    (let joined = classes |> String.concat " " in if joined = "" then None else Some [Attribute.createCSS "class" joined])
                    element.Style |> Option.filter (not << Style.isNamed) |> Option.map Style.toAttributes
                    element.Href |> Option.map (HRef.toString >> Attribute.createCSS "href" >> List.singleton)
                    if Seq.isEmpty element.Transforms then None else Some [ element.Transforms |> Transforms.toAttribute ]
            ]
            |> List.choose id
            |> List.concat

        baseTag
        |> Tag.insertAttributes attributes
        |> if element.Animations |> Seq.isEmpty then id else Tag.addBody (element.Animations |> Seq.map Animation.toString |> String.concat "")

    static member internal AppendTo (sb: StringBuilder) (element: Element) =
        match element.Content with
        | RawContent r ->
            RawElement.appendTo sb r
        | TagContent baseTag ->
            sb.Append('<').Append(baseTag.Name) |> ignore

            let emittedId =
                match element.Name with
                | Some name ->
                    sb.Append(' ') |> ignore
                    Attribute.appendNameValue sb "id" name
                    true
                | None -> false

            let styleClass =
                match element.Style with
                | Some s -> s.Name
                | None -> None

            let emittedClass =
                let mutable hasClass = false
                let mutable firstClass = true
                let appendClass (c: string) =
                    if not (System.String.IsNullOrEmpty c) then
                        if not hasClass then
                            sb.Append(" class=\"") |> ignore
                            hasClass <- true
                        if not firstClass then
                            sb.Append(' ') |> ignore
                        firstClass <- false
                        Attribute.AppendEscapedValue sb c
                match styleClass with
                | Some n ->
                    sb.Append(" class=\"") |> ignore
                    hasClass <- true
                    firstClass <- false
                    Attribute.AppendEscapedValue sb n
                | None -> ()
                for c in element.Classes do
                    if hasClass then
                        sb.Append(' ') |> ignore
                        Attribute.AppendEscapedValue sb c
                    else
                        appendClass c
                if hasClass then
                    sb.Append('"') |> ignore
                hasClass

            let inlineStyle =
                match element.Style with
                | Some s when not (Style.isNamed s) ->
                    Style.AppendAttributesTo sb s
                    Some s
                | _ -> None

            let emittedHref =
                match element.Href with
                | Some href ->
                    sb.Append(' ') |> ignore
                    Attribute.appendNameValue sb "href" (HRef.toString href)
                    true
                | None -> false

            let emittedTransform = Transforms.appendAttributeTo sb element.Transforms

            // Emit baseTag attributes, skipping any name already emitted by element-level fields
            // or duplicated earlier in baseTag.Attributes (matching Tag.insertAttributes distinctBy semantics).
            let isOverridden (name: string) =
                (emittedId && name = "id")
                || (emittedClass && name = "class")
                || (emittedHref && name = "href")
                || (emittedTransform && name = "transform")
                || (match inlineStyle with | Some s -> Style.HasAttribute name s | None -> false)

            match baseTag.Attributes with
            | [] -> ()
            | [ single ] ->
                if not (isOverridden single.Name) then
                    sb.Append(' ') |> ignore
                    Attribute.appendTo sb single
            | attrs ->
                let rec emitAttrs (emittedNames: string list) (remaining: Attribute list) =
                    match remaining with
                    | [] -> ()
                    | attr :: rest ->
                        if isOverridden attr.Name || List.contains attr.Name emittedNames then
                            emitAttrs emittedNames rest
                        else
                            sb.Append(' ') |> ignore
                            Attribute.appendTo sb attr
                            emitAttrs (attr.Name :: emittedNames) rest
                emitAttrs [] attrs

            let mutable hasBody = false
            match baseTag.Body with
            | Some body ->
                sb.Append('>').Append(body) |> ignore
                hasBody <- true
            | None -> ()

            for anim in element.Animations do
                if not hasBody then
                    sb.Append('>') |> ignore
                    hasBody <- true
                Tag.appendTo sb (Animation.ToTag anim)

            if hasBody then
                sb.Append("</").Append(baseTag.Name).Append('>') |> ignore
            else
                sb.Append("/>") |> ignore

    override this.ToString() =
        match this.Content with
        | RawContent r -> RawElement.toString r
        | TagContent _ ->
            let sb = StringBuilder(128)
            Element.AppendTo sb this
            sb.ToString()

module Element =

    // TODO: Move away from static member to just member
    let inline create< ^T when ^T: (static member ToTag: ^T -> Tag)> taggable =
        {
            Name = None
            Classes = Seq.empty
            Content = TagContent (^T : (static member ToTag: ^T -> Tag) (taggable))
            Style = None
            Href = None
            Transforms = Seq.empty
            Animations = Seq.empty
        }

    let inline createWithStyle< ^T when ^T: (static member ToTag: ^T -> Tag)> style taggable =
        {
            Name = None
            Classes = Seq.empty
            Content = TagContent (^T : (static member ToTag: ^T -> Tag) (taggable))
            Style = Some(style)
            Href = None
            Transforms = Seq.empty
            Animations = Seq.empty
        }

    let inline createWithClass< ^T when ^T: (static member ToTag: ^T -> Tag)> theClass taggable =
        {
            Name = None
            Content = TagContent (^T : (static member ToTag: ^T -> Tag) (taggable))
            Classes = Seq.singleton theClass
            Style = None
            Href = None
            Transforms = Seq.empty
            Animations = Seq.empty
        }

    let inline createWithClasses< ^T when ^T: (static member ToTag: ^T -> Tag)> classes taggable =
        {
            Name = None
            Content = TagContent (^T : (static member ToTag: ^T -> Tag) (taggable))
            Classes = classes
            Style = None
            Href = None
            Transforms = Seq.empty
            Animations = Seq.empty
        }

    let inline createWithName< ^T when ^T: (static member ToTag: ^T -> Tag)> name taggable =
        {
            Name = Option.ofObj name
            Classes = Seq.empty
            Content = TagContent (^T : (static member ToTag: ^T -> Tag) (taggable))
            Style = None
            Href = None
            Transforms = Seq.empty
            Animations = Seq.empty
        }

    let inline createFull< ^T when ^T: (static member ToTag: ^T -> Tag)> name classes style transform animations taggable =
        {
            Name = name
            Classes = classes
            Content = TagContent (^T : (static member ToTag: ^T -> Tag) (taggable))
            Style = style
            Href = None
            Transforms = transform
            Animations = animations
        }

    let withStyle style element =
        { element with Style = Some style }

    let withTransform transform element =
        { element with Transforms = Seq.singleton transform }

    let withTransforms transforms element =
        { element with Transforms = transforms }

    let withAnimation animation element =
        { element with Animations = Seq.singleton animation }

    let withAnimations animations element =
        { element with Animations = animations }

    let addAnimation animation element =
        { element with Animations = AppendSeq.prependOne animation element.Animations }

    let withName name (element : Element) =
        { element with Name = Some name }

    let withHref href (element : Element) =
        { element with Href = Some href }

    let withClass className element =
        { element with Classes = Seq.singleton className }

    let withClasses classes element =
        { element with Classes = classes }

    let addClass className element =
        { element with Classes = AppendSeq.prependOne className element.Classes }

    let internal appendTo (sb: StringBuilder) (element: Element) =
        Element.AppendTo sb element

    let tryGetName element =
        element.Name

    let isNamed (element : Element) =
        element.Name.IsSome

    let toTag =
        Element.ToTag

    let toString (element : Element) =
        element.ToString()

    let ofRaw (rawElement: RawElement) : Element =
        {
            Name = None
            Classes = Seq.empty
            Content = RawContent rawElement
            Style = None
            Href = None
            Transforms = Seq.empty
            Animations = Seq.empty
        }

    let isRaw (element: Element) : bool =
        match element.Content with
        | RawContent _ -> true
        | TagContent _ -> false

    let rawContent (element: Element) : RawElement option =
        match element.Content with
        | RawContent r -> Some r
        | TagContent _ -> None

    let setTo timing newElement element =
        let attributesDiff = ((newElement |> toTag).Attributes |> Set.ofList) - ((element |> toTag).Attributes |> Set.ofList) |> Set.toList
        element |> withAnimations (attributesDiff |> List.map (fun {Name = n; Value = v; Type = t} -> Animation.createSet timing t n v))

    let getAttribute (name: string) (element: Element) : string option =
        match element.Content with
        | TagContent t -> t.Attributes |> List.tryFind (fun a -> a.Name = name) |> Option.map _.Value
        | RawContent r -> r.Attributes |> List.tryFind (fun a -> a.Name = name) |> Option.map _.Value

    let withAttribute (name: string) (value: string) (element: Element) : Element =
        match element.Content with
        | TagContent t ->
            { element with Content = TagContent (t |> Tag.insertAttributes [Attribute.createXML name value]) }
        | RawContent r ->
            let updated = Attribute.createXML name value :: (r.Attributes |> List.filter (fun a -> a.Name <> name))
            { element with Content = RawContent { r with Attributes = updated } }

    let removeAttribute (name: string) (element: Element) : Element =
        match element.Content with
        | TagContent t ->
            { element with Content = TagContent { t with Attributes = t.Attributes |> List.filter (fun a -> a.Name <> name) } }
        | RawContent r ->
            { element with Content = RawContent { r with Attributes = r.Attributes |> List.filter (fun a -> a.Name <> name) } }

    let clearAnimations (element: Element) : Element =
        { element with Animations = Seq.empty }

    let removeAnimationWhere (predicate: Animation -> bool) (element: Element) : Element =
        { element with Animations = element.Animations |> Seq.filter (predicate >> not) }

    let mapAnimations (f: Animation -> Animation) (element: Element) : Element =
        { element with Animations = element.Animations |> Seq.map f }
