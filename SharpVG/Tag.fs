namespace SharpVG

open System.Text

type Tag =
    {
        Name: string;
        Attributes: Attribute list;
        Body: string option;
    }
with
    static member internal AppendTo (sb: StringBuilder) (tag: Tag) =
        sb.Append('<').Append(tag.Name) |> ignore
        for attr in tag.Attributes do
            sb.Append(' ') |> ignore
            Attribute.appendTo sb attr
        match tag.Body with
        | Some body ->
            sb.Append('>').Append(body).Append("</").Append(tag.Name).Append('>') |> ignore
        | None ->
            sb.Append("/>") |> ignore

    override this.ToString() =
        let sb = StringBuilder(64)
        Tag.AppendTo sb this
        sb.ToString()

module Tag =

    /// Escape text for use as XML character data (element body).
    let escapeText (text: string) =
        if isNull text then
            ""
        else
            let mutable firstSpecial = -1
            let mutable i = 0
            while firstSpecial = -1 && i < text.Length do
                match text.[i] with
                | '&' | '<' | '>' -> firstSpecial <- i
                | _ -> i <- i + 1
            if firstSpecial = -1 then
                text
            else
                let sb = StringBuilder(text.Length + 16)
                if firstSpecial > 0 then
                    sb.Append(text, 0, firstSpecial) |> ignore
                for j = firstSpecial to text.Length - 1 do
                    match text.[j] with
                    | '&' -> sb.Append("&amp;") |> ignore
                    | '<' -> sb.Append("&lt;") |> ignore
                    | '>' -> sb.Append("&gt;") |> ignore
                    | c -> sb.Append(c) |> ignore
                sb.ToString()

    let internal appendTo (sb: StringBuilder) (tag: Tag) =
        Tag.AppendTo sb tag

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
