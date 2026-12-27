/// Parse an existing SVG icon, then edit its colors to produce a set of themed variants.
module Gallery.Recolor

open SharpVG
open Gallery.Common

/// A hand-drawn hot-air balloon icon, as it might arrive from a designer or an icon set.
let iconSource =
    """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 120">
  <path id="envelope" fill="#e4572e" d="M50 6 C20 6 8 30 14 52 C20 72 40 82 44 92 L56 92 C60 82 80 72 86 52 C92 30 80 6 50 6 Z"/>
  <path id="stripe" fill="#f3a712" d="M50 6 C38 20 36 60 46 92 L54 92 C64 60 62 20 50 6 Z"/>
  <line x1="44" y1="92" x2="42" y2="104" stroke="#555555" stroke-width="1.5"/>
  <line x1="56" y1="92" x2="58" y2="104" stroke="#555555" stroke-width="1.5"/>
  <rect id="basket" x="40" y="104" width="20" height="12" rx="2" fill="#8b5a2b"/>
</svg>"""

type private Theme =
    {
        Name: string
        Envelope: int
        Stripe: int
        Basket: int
    }

let private themes =
    [
        {
            Name = "Original"
            Envelope = 0xe4572e
            Stripe = 0xf3a712
            Basket = 0x8b5a2b
        }
        {
            Name = "Lagoon"
            Envelope = 0x1b998b
            Stripe = 0xc5d86d
            Basket = 0x2e294e
        }
        {
            Name = "Dusk"
            Envelope = 0x5f0f40
            Stripe = 0xfb8b24
            Basket = 0x310e1f
        }
        {
            Name = "Mono"
            Envelope = 0x3d3d3d
            Stripe = 0xbdbdbd
            Basket = 0x1f1f1f
        }
    ]

/// Swap each part's fill by its id, leaving everything else (ropes, geometry) untouched.
let private applyTheme theme (element: Element) =
    let newFill =
        match Element.tryGetName element with
        | Some "envelope" -> Some theme.Envelope
        | Some "stripe" -> Some theme.Stripe
        | Some "basket" -> Some theme.Basket
        | _ -> None
    match newFill, element.Style with
    | Some hex, Some style -> element |> Element.withStyle (style |> Style.withFill (Color.ofHex hex))
    | _ -> element

/// Ids must be unique in a document, so the side-by-side variants drop theirs.
let private withoutId (element: Element) =
    {
        element with Name = None
    }

let private variant (icon: Svg) (index: int) theme =
    let themed = icon |> Svg.mapElements (applyTheme theme >> withoutId)
    let offsetX = Length.ofFloat (24.0 + 120.0 * float index)
    let offsetY = Length.ofFloat 20.0
    let placement = Transform.createTranslate offsetX |> Transform.withY offsetY
    let caption =
        let position = Point.ofFloats (50.0, 140.0)
        let captionColor = Color.ofHex 0x37405c
        let style = Style.createWithFill captionColor
        Text.create position theme.Name
        |> Text.withFont "Helvetica, Arial, sans-serif" 14.0
        |> Text.withAnchor TextAnchor.Middle
        |> Element.createWithStyle style
    let body = Seq.append themed.Body [ GroupElement.Element caption ]
    Group.empty |> Group.withBody body |> Group.withTransform placement

let private icon =
    match SvgParser.ofString iconSource with
    | Ok result -> result.Value
    | Error error -> failwithf "Icon failed to parse: %s" error.Message

/// The parsed icon on its own, with ids intact, for the page's color pickers to edit.
let editable =
    let size = Area.ofInts (300, 360)
    let viewBox = ViewBox.create Point.origin (Area.ofInts (100, 120))
    icon |> Svg.withSize size |> Svg.withViewBox viewBox

/// Theme names and colors as "#rrggbb" strings, for the page's theme buttons.
let themeChoices =
    let hex (value: int) = Color.ofHex value |> Color.toString
    themes |> List.map (fun theme -> theme.Name, hex theme.Envelope, hex theme.Stripe, hex theme.Basket)

let demo =
    let variants = themes |> List.mapi (variant icon) |> List.map GroupElement.Group
    let layout = Group.empty |> Group.withBody variants
    let svg = Svg.ofGroup layout |> canvas 504 180
    {
        Name = "recolor"
        Title = "Recolor an icon"
        Description = "An existing SVG icon is parsed with SvgParser.ofString, then Svg.mapElements swaps each named part's fill to build four themed variants."
        Svg = svg
    }
