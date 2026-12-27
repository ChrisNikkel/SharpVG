/// A release badge: gradient pill, drop shadow and a light sweep clipped to its shape.
module Gallery.Badge

open SharpVG
open Gallery.Common

type Settings =
    {
        Name: string
        Version: string
        StartColor: Color
        EndColor: Color
        Shine: bool
    }

let defaults =
    {
        Name = "SharpVG"
        Version = "1.1"
        StartColor = Color.ofHex 0x6a3de8
        EndColor = Color.ofHex 0x1f8ef1
        Shine = true
    }

let private pillX, pillY = 30.0, 40.0
let private pillHeight = 64.0
let private nameSize, versionSize = 26.0, 24.0

/// Rough text width for a bold sans-serif face, enough to size the pill around the label.
let private textWidth (text: string) (fontSize: float) = float text.Length * fontSize * 0.62

let private label (x: float) (body: string) (size: float) =
    let position = Point.ofFloats (x, pillY + 41.0)
    let textColor = Color.ofName Colors.White
    let style = Style.createWithFill textColor
    Text.create position body
    |> Text.withFont "Helvetica, Arial, sans-serif" size
    |> Text.withFontWeight BoldWeight
    |> Text.withAnchor TextAnchor.Middle
    |> Element.createWithStyle style

let render settings =
    let nameWidth = max 80.0 (textWidth settings.Name nameSize)
    let versionWidth = max 56.0 (textWidth settings.Version versionSize + 36.0)
    let pillWidth = 48.0 + nameWidth + 16.0 + versionWidth + 8.0
    let canvasWidth = int (pillWidth + pillX * 2.0)
    let cornerRadius = Point.ofFloats (pillHeight / 2.0, pillHeight / 2.0)
    let pillShape =
        let position = Point.ofFloats (pillX, pillY)
        let area = Area.ofFloats (pillWidth, pillHeight)
        Rect.create position area |> Rect.withCornerRadius cornerRadius
    let pillGradient =
        let stops = [ GradientStop.create 0.0 settings.StartColor; GradientStop.create 1.0 settings.EndColor ]
        let startPoint = Point.ofFloats (0.0, 0.0)
        let endPoint = Point.ofFloats (1.0, 1.0)
        LinearGradient.create "pillFill" startPoint endPoint stops |> Gradient.ofLinear
    let shadow =
        let shadowColor = Color.ofHex 0x1b1446
        FilterEffect.createDropShadowFull 0.0 6.0 6.0 shadowColor 0.35 |> Filter.create |> Filter.withId "pillShadow"
    let pill =
        let fill = Color.ofUrl "pillFill"
        let style = Style.createWithFill fill |> Style.withFilter "pillShadow"
        pillShape |> Element.createWithStyle style
    // The version half of the badge is a darker pill laid over the right end.
    let versionTab =
        let position = Point.ofFloats (pillX + pillWidth - versionWidth - 8.0, pillY + 8.0)
        let area = Area.ofFloats (versionWidth, pillHeight - 16.0)
        let radius = Point.ofFloats (24.0, 24.0)
        let tabColor = Color.ofHex 0x14123a
        let style = Style.createWithFill tabColor |> Style.withOpacity 0.35
        Rect.create position area |> Rect.withCornerRadius radius |> Element.createWithStyle style
    let nameLabel = label (pillX + 24.0 + nameWidth / 2.0 + 8.0) settings.Name nameSize
    let versionLabel = label (pillX + pillWidth - versionWidth / 2.0 - 8.0) settings.Version versionSize
    // A soft band of light whose x slides across the badge. The clip path stays fixed because
    // only x is animated, not a transform.
    let shineGradient =
        let white = Color.ofName Colors.White
        let stops =
            [
                GradientStop.createWithOpacity 0.0 white 0.0
                GradientStop.createWithOpacity 0.5 white 0.45
                GradientStop.createWithOpacity 1.0 white 0.0
            ]
        let startPoint = Point.ofFloats (0.0, 0.0)
        let endPoint = Point.ofFloats (1.0, 0.0)
        LinearGradient.create "shineFill" startPoint endPoint stops |> Gradient.ofLinear
    let shine =
        let position = Point.ofFloats (-80.0, pillY)
        let area = Area.ofFloats (80.0, pillHeight)
        let fill = Color.ofUrl "shineFill"
        let style = Style.createWithFill fill |> Style.withClipPath "pillClip"
        let endX = string (canvasWidth + 10)
        let slide =
            Animation.createAnimationWithValues (loop 3.5) AttributeType.XML "x" [ "-80"; "-80"; endX ]
            |> Animation.withKeyTimes [ 0.0; 0.5; 1.0 ]
            |> Animation.withKeySplines [ easeInOut; easeInOut ]
        Rect.create position area |> Element.createWithStyle style |> Element.withAnimation slide
    let pillClip = pillShape |> Element.create |> ClipPath.ofElement "pillClip"
    let definitions =
        SvgDefinitions.empty
        |> SvgDefinitions.addGradient pillGradient
        |> SvgDefinitions.addGradient shineGradient
        |> SvgDefinitions.addFilter shadow
        |> SvgDefinitions.addClipPath pillClip
    let shineLayer = if settings.Shine then [ shine ] else []
    let elements = [ pill; versionTab; nameLabel; versionLabel ] @ shineLayer
    Svg.ofElementsWithDefinitions definitions elements |> canvas canvasWidth 150

let demo =
    {
        Name = "badge"
        Title = "Release badge"
        Description = "A gradient pill with a drop-shadow filter and bold text, sized to fit its label. A soft band of light sweeps across on a loop, clipped to the badge with a clipPath."
        Svg = render defaults
    }
