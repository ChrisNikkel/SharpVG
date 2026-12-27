namespace SharpVG

open System
open System.Globalization
open System.Text

type Length =
    | UserSpace of float
    | Pixels of int
    | Em of float
    | Percent of float
    | Cm of float
    | Mm of float
    | In of float
    | Pt of float
    static member private FormatFloat (n: float) =
#if FABLE_COMPILER
        sprintf "%g" (Math.Round(n, 4))
#else
        Math.Round(n, 4).ToString("g", CultureInfo.InvariantCulture)
#endif
    static member internal AppendTo (sb: StringBuilder) (length: Length) =
        match length with
        | UserSpace u -> sb.Append(Length.FormatFloat u) |> ignore
        | Pixels p -> sb.Append(p).Append("px") |> ignore
        | Em e -> sb.Append(Length.FormatFloat e).Append("em") |> ignore
        | Percent p -> sb.Append(Length.FormatFloat p).Append('%') |> ignore
        | Cm p -> sb.Append(Length.FormatFloat p).Append("cm") |> ignore
        | Mm p -> sb.Append(Length.FormatFloat p).Append("mm") |> ignore
        | In p -> sb.Append(Length.FormatFloat p).Append("in") |> ignore
        | Pt p -> sb.Append(Length.FormatFloat p).Append("pt") |> ignore
    override this.ToString() =
        match this with
        | UserSpace u -> Length.FormatFloat u
        | Pixels p ->
#if FABLE_COMPILER
            sprintf "%dpx" p
#else
            p.ToString(CultureInfo.InvariantCulture) + "px"
#endif
        | Em e -> Length.FormatFloat e + "em"
        | Percent p -> Length.FormatFloat p + "%"
        | Cm p -> Length.FormatFloat p + "cm"
        | Mm p -> Length.FormatFloat p + "mm"
        | In p -> Length.FormatFloat p + "in"
        | Pt p -> Length.FormatFloat p + "pt"

module Length =

    let internal appendTo (sb: StringBuilder) (length: Length) =
        Length.AppendTo sb length

    let empty =
        UserSpace 0.0

    let full =
        Percent 100.0

    let half =
        Percent 50.0

    let one =
        UserSpace 1.0

    let ofUserSpace =
        UserSpace

    let ofPixels =
        Pixels

    let ofFloat =
        ofUserSpace

    let ofInt =
        float >> ofUserSpace

    let ofEm =
        Em

    let ofPercent =
        Percent

    let ofCm =
        Cm
    
    let ofMm =
        Mm

    let ofIn =
        In

    let ofPt =
        Pt

    let toString (length : Length) =
        length.ToString()

    let toFloat length =
        match length with
            | UserSpace u -> u
            | Pixels p -> float p
            | Em e -> e
            | Percent p -> p
            | Cm p -> p
            | Mm p -> p
            | In p -> p
            | Pt p -> p

    let toInt length =
        match length with
            | UserSpace u -> int u
            | Pixels p -> p
            | Em e -> int e
            | Percent p -> int p
            | Cm p -> int p
            | Mm p -> int p
            | In p -> int p
            | Pt p -> int p
