namespace SharpVG

open System.Text

type AttributeType =
    | CSS = 1
    | XML = 2

type Attribute =
    {
        Name: string
        Value: string
        Type: AttributeType
    }
with
    static member internal AppendEscapedValue (sb: StringBuilder) (value: string) =
        if not (isNull value) then
            let mutable last = 0
            for i = 0 to value.Length - 1 do
                let replacement =
                    match value.[i] with
                    | '&' -> "&amp;"
                    | '"' -> "&quot;"
                    | '<' -> "&lt;"
                    | '>' -> "&gt;"
                    | _ -> null
                if not (isNull replacement) then
                    if i > last then
                        sb.Append(value, last, i - last) |> ignore
                    sb.Append(replacement) |> ignore
                    last <- i + 1
            if last = 0 then
                sb.Append(value) |> ignore
            elif last < value.Length then
                sb.Append(value, last, value.Length - last) |> ignore

    static member internal AppendNameValue (sb: StringBuilder) (name: string) (value: string) =
        sb.Append(name).Append("=\"") |> ignore
        Attribute.AppendEscapedValue sb value
        sb.Append('"') |> ignore

    static member internal AppendTo (sb: StringBuilder) (attribute: Attribute) =
        Attribute.AppendNameValue sb attribute.Name attribute.Value

    override this.ToString() =
        let value = if isNull this.Value then "" else this.Value
        let mutable needsEscape = false
        let mutable i = 0
        while not needsEscape && i < value.Length do
            match value.[i] with
            | '&' | '"' | '<' | '>' -> needsEscape <- true
            | _ -> i <- i + 1
        if not needsEscape then
            this.Name + "=\"" + value + "\""
        else
            let sb = StringBuilder(this.Name.Length + value.Length + 16)
            Attribute.AppendTo sb this
            sb.ToString()

module Attribute =

    let create t name value =
        Markup.validateName "attribute" name
        { Name = name; Value = value; Type = t }

    let createXML =
        create AttributeType.XML

    let createCSS =
        create AttributeType.CSS

    let createHref (href: HRef) =
        createXML "href" (HRef.toString href)

    let internal appendTo (sb: StringBuilder) (attribute: Attribute) =
        Attribute.AppendTo sb attribute

    let internal appendNameValue (sb: StringBuilder) (name: string) (value: string) =
        Attribute.AppendNameValue sb name value

    let toString (attribute : Attribute) =
        attribute.ToString()

module AttributeType =
    let toString attributeType =
        match attributeType with
        | AttributeType.CSS -> "CSS"
        | AttributeType.XML -> "XML"
        | _ -> "XML"
