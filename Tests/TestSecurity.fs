namespace SharpVG.Tests

open SharpVG
open Xunit

module TestSecurity =

    let private injection = "</text><script>alert(1)</script>"

    // --- Output escaping ---

    [<Fact>]
    let ``Tag.escapeText escapes markup characters`` () =
        Assert.Equal("a &lt; b &amp;&amp; c &gt; d", Tag.escapeText "a < b && c > d")

    [<Fact>]
    let ``Tag.escapeText handles null`` () =
        Assert.Equal("", Tag.escapeText null)

    [<Fact>]
    let ``Tag.toCData splits closing sequence`` () =
        Assert.Equal("<![CDATA[a]]]]><![CDATA[>b]]>", Tag.toCData "a]]>b")

    [<Fact>]
    let ``Text body is escaped`` () =
        let position = Point.ofInts (10, 20)
        let result = Text.create position injection |> Text.toString
        Assert.DoesNotContain("<script>", result)
        Assert.Contains("&lt;/text&gt;&lt;script&gt;", result)

    [<Fact>]
    let ``TSpan body is escaped`` () =
        let position = Point.ofInts (10, 20)
        let span = TSpan.create injection
        let result = Text.create position "" |> Text.addSpan span |> Text.toString
        Assert.DoesNotContain("<script>", result)

    [<Fact>]
    let ``TextPath body is escaped`` () =
        let href = HRef.ofUrl "#curve"
        let textPath = TextPath.create href injection
        let result = textPath.ToString()
        Assert.DoesNotContain("<script>", result)

    [<Fact>]
    let ``Svg title and description are escaped`` () =
        let center = Point.ofInts (50, 50)
        let radius = Length.ofInt 30
        let result =
            Circle.create center radius
            |> Element.create
            |> Svg.ofElement
            |> Svg.withTitle "</title><script>alert(1)</script>"
            |> Svg.withDescription "a & b"
            |> Svg.toString
        Assert.DoesNotContain("<script>", result)
        Assert.Contains("<desc>a &amp; b</desc>", result)

    [<Fact>]
    let ``Style CDATA cannot be closed early`` () =
        let style = Style.empty |> Style.withName "a[b]]>c"
        let result = style |> Style.toTag |> Tag.toString
        Assert.Contains("a[b]]]]><![CDATA[>c", result)

    [<Fact>]
    let ``Script CDATA cannot be closed early`` () =
        let result = Script.toString "var s = ']]>';"
        Assert.Equal("<script type=\"application/ecmascript\"><![CDATA[var s = ']]]]><![CDATA[>';]]></script>", result)

    [<Fact>]
    let ``Text with special characters round-trips through parser`` () =
        let position = Point.ofInts (10, 20)
        let body = "a < b & c"
        let original = Text.create position body |> Element.create |> Svg.ofElement
        match SvgParser.ofString (Svg.toString original) with
        | Error e -> failwithf "parse failed: %s" e.Message
        | Ok result -> Assert.Contains("a &lt; b &amp; c", Svg.toString result.Value)

    // --- Parser hardening ---

    [<Fact>]
    let ``Parser does not expand internal DTD entities`` () =
        let svg =
            "<?xml version=\"1.0\"?>"
            + "<!DOCTYPE svg [<!ENTITY a \"aaaaaaaaaa\"><!ENTITY b \"&a;&a;&a;&a;&a;&a;&a;&a;&a;&a;\">]>"
            + "<svg xmlns=\"http://www.w3.org/2000/svg\"><text x=\"0\" y=\"0\">&b;</text></svg>"
        match SvgParser.ofString svg with
        | Ok result -> Assert.DoesNotContain("aaaaaaaaaa", Svg.toString result.Value)
        | Error _ -> ()

    [<Fact>]
    let ``Parser does not resolve external entities`` () =
        let secretPath = System.IO.Path.GetTempFileName()
        System.IO.File.WriteAllText(secretPath, "TOP-SECRET")
        try
            let uri = System.Uri(secretPath).AbsoluteUri
            let svg =
                "<?xml version=\"1.0\"?>"
                + "<!DOCTYPE svg [<!ENTITY xxe SYSTEM \"" + uri + "\">]>"
                + "<svg xmlns=\"http://www.w3.org/2000/svg\"><text x=\"0\" y=\"0\">&xxe;</text></svg>"
            match SvgParser.ofString svg with
            | Ok result -> Assert.DoesNotContain("TOP-SECRET", Svg.toString result.Value)
            | Error _ -> ()
        finally
            System.IO.File.Delete(secretPath)

    [<Fact>]
    let ``Parser accepts standard SVG 1.1 DOCTYPE`` () =
        let svg =
            "<?xml version=\"1.0\"?>"
            + "<!DOCTYPE svg PUBLIC \"-//W3C//DTD SVG 1.1//EN\" \"http://www.w3.org/Graphics/SVG/1.1/DTD/svg11.dtd\">"
            + "<svg xmlns=\"http://www.w3.org/2000/svg\"><circle cx=\"5\" cy=\"5\" r=\"2\"/></svg>"
        match SvgParser.ofString svg with
        | Error e -> failwithf "parse failed: %s" e.Message
        | Ok result -> Assert.Contains("<circle", Svg.toString result.Value)

    let private gzip (bytes: byte[]) =
        use ms = new System.IO.MemoryStream()
        do
            use gz = new System.IO.Compression.GZipStream(ms, System.IO.Compression.CompressionMode.Compress, leaveOpen = true)
            gz.Write(bytes, 0, bytes.Length)
        ms.ToArray()

    [<Fact>]
    let ``ofGzipStreamWithLimit rejects content over the limit`` () =
        let padding = String.replicate 10000 " "
        let svgBytes = "<svg xmlns=\"http://www.w3.org/2000/svg\">" + padding + "</svg>" |> System.Text.Encoding.UTF8.GetBytes
        use stream = new System.IO.MemoryStream(gzip svgBytes)
        match SvgParser.ofGzipStreamWithLimit Lenient 1000L stream with
        | Ok _ -> failwith "expected size limit error"
        | Error e -> Assert.Contains("limit", e.Message)

    [<Fact>]
    let ``ofGzipStreamWithLimit accepts content under the limit`` () =
        let svgBytes = "<svg xmlns=\"http://www.w3.org/2000/svg\"><rect x=\"0\" y=\"0\" width=\"1\" height=\"1\"/></svg>" |> System.Text.Encoding.UTF8.GetBytes
        use stream = new System.IO.MemoryStream(gzip svgBytes)
        match SvgParser.ofGzipStreamWithLimit Lenient 1000L stream with
        | Error e -> failwithf "parse failed: %s" e.Message
        | Ok result -> Assert.Contains("<rect", Svg.toString result.Value)

    // --- Nesting depth ---

    let private nested depth =
        "<svg xmlns=\"http://www.w3.org/2000/svg\">" + String.replicate depth "<g>" + String.replicate depth "</g>" + "</svg>"

    [<Fact>]
    let ``Parser rejects nesting deeper than maxDepth without crashing`` () =
        match SvgParser.ofString (nested 50000) with
        | Ok _ -> failwith "expected depth error"
        | Error e -> Assert.Contains("depth", e.Message)

    [<Fact>]
    let ``Parser accepts nesting at maxDepth`` () =
        match SvgParser.ofString (nested (SvgParser.maxDepth - 1)) with
        | Error e -> failwithf "parse failed: %s" e.Message
        | Ok result -> Assert.Contains("<g>", Svg.toString result.Value)

    [<Fact>]
    let ``ofHtmlString rejects deeply nested SVG`` () =
        let html = "<html><body>" + nested 50000 + "</body></html>"
        let results = SvgParser.ofHtmlString html
        Assert.All(results, fun r -> Assert.True(Result.isError r))

    // --- Element and attribute names ---

    [<Fact>]
    let ``Element.withAttribute rejects names that break out of the tag`` () =
        let center = Point.ofInts (1, 1)
        let radius = Length.ofInt 1
        let element = Circle.create center radius |> Element.create
        Assert.Throws<System.ArgumentException>(fun () ->
            element |> Element.withAttribute "x=\"\" onmouseover=\"alert(1)" "y" |> ignore) |> ignore

    [<Fact>]
    let ``Attribute.create accepts namespaced names`` () =
        let attribute = Attribute.createXML "xlink:href" "#a"
        Assert.Equal("xlink:href=\"#a\"", Attribute.toString attribute)

    [<Fact>]
    let ``RawElement.create rejects invalid tag names`` () =
        Assert.Throws<System.ArgumentException>(fun () ->
            RawElement.create "foo><script" [] [] |> ignore) |> ignore

    [<Fact>]
    let ``Raw text from parsed unknown elements stays escaped`` () =
        let svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><foo>&lt;script&gt;alert(1)&lt;/script&gt;</foo></svg>"
        match SvgParser.ofString svg with
        | Error e -> failwithf "parse failed: %s" e.Message
        | Ok result ->
            let output = Svg.toString result.Value
            Assert.DoesNotContain("<script>", output)
            Assert.Contains("&lt;script&gt;", output)

    // --- CSS ---

    [<Fact>]
    let ``Style.withName rejects selectors that open new rules`` () =
        Assert.Throws<System.ArgumentException>(fun () ->
            Style.empty |> Style.withName "a{}*{background:url(https://evil.example/)}.b" |> ignore) |> ignore

    [<Fact>]
    let ``Style.withName accepts ordinary class and compound selectors`` () =
        let style = Style.empty |> Style.withName "circle.highlight"
        Assert.Contains("circle.highlight{", style |> Style.toCssString)

    [<Fact>]
    let ``Style url ids are CSS-escaped`` () =
        let style = { Style.empty with ClipPath = Some "a)}*{fill:red" } |> Style.withName "x"
        let css = style |> Style.toCssString
        Assert.DoesNotContain("}*{", css)

    [<Fact>]
    let ``Color.Url id is CSS-escaped`` () =
        let color = Color.ofUrl "g);x:y"
        Assert.Equal("url(#g\\29 \\3b x\\3a y)", Color.toString color)

    [<Fact>]
    let ``Ordinary url ids are unchanged`` () =
        let color = Color.ofUrl "gradient-1_a"
        Assert.Equal("url(#gradient-1_a)", Color.toString color)

    [<Fact>]
    let ``toHtmlWithCss cannot close the style block`` () =
        let center = Point.ofInts (1, 1)
        let radius = Length.ofInt 1
        let svg = Circle.create center radius |> Element.create |> Svg.ofElement
        let html = svg |> Svg.toHtmlWithCss "t" "a{}</style><script>alert(1)</script>"
        Assert.DoesNotContain("</style><script>", html)

    // --- Sanitizer ---

    let private sanitized (svg: string) =
        match SvgParser.sanitizeString svg with
        | Ok output -> output
        | Error e -> failwithf "sanitize failed: %s" e.Message

    let private wrap body = "<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xlink=\"http://www.w3.org/1999/xlink\">" + body + "</svg>"

    [<Fact>]
    let ``sanitizeString removes script and foreignObject`` () =
        let output = sanitized (wrap "<script>alert(1)</script><foreignObject><div xmlns=\"http://www.w3.org/1999/xhtml\">x</div></foreignObject><circle r=\"1\"/>")
        Assert.DoesNotContain("script", output)
        Assert.DoesNotContain("foreignObject", output)
        Assert.Contains("<circle", output)

    [<Fact>]
    let ``sanitizeString removes script nested inside anchors and defs`` () =
        let output = sanitized (wrap "<a href=\"#x\"><script>alert(1)</script></a><defs><g><script>alert(2)</script></g></defs>")
        Assert.DoesNotContain("script", output)

    [<Fact>]
    let ``sanitizeString removes event handler attributes`` () =
        let output = sanitized ("<svg xmlns=\"http://www.w3.org/2000/svg\" onload=\"alert(1)\"><rect ONCLICK=\"alert(2)\" width=\"1\" height=\"1\"/></svg>")
        Assert.DoesNotContain("alert", output)
        Assert.Contains("<rect", output)

    [<Theory>]
    [<InlineData("javascript:alert(1)")>]
    [<InlineData(" JavaScript:alert(1)")>]
    [<InlineData("java&#9;script:alert(1)")>]
    [<InlineData("vbscript:msgbox(1)")>]
    [<InlineData("data:text/html,&lt;script&gt;alert(1)&lt;/script&gt;")>]
    let ``sanitizeString removes dangerous anchor links`` (url: string) =
        let output = sanitized (wrap ("<a href=\"" + url + "\"><rect width=\"1\" height=\"1\"/></a><a xlink:href=\"" + url + "\"><rect width=\"1\" height=\"1\"/></a>"))
        Assert.DoesNotContain("href", output)
        Assert.Contains("<rect", output)

    [<Fact>]
    let ``sanitizeString keeps safe links and fragment references`` () =
        let output = sanitized (wrap "<a href=\"https://example.com/page\"><rect width=\"1\" height=\"1\"/></a><use href=\"#shape\"/>")
        Assert.Contains("href=\"https://example.com/page\"", output)
        Assert.Contains("href=\"#shape\"", output)

    [<Fact>]
    let ``sanitizeString removes external use references`` () =
        let output = sanitized (wrap "<use href=\"https://evil.example/sprite.svg#x\"/>")
        Assert.DoesNotContain("evil.example", output)

    [<Fact>]
    let ``sanitizeString keeps raster data images and drops svg data images`` () =
        let output = sanitized (wrap "<image href=\"data:image/png;base64,AAAA\" width=\"1\" height=\"1\"/><image href=\"data:image/svg+xml;base64,AAAA\" width=\"1\" height=\"1\"/>")
        Assert.Contains("data:image/png", output)
        Assert.DoesNotContain("svg+xml", output)

    [<Fact>]
    let ``sanitizeString removes animations that target href or handlers`` () =
        let body =
            "<a href=\"#x\"><set attributeName=\"href\" to=\"javascript:alert(1)\"/>"
            + "<animate attributeName=\"xlink:href\" values=\"#a;#b\"/>"
            + "<animate attributeName=\"onclick\" to=\"alert(1)\"/>"
            + "<animate attributeName=\"opacity\" from=\"0\" to=\"1\" dur=\"1s\"/>"
            + "<rect width=\"1\" height=\"1\"/></a>"
        let output = sanitized (wrap body)
        Assert.DoesNotContain("<set", output)
        Assert.DoesNotContain("onclick", output)
        Assert.DoesNotContain("xlink:href", output)
        Assert.Contains("attributeName=\"opacity\"", output)

    [<Fact>]
    let ``sanitizeString removes unsafe CSS`` () =
        let output = sanitized (wrap "<style>@import url(https://evil.example/x.css);</style><rect style=\"fill:url(javascript:alert(1))\" width=\"1\" height=\"1\"/><style>.a{fill:red}</style>")
        Assert.DoesNotContain("@import", output)
        Assert.DoesNotContain("javascript", output)
        Assert.Contains(".a{fill:red}", output)

    [<Fact>]
    let ``sanitizeString rejects non-svg root`` () =
        Assert.True(Result.isError (SvgParser.sanitizeString "<html><body/></html>"))

    [<Fact>]
    let ``sanitize cleans a parsed Svg including anchor bodies`` () =
        let input = wrap "<a href=\"javascript:alert(1)\"><script>alert(2)</script><circle cx=\"1\" cy=\"1\" r=\"1\"/></a>"
        match SvgParser.ofString input |> Result.bind (fun r -> SvgParser.sanitize r.Value) with
        | Error e -> failwithf "sanitize failed: %s" e.Message
        | Ok svg ->
            let output = Svg.toString svg
            Assert.DoesNotContain("script", output)
            Assert.DoesNotContain("javascript", output)
            Assert.Contains("<circle", output)

    [<Fact>]
    let ``sanitize keeps an ordinary drawing intact`` () =
        let center = Point.ofInts (50, 50)
        let radius = Length.ofInt 30
        let fillColor = Color.ofName Colors.Red
        let style = Style.createWithFill fillColor
        let original = Circle.create center radius |> Element.createWithStyle style |> Svg.ofElement
        match SvgParser.sanitize original with
        | Error e -> failwithf "sanitize failed: %s" e.Message
        | Ok svg -> Assert.Equal(Svg.toString original, Svg.toString svg)

    // Wiki: SvgParser page — Sanitize untrusted SVG example
    [<Fact>]
    let ``SvgParser wiki - sanitize untrusted SVG`` () =
        let uploaded = "<svg xmlns=\"http://www.w3.org/2000/svg\" onload=\"alert(1)\"><script>alert(2)</script><circle cx=\"50\" cy=\"50\" r=\"30\"/></svg>"
        match SvgParser.ofString uploaded |> Result.bind (fun result -> SvgParser.sanitize result.Value) with
        | Error e -> failwithf "Error: %s" e.Message
        | Ok safeSvg ->
            let output = safeSvg |> Svg.toString
            Assert.DoesNotContain("alert", output)
            Assert.Contains("<circle", output)

    // --- mXSS, namespace, CSS escape and url() sanitizer hardening ---

    [<Fact>]
    let ``sanitizeString blocks mXSS via style inside desc or title`` () =
        let descPayload = wrap "<desc><style><![CDATA[</style><script>alert(1)</script>]]></style>safe caption</desc><circle r=\"1\"/>"
        let descOut = sanitized descPayload
        Assert.DoesNotContain("<style", descOut)
        Assert.DoesNotContain("<script", descOut)
        Assert.Contains("<desc>safe caption</desc>", descOut)

        let titlePayload = wrap "<title><style><!-- </style><img src=x onerror=alert(1)> --></style>My Title</title>"
        let titleOut = sanitized titlePayload
        Assert.DoesNotContain("<style", titleOut)
        Assert.DoesNotContain("onerror", titleOut)
        Assert.Contains("<title>My Title</title>", titleOut)

    [<Fact>]
    let ``sanitizeString drops style containing angle brackets and unwraps safe CDATA`` () =
        let badStyle = sanitized (wrap "<style><![CDATA[</style><script>alert(1)</script>]]></style><circle r=\"1\"/>")
        Assert.DoesNotContain("<style", badStyle)
        Assert.DoesNotContain("<script", badStyle)

        let goodStyle = sanitized (wrap "<style><![CDATA[.a{fill:red}]]></style><circle r=\"1\"/>")
        Assert.DoesNotContain("CDATA", goodStyle)
        Assert.Contains("<style>.a{fill:red}</style>", goodStyle)

    [<Fact>]
    let ``sanitizeString enforces SVG namespace on root and child elements`` () =
        let xhtmlRoot = "<svg xmlns=\"http://www.w3.org/1999/xhtml\"><circle r=\"1\"/></svg>"
        Assert.True(Result.isError (SvgParser.sanitizeString xhtmlRoot))

        let xhtmlChild = sanitized "<svg xmlns=\"http://www.w3.org/2000/svg\" xmlns:xhtml=\"http://www.w3.org/1999/xhtml\"><a xmlns=\"http://www.w3.org/1999/xhtml\" href=\"https://example.com\"><rect width=\"1\" height=\"1\"/></a><circle r=\"1\"/></svg>"
        Assert.DoesNotContain("xhtml", xhtmlChild)
        Assert.DoesNotContain("<a", xhtmlChild)
        Assert.Contains("<circle", xhtmlChild)

    [<Theory>]
    [<InlineData("@/*x*/import url(https://evil.example/x.css);")>]
    [<InlineData("@\\69 mport url(https://evil.example/x.css);")>]
    [<InlineData("rect{fill:url(java\\73 cript:alert(1))}")>]
    [<InlineData("rect{background:url(data:image/svg+xml;base64,AAAA)}")>]
    [<InlineData("rect{fill:url(https://evil.example/x.svg#g)}")>]
    [<InlineData("rect{background:image-set(\"https://evil.example/x.png\" 1x)}")>]
    let ``sanitizeString removes obfuscated and external CSS`` (css: string) =
        let output = sanitized (wrap ("<style>" + css + "</style><rect width=\"1\" height=\"1\"/>"))
        Assert.DoesNotContain("<style", output)
        Assert.Contains("<rect", output)

    [<Fact>]
    let ``sanitizeString keeps same-document url references in CSS and attributes`` () =
        let output = sanitized (wrap "<style>.a{fill:url(#grad1)}</style><rect filter=\"url(#blur)\" width=\"1\" height=\"1\"/>")
        Assert.Contains("url(#grad1)", output)
        Assert.Contains("filter=\"url(#blur)\"", output)

    [<Fact>]
    let ``sanitizeString strips external url references from presentation and animation attributes`` () =
        let output = sanitized (wrap "<rect filter=\"url(https://evil.example/x.svg#f)\" width=\"1\" height=\"1\"/><animate href=\"https://evil.example/x\" attributeName=\"opacity\" to=\"1\"/>")
        Assert.DoesNotContain("evil.example", output)
        Assert.Contains("<rect", output)

    [<Fact>]
    let ``sanitizeString rejects malformed raster data URI prefix`` () =
        let output = sanitized (wrap "<image href=\"data:image/png+xml;base64,AAAA\" width=\"1\" height=\"1\"/>")
        Assert.DoesNotContain("href", output)

    // --- Name validation, null safety, eager style checks, editing splice ---

    [<Theory>]
    [<InlineData("?xml-stylesheet")>]
    [<InlineData("!--")>]
    [<InlineData("![CDATA[")>]
    [<InlineData("123bad")>]
    [<InlineData("foo:bar:baz")>]
    [<InlineData("foo:")>]
    [<InlineData(":foo")>]
    let ``Markup.isValidName rejects XML syntax smuggling names`` (badName: string) =
        Assert.False(Markup.isValidName badName)
        Assert.Throws<System.ArgumentException>(fun () -> RawElement.create badName [] [] |> ignore) |> ignore
        Assert.Throws<System.ArgumentException>(fun () -> Tag.create badName |> ignore) |> ignore

    [<Fact>]
    let ``Attribute.toString handles null value safely`` () =
        let attribute = Attribute.createXML "data-x" null
        Assert.Equal("data-x=\"\"", Attribute.toString attribute)

    [<Fact>]
    let ``Style.createNamed validates CSS selector eagerly`` () =
        let fillColor = Color.ofName Colors.Red
        let strokeColor = Color.ofName Colors.Blue
        Assert.Throws<System.ArgumentException>(fun () ->
            Style.createNamed fillColor strokeColor Length.one 1.0 1.0 "a{}*{fill:red}" |> ignore) |> ignore

    [<Fact>]
    let ``Svg.toStringForEditing only splices before final closing svg tag`` () =
        let raw = RawElement.create "metadata" [] [ RawText "</svg>" ]
        let defs = { SvgDefinitions.create with Contents = Seq.singleton (RawDef raw) }
        let center = Point.ofInts (10, 10)
        let radius = Length.ofInt 5
        let circle = Circle.create center radius |> Element.create
        let svg = Svg.ofElement circle |> Svg.withDefinitions defs
        let edited = Svg.toStringForEditing svg
        Assert.Contains("<metadata>&lt;/svg&gt;</metadata>", edited)
        Assert.Contains("data-edit-id=\"0\"", edited)

    // --- Algorithmic complexity DoS guards ---

    [<Fact>]
    let ``Parser handles repeated unclosed CSS comments and unclosed svg tags linearly`` () =
        let css = String.replicate 10000 "/*"
        let svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><style>" + css + "</style><circle cx=\"1\" cy=\"1\" r=\"1\"/></svg>"
        match SvgParser.ofString svg with
        | Error e -> failwithf "parse failed: %s" e.Message
        | Ok result -> Assert.Contains("<circle", Svg.toString result.Value)

        let malformedHtml = "<html><body>" + String.replicate 10000 "<svg>" + "</body></html>"
        Assert.Empty(SvgParser.ofHtmlString malformedHtml)

    [<Fact>]
    let ``Parser handles large path data and defs without stack overflow`` () =
        let segments = String.replicate 5000 " 1 2"
        let pathSvg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><path d=\"M 0 0 L" + segments + "\"/></svg>"
        match SvgParser.ofString pathSvg with
        | Error e -> failwithf "parse failed: %s" e.Message
        | Ok result -> Assert.Contains("<path", Svg.toString result.Value)

        let manyDefs = String.replicate 5000 "<circle cx=\"1\" cy=\"1\" r=\"1\"/>"
        let defsSvg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><defs>" + manyDefs + "</defs></svg>"
        match SvgParser.ofString defsSvg with
        | Error e -> failwithf "parse failed: %s" e.Message
        | Ok result -> Assert.Contains("<defs>", Svg.toString result.Value)
