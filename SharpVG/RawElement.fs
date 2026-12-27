namespace SharpVG

open System.Text

type RawElement =
    {
        TagName: string
        Attributes: Attribute list
        Children: RawContent list
    }
and RawContent =
    | RawChild of RawElement
    | RawText of string

module RawElement =
    let create tagName attributes children =
        Markup.validateName "element" tagName
        {
            TagName = tagName
            Attributes = attributes
            Children = children
        }

    let rec internal appendTo (sb: StringBuilder) (rawElement: RawElement) =
        sb.Append('<').Append(rawElement.TagName) |> ignore
        for attr in rawElement.Attributes do
            sb.Append(' ') |> ignore
            Attribute.appendTo sb attr
        match rawElement.Children with
        | [] ->
            sb.Append("/>") |> ignore
        | children ->
            let bodyStart = sb.Length
            sb.Append('>') |> ignore
            let contentStart = sb.Length
            for child in children do
                match child with
                | RawChild el -> appendTo sb el
                | RawText text -> sb.Append(Tag.escapeText text) |> ignore
            if sb.Length = contentStart then
                // All children rendered empty (e.g. empty RawText), emit self-closing tag to match prior behavior
                sb.Length <- bodyStart
                sb.Append("/>") |> ignore
            else
                sb.Append("</").Append(rawElement.TagName).Append('>') |> ignore

    let toString rawElement =
        let sb = StringBuilder(64)
        appendTo sb rawElement
        sb.ToString()
