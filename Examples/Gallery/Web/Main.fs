/// Browser entry point. Each demo page reads its controls, calls the demo's render
/// function (the same F# that runs in .NET) and puts the resulting SVG in #stage.
module Gallery.Web.Main

open Browser.Dom
open Browser.Types
open Fable.Core.JsInterop
open SharpVG
open Gallery

let private stage = document.getElementById "stage"

let private inputValue id = (document.getElementById id :?> HTMLInputElement).value
let private number id = float (inputValue id)
let private color id = Common.colorOfHexString (inputValue id)
let private isChecked id = (document.getElementById id :?> HTMLInputElement).``checked``

let private show (svg: Svg) = stage.innerHTML <- Svg.toString svg

/// Re-render whenever any control in the panel changes.
let private onAnyControl (render: unit -> unit) =
    let controls = document.querySelectorAll "#controls input, #controls select"
    for index in 0 .. controls.length - 1 do
        controls.[index].addEventListener ("input", fun _ -> render ())
        controls.[index].addEventListener ("change", fun _ -> render ())

let private fractalTree () =
    let render () =
        {
            FractalTree.defaults with
                Depth = int (number "depth")
                Spread = number "spread"
                Lean = number "lean"
                Shrink = number "shrink"
                Blossoms = number "blossoms"
                Wind = number "wind"
                Bark = color "bark"
                Leaf = color "leaf"
        }
        |> FractalTree.render
        |> show
    onAnyControl render

let private spinner () =
    let render () =
        {
            Spinner.defaults with
                Arcs = int (number "arcs")
                Thickness = number "thickness"
                Speed = number "speed"
                Colors = Spinner.paletteColors (inputValue "palette")
                ShowCore = isChecked "core"
        }
        |> Spinner.render
        |> show
    onAnyControl render

let private badge () =
    let render () =
        {
            Badge.defaults with
                Name = inputValue "name"
                Version = inputValue "version"
                StartColor = color "start"
                EndColor = color "end"
                Shine = isChecked "shine"
        }
        |> Badge.render
        |> show
    onAnyControl render

let private ringLogo () =
    let render () =
        {
            RingLogo.defaults with
                RingText = inputValue "ringText"
                Monogram = inputValue "monogram"
                Gem = color "gem"
                Accent = color "accent"
                TurnSeconds = number "turn"
        }
        |> RingLogo.render
        |> show
    onAnyControl render

/// Convert a click on the stage into map coordinates using the SVG's screen transform.
let private toMapPoint (event: MouseEvent) =
    let svg = stage.querySelector "svg"
    let point = svg?createSVGPoint ()
    point?x <- event.clientX
    point?y <- event.clientY
    let mapped = point?matrixTransform (svg?getScreenCTM()?inverse ())
    (mapped?x : float), (mapped?y : float)

let private trailMap () =
    let mutable waypoints = TrailMap.defaults.Waypoints
    let render () =
        {
            TrailMap.defaults with
                Waypoints = waypoints
                Duration = number "duration"
        }
        |> TrailMap.render
        |> show
    stage.addEventListener ("click", fun event ->
        let x, y = toMapPoint (event :?> MouseEvent)
        let inside = x >= 0.0 && y >= 0.0 && x <= float TrailMap.width && y <= float TrailMap.height
        if inside then
            waypoints <- waypoints @ [ System.Math.Round (x, 1), System.Math.Round (y, 1) ]
            render ())
    let onClick id action = (document.getElementById id).addEventListener ("click", fun _ -> action (); render ())
    onClick "undo" (fun () -> waypoints <- (if waypoints.IsEmpty then [] else List.take (waypoints.Length - 1) waypoints))
    onClick "clear" (fun () -> waypoints <- [])
    onClick "reset" (fun () -> waypoints <- TrailMap.defaults.Waypoints)
    onAnyControl render

match document.body.getAttribute "data-demo" with
| "fractal-tree" -> fractalTree ()
| "spinner" -> spinner ()
| "badge" -> badge ()
| "ring-logo" -> ringLogo ()
| "trail-map" -> trailMap ()
| _ -> ()
