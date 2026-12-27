namespace SharpVG

open System.Text

type Transform =
    | Matrix of A: Length * B: Length * C: Length * D: Length * E: Length * F: Length
    | Translate of X: Length * Y: Length option
    | Scale of X: Length * Y: Length option
    | Rotate of Angle: float * Point: ((Length * Length) option)
    | SkewX of Angle: float
    | SkewY of Angle: float

module Transform =

    let createMatrix matrix =
        Matrix matrix

    let createTranslate x =
        Translate (x, None)

    let createScale x =
        Scale (x, None)

    let createRotate angle xLength yLength =
        Rotate (angle, Some (xLength, yLength))

    let createSkewX angle =
        SkewX angle

    let createSkewY angle =
        SkewY angle

    let getTypeName transform =
        match transform with
            | Matrix _ -> "matrix"
            | Translate _ -> "translate"
            | Scale _ -> "scale"
            | Rotate _ -> "rotate"
            | SkewX _ -> "skewX"
            | SkewY _ -> "skewY"

    /// <summary>Sets the x component for transforms that support it (Rotate). Throws for other transform types (Translate, Scale, Matrix, SkewX, SkewY).</summary>
    let withX x transform =
        match transform with
            | Rotate (a, None) -> Rotate (a, Some (x, Length.empty))
            | Rotate (a, Some (_, y)) -> Rotate (a, Some (x, y))
            | _ -> failwith ("Not able to set x with transform of type: " + getTypeName transform)

    /// <summary>Sets the y component for transforms that support it (Translate, Scale, Rotate). Throws for other transform types (Matrix, SkewX, SkewY).</summary>
    let withY y transform =
        match transform with
            | Translate (x, _) -> Translate (x, Some y)
            | Scale (x, _) -> Scale (x, Some y)
            | Rotate (a, None) -> Rotate (a, Some (Length.empty, y))
            | Rotate (a, Some (x, _)) -> Rotate (a, Some (x, y))
            | _ -> failwith ("Not able to set y with transform of type: " + getTypeName transform)

    let private parametersToStringWithSeparator separator transform =
        let s = separator
        match transform with
            | Matrix (a, b, c, d, e, f) ->  Length.toString a + s + Length.toString b + s + Length.toString c + s + Length.toString d + s + Length.toString e + s + Length.toString f
            | Translate (x, None) | Scale (x, None) -> Length.toString x
            | Translate (x, Some y) | Scale (x, Some y) -> Length.toString x + s + Length.toString y
            | Rotate (a, None) | SkewX a | SkewY a -> string a
            | Rotate (a, Some (x, y)) -> string a + s + Length.toString x + s + Length.toString y

    let parametersToString =
        parametersToStringWithSeparator " "

    let toString transform =
        getTypeName transform + "(" + parametersToStringWithSeparator "," transform + ")"

    let toAttribute transform =
        Attribute.createXML "transform" (toString transform)

module Transforms =
    let toAttribute transforms =
        Attribute.createXML "transform" (transforms |> Seq.map Transform.toString |> String.concat " ")

    let internal appendAttributeTo (sb: StringBuilder) (transforms: seq<Transform>) =
        let mutable started = false
        for t in transforms do
            if not started then
                sb.Append(" transform=\"") |> ignore
                started <- true
            else
                sb.Append(' ') |> ignore
            sb.Append(Transform.toString t) |> ignore
        if started then
            sb.Append('"') |> ignore
        started
