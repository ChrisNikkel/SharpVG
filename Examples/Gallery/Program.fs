module Gallery.Program

open System.IO
open System.Net
open SharpVG
open Helpers.File
open Gallery.Common

/// How a page makes its SVG interactive.
type PageKind =
    /// The demo's F# code runs in the browser (compiled by Fable) and redraws the SVG.
    | LiveFSharp
    /// The SVG is generated ahead of time; a small script edits it in the page.
    | SvgWithScript of script: string

type Page =
    {
        Demo: Demo
        Kind: PageKind
        SourceFile: string
        Controls: string
        Extra: string
    }

let private encode (text: string) = WebUtility.HtmlEncode text

// --- Control markup ---------------------------------------------------------

let range id label (minimum: float) (maximum: float) (step: float) (value: float) unit =
    sprintf """<label class="field"><span class="row"><span>%s</span><output for="%s"></output></span><input type="range" id="%s" min="%g" max="%g" step="%g" value="%g" data-unit="%s"></label>""" label id id minimum maximum step value unit

let colorPicker id label (color: Color) =
    sprintf """<label class="field"><span>%s</span><input type="color" id="%s" value="%s"></label>""" label id (Color.toString color)

let textBox id label (value: string) =
    sprintf """<label class="field"><span>%s</span><input type="text" id="%s" value="%s" maxlength="60"></label>""" label id (encode value)

let checkBox id label isChecked =
    sprintf """<label class="check"><input type="checkbox" id="%s"%s> %s</label>""" id (if isChecked then " checked" else "") label

let choice id label (options: string list) (selected: string) =
    let optionMarkup =
        options
        |> List.map (fun option -> sprintf """<option%s>%s</option>""" (if option = selected then " selected" else "") (encode option))
        |> String.concat ""
    sprintf """<label class="field"><span>%s</span><select id="%s">%s</select></label>""" label id optionMarkup

let heading text hint = sprintf """<h2>%s</h2><p class="hint">%s</p>""" text hint

// --- Pages --------------------------------------------------------------------

let private treePage =
    let settings = FractalTree.defaults
    {
        Demo = FractalTree.demo
        Kind = LiveFSharp
        SourceFile = "FractalTree.fs"
        Controls =
            [
                heading "Grow your own" "Every change re-runs the F# render function in your browser."
                range "depth" "Depth" 3.0 10.0 1.0 (float settings.Depth) ""
                range "spread" "Branch spread" 10.0 100.0 1.0 settings.Spread "°"
                range "lean" "Lean" -20.0 20.0 0.5 settings.Lean "°"
                range "shrink" "Branch length" 0.6 0.82 0.01 settings.Shrink "×"
                range "blossoms" "Blossoms" 0.0 1.0 0.05 settings.Blossoms ""
                range "wind" "Wind" 0.0 6.0 0.25 settings.Wind "°"
                colorPicker "bark" "Bark" settings.Bark
                colorPicker "leaf" "Leaves" settings.Leaf
            ]
            |> String.concat "\n"
        Extra = ""
    }

let private trailPage =
    {
        Demo = TrailMap.demo
        Kind = LiveFSharp
        SourceFile = "TrailMap.fs"
        Controls =
            [
                heading "Plan a route" "Click the map to add waypoints. The trail is a smooth curve through them, redrawn by F# on each click."
                """<div class="buttons"><button id="undo">Undo</button><button id="clear">Clear</button><button id="reset">Reset</button></div>"""
                range "duration" "Walk time" 2.0 15.0 0.5 TrailMap.defaults.Duration " s"
            ]
            |> String.concat "\n"
        Extra = ""
    }

let private badgePage =
    let settings = Badge.defaults
    {
        Demo = Badge.demo
        Kind = LiveFSharp
        SourceFile = "Badge.fs"
        Controls =
            [
                heading "Make a badge" "The pill resizes to fit the text."
                textBox "name" "Name" settings.Name
                textBox "version" "Version" settings.Version
                colorPicker "start" "Gradient start" settings.StartColor
                colorPicker "end" "Gradient end" settings.EndColor
                checkBox "shine" "Light sweep" settings.Shine
            ]
            |> String.concat "\n"
        Extra = ""
    }

