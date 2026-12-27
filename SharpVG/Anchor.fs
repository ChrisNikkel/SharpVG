namespace SharpVG

type Anchor =
    {
        Url: string
        Elements: seq<Element>
    }
with
    static member ToTag anchor =
        Tag.create "a"
        |> Tag.withAttributes [ Attribute.createXML "href" anchor.Url ]
        |> Tag.withBody (anchor.Elements |> Seq.map Element.toString |> String.concat "")

    override this.ToString() =
        this |> Anchor.ToTag |> Tag.toString

module Anchor =
    let create url =
        { Url = url; Elements = AppendSeq.empty }

    let withBody elements (anchor : Anchor) =
        { anchor with Elements = elements }

    let addElements elements anchor =
        anchor |> withBody (AppendSeq.appendMany elements anchor.Elements)

    let addElement element anchor =
        anchor |> withBody (AppendSeq.appendOne element anchor.Elements)
    let toTag =
        Anchor.ToTag

    let toString (anchor : Anchor) =
        anchor.ToString()