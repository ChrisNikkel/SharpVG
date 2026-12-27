namespace SharpVG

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
    override this.ToString() =
        let value = if isNull this.Value then "" else this.Value
        let escaped = value.Replace("&", "&amp;").Replace("\"", "&quot;").Replace("<", "&lt;").Replace(">", "&gt;")
        this.Name + "=" + "\"" + escaped + "\""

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

    let toString (attribute : Attribute) =
        attribute.ToString()

module AttributeType =
    let toString attributeType =
        match attributeType with
        | AttributeType.CSS -> "CSS"
        | AttributeType.XML -> "XML"
        | _ -> "XML"