let private spinnerPage =
    let settings = Spinner.defaults
    {
        Demo = Spinner.demo
        Kind = LiveFSharp
        SourceFile = "Spinner.fs"
        Controls =
            [
                heading "Tune the spinner" "Download it when you like it. It is a self-contained animated SVG."
                range "arcs" "Arcs" 1.0 5.0 1.0 (float settings.Arcs) ""
                range "thickness" "Thickness" 2.0 20.0 1.0 settings.Thickness ""
                range "speed" "Speed" 0.25 3.0 0.25 settings.Speed "×"
                choice "palette" "Palette" (Spinner.palettes |> List.map fst) "Tropical"
                checkBox "core" "Breathing core" settings.ShowCore
            ]
            |> String.concat "\n"
        Extra = ""
    }

let private ringPage =
    let settings = RingLogo.defaults
    {
        Demo = RingLogo.demo
        Kind = LiveFSharp
        SourceFile = "RingLogo.fs"
        Controls =
            [
                heading "Set the ring" "End the ring text with a separator so it joins up neatly."
                textBox "ringText" "Ring text" settings.RingText
                textBox "monogram" "Center" settings.Monogram
                colorPicker "gem" "Gem" settings.Gem
                colorPicker "accent" "Outer ring" settings.Accent
                range "turn" "Seconds per turn (0 holds still)" 0.0 60.0 1.0 settings.TurnSeconds " s"
            ]
            |> String.concat "\n"
        Extra = ""
    }

/// The orrery is generated once by .NET. The script works on the SVG's classes and data attributes.
let private orreryScript =
    """
const stage = document.getElementById("stage");
const original = stage.innerHTML;
const info = document.getElementById("info");

// Speed rebuilds the SVG with every dur and begin scaled, then restarts it.
function applySpeed(speed) {
  stage.innerHTML = original;
  stage.querySelectorAll("[dur]").forEach((el) => {
    el.setAttribute("dur", parseFloat(el.getAttribute("dur")) / speed + "s");
    const begin = el.getAttribute("begin");
    if (begin) el.setAttribute("begin", parseFloat(begin) / speed + "s");
  });
  applyOrbits();
  bindPlanets();
}

function applyOrbits() {
  const show = document.getElementById("orbits").checked;
  stage.querySelectorAll(".orbit").forEach((el) => el.style.display = show ? "" : "none");
}

function bindPlanets() {
  stage.querySelectorAll(".planet").forEach((planet) => {
    planet.style.cursor = "pointer";
    planet.addEventListener("click", () => {
      stage.querySelectorAll(".planet").forEach((p) => { p.removeAttribute("stroke"); p.removeAttribute("stroke-width"); });
      planet.setAttribute("stroke", "#ffffff");
      planet.setAttribute("stroke-width", "3");
      const d = planet.dataset;
      info.innerHTML = `<strong>${d.name}</strong><br>Orbit radius ${d.orbit}, one year every ${d.period} s`;
    });
  });
}

document.getElementById("speed").addEventListener("input", (e) => applySpeed(parseFloat(e.target.value)));
document.getElementById("orbits").addEventListener("change", applyOrbits);
bindPlanets();
"""

let private orreryPage =
    {
        Demo = Orrery.demo
        Kind = SvgWithScript orreryScript
        SourceFile = "Orrery.fs"
        Controls =
            [
                heading "Explore the system" "This SVG was generated once by .NET. A few lines of JavaScript use the classes and data attributes F# put on it."
                range "speed" "Speed" 0.25 4.0 0.25 1.0 "×"
                checkBox "orbits" "Show orbits" true
                """<div class="info" id="info">Click a planet.</div>"""
            ]
            |> String.concat "\n"
        Extra = ""
    }

