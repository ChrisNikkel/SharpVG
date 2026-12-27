namespace SharpVG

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

    override this.ToString() =
        match this.Content with
        | RawContent r -> RawElement.toString r
        | TagContent _ -> this |> Element.ToFullTag |> Tag.toString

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
        { element with Animations = element.Animations |> Seq.append (Seq.singleton animation) }

    let withName name (element : Element) =
        { element with Name = Some name }

    let withHref href (element : Element) =
        { element with Href = Some href }

    let withClass className element =
        { element with Classes = Seq.singleton className }

    let withClasses classes element =
        { element with Classes = classes }

    let addClass className element =
        { element with Classes = (element.Classes |> Seq.append (Seq.singleton className)) }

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
