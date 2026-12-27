namespace SharpVG

type Tag =
    {
        Name: string;
        Attributes: Attribute list;
        Body: string option;
    }
with
    override this.ToString() =
        let attributesToString attributes = (attributes |> List.map Attribute.toString |> String.concat " ")
        match (List.isEmpty this.Attributes), this with
        | false, { Name = n; Attributes = a; Body = Some(b) } -> "<" + n + " " + (attributesToString a) + ">" + b + "</" + n + ">"
        | false, { Name = n; Attributes = a; Body = None } -> "<" + n + " " + (attributesToString a) + "/>"
        | true, { Name = n; Attributes = a; Body = Some(b) } -> "<" + n + ">" + b + "</" + n + ">"
        | true, { Name = n; Attributes = a; Body = None } -> "<" + n + "/>"

module Tag =

    /// Escape text for use as XML character data (element body).
    let escapeText (text: string) =
        if isNull text then "" else text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")

    /// Wrap content in a CDATA section, splitting any "]]>" so the content cannot close the section early.
    let toCData (content: string) =
        let safe = if isNull content then "" else content.Replace("]]>", "]]]]><![CDATA[>")
        "<![CDATA[" + safe + "]]>"

    let create name =
        Markup.validateName "element" name
        {
            Name = name
            Attributes = List.empty
            Body = None
        }

    let createWithAttribute name attribute =
        Markup.validateName "element" name
        {
            Name = name
            Attributes = List.singleton attribute
            Body = None
        }

    let createWithAttributes name attributes =
        Markup.validateName "element" name
        {
            Name = name
            Attributes = attributes
            Body = None
        }

    let createWithBody name body =
        Markup.validateName "element" name
        {
            Name = name
            Attributes = List.empty
            Body = body
        }

    let withAttribute attribute tag =
        { tag with Attributes = List.singleton attribute }

    let withAttributes attributes tag =
        { tag with Attributes = attributes }

    let withBody body tag =
        { tag with Body = Option.ofObj body }

    let addAttributes attributes tag =
        tag
        |> withAttributes (tag.Attributes @ attributes |> List.distinctBy (fun attribute -> attribute.Name))

    let addAttribute attribute tag =
        tag
        |> addAttributes (List.singleton attribute)

    let insertAttributes attributes tag =
        tag
        |> withAttributes (attributes @ tag.Attributes |> List.distinctBy (fun attribute -> attribute.Name))

    let insertAttribute attribute tag =
        tag
        |> insertAttributes (List.singleton attribute)

    let addBody body tag =
        let safeBody = body |> Option.ofObj |> Option.defaultValue ""
        tag
        |> withBody (
            match tag.Body with
                | Some(b) -> b + safeBody
                | None -> safeBody
        )

    let toString (tag : Tag) =
        tag.ToString()