let private recolorScript =
    let themeButtons =
        Recolor.themeChoices
        |> List.map (fun (name, envelope, stripe, basket) -> sprintf "%s: [\"%s\", \"%s\", \"%s\"]" (System.Text.Json.JsonSerializer.Serialize name) envelope stripe basket)
        |> String.concat ", "
    """
const themes = { """ + themeButtons + """ };
const parts = ["envelope", "stripe", "basket"];
function paint(part, color) {
  const el = document.querySelector(`#stage #${part}`);
  if (el) el.setAttribute("fill", color);
  document.getElementById(part + "Color").value = color;
}
parts.forEach((part) => document.getElementById(part + "Color").addEventListener("input", (e) => paint(part, e.target.value)));
document.querySelectorAll("[data-theme-name]").forEach((button) =>
  button.addEventListener("click", () => themes[button.dataset.themeName].forEach((color, i) => paint(parts[i], color))));
"""

let private recolorPage =
    let original = Recolor.themeChoices |> List.head
    let (_, envelope, stripe, basket) = original
    let themeButtons =
        Recolor.themeChoices
        |> List.map (fun (name, _, _, _) -> sprintf """<button data-theme-name="%s">%s</button>""" (encode name) (encode name))
        |> String.concat ""
    {
        Demo = { Recolor.demo with Svg = Recolor.editable }
        Kind = SvgWithScript recolorScript
        SourceFile = "Recolor.fs"
        Controls =
            [
                heading "Recolor it" "The balloon was parsed from SVG text by SvgParser in .NET. Its parts keep their ids, so the page can repaint them."
                sprintf """<div class="buttons">%s</div>""" themeButtons
                sprintf """<label class="field"><span>Envelope</span><input type="color" id="envelopeColor" value="%s"></label>""" envelope
                sprintf """<label class="field"><span>Stripe</span><input type="color" id="stripeColor" value="%s"></label>""" stripe
                sprintf """<label class="field"><span>Basket</span><input type="color" id="basketColor" value="%s"></label>""" basket
            ]
            |> String.concat "\n"
        Extra = """<h2 style="margin:24px 0 8px;font-size:16px">The same edit done in F#</h2><p style="margin:0 0 12px;color:var(--muted);font-size:14px">Svg.mapElements produced these four themed copies ahead of time.</p><img class="strip" src="recolor.svg" alt="Four themed balloons">"""
    }

let pages = [ treePage; trailPage; badgePage; spinnerPage; ringPage; orreryPage; recolorPage ]

// --- HTML ------------------------------------------------------------------------

let private kindLabel kind =
    match kind with
    | LiveFSharp -> """<span class="kind live">Live F# in the browser</span>"""
    | SvgWithScript _ -> """<span class="kind script">Generated SVG + JavaScript</span>"""

let private head title =
    sprintf """<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>%s</title>
<link rel="icon" href="data:image/svg+xml,%%3Csvg xmlns=%%27http://www.w3.org/2000/svg%%27 viewBox=%%270 0 16 16%%27%%3E%%3Ccircle cx=%%278%%27 cy=%%278%%27 r=%%277%%27 fill=%%27%%232f80ed%%27/%%3E%%3C/svg%%3E">
<link rel="stylesheet" href="gallery.css">
</head>""" (encode title)

let private sourceDirectory = __SOURCE_DIRECTORY__

