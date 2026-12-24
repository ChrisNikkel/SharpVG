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