let private demoTemplate = """
<body data-demo="{{NAME}}">
<div class="wrap">
<header>
<a class="back" href="index.html">← SharpVG Gallery</a>
<h1>{{TITLE}} {{KIND}}</h1>
<p>{{DESCRIPTION}}</p>
</header>
<div class="demo">
<div class="stage-card">
<div id="stage"{{CLICKABLE}}>{{SVG}}</div>
<div class="toolbar"><button id="pause">Pause</button><button id="restart">Restart</button><button id="download" class="primary">Download SVG</button></div>
</div>
<aside class="controls" id="controls">
{{CONTROLS}}
</aside>
</div>
{{EXTRA}}
<details class="source" open>
<summary>F# source: {{SOURCEFILE}}</summary>
<p>{{SOURCENOTE}}</p>
<pre><code>{{SOURCE}}</code></pre>
</details>
</div>
<script src="gallery.js"></script>
{{SCRIPT}}
</body>
</html>
"""

let private demoPage page =
    let demo = page.Demo
    let source = File.ReadAllText (Path.Combine (sourceDirectory, page.SourceFile))
    let sourceNote =
        match page.Kind with
        | LiveFSharp -> "Your browser is running this file. Fable compiled it, and SharpVG, to JavaScript; the controls call its render function with new settings."
        | SvgWithScript _ -> "This file ran in .NET to produce the SVG on this page. The page script only edits the finished SVG."
    let script =
        match page.Kind with
        | LiveFSharp -> """<script type="module" src="web/app/Main.js"></script>"""
        | SvgWithScript code -> "<script>" + code + "</script>"
    let clickable = if demo.Name = "trail-map" then " class=\"clickable\"" else ""
    let body =
        demoTemplate
            .Replace("{{NAME}}", demo.Name)
            .Replace("{{TITLE}}", encode demo.Title)
            .Replace("{{KIND}}", kindLabel page.Kind)
            .Replace("{{DESCRIPTION}}", encode demo.Description)
            .Replace("{{CLICKABLE}}", clickable)
            .Replace("{{SVG}}", Svg.toString demo.Svg)
            .Replace("{{CONTROLS}}", page.Controls)
            .Replace("{{EXTRA}}", page.Extra)
            .Replace("{{SOURCEFILE}}", page.SourceFile)
            .Replace("{{SOURCENOTE}}", sourceNote)
            .Replace("{{SOURCE}}", encode source)
            .Replace("{{SCRIPT}}", script)
    head (demo.Title + " | SharpVG Gallery") + body

let private indexTemplate = """
<body>
<div class="wrap">
<header>
<h1>SharpVG Gallery</h1>
<p>Every picture here is an SVG built by F# code in Examples/Gallery. Some pages run that F# live in your browser; others generate the SVG in .NET and add a little JavaScript. Open one to play with it.</p>
</header>
<main class="grid">
{{CARDS}}
</main>
</div>
</body>
</html>
"""

let private indexPage =
    let cards =
        pages
        |> List.map (fun page ->
            let demo = page.Demo
            sprintf """<a class="card" href="%s.html"><img src="%s.svg" alt="%s"><span class="meta"><strong>%s</strong>%s<span class="desc">%s</span></span></a>""" demo.Name demo.Name (encode demo.Title) (encode demo.Title) (kindLabel page.Kind) (encode demo.Description))
        |> String.concat "\n"
    let body = indexTemplate.Replace("{{CARDS}}", cards)
    head "SharpVG Gallery" + body

[<EntryPoint>]
let main _ =
    let outputDirectory = Path.Combine (getProgramPath, "output")
    Directory.CreateDirectory outputDirectory |> ignore
    let write name content = saveToFile (Path.Combine (outputDirectory, name)) content
    // Thumbnails use each demo's default render; the recolor card shows the four themed copies.
    for page in pages do
        let thumbnail = if page.Demo.Name = "recolor" then Recolor.demo.Svg else page.Demo.Svg
        write (page.Demo.Name + ".svg") (Svg.toString thumbnail)
        write (page.Demo.Name + ".html") (demoPage page)
    write "index.html" indexPage
    for asset in [ "gallery.css"; "gallery.js" ] do
        File.Copy (Path.Combine (sourceDirectory, "site", asset), Path.Combine (outputDirectory, asset), true)
    printfn "Created %s" (Path.Combine (outputDirectory, "index.html"))
    0
