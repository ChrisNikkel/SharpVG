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
        let style = Style.empty |> Style.withName "x]]><script>alert(1)</script>"
        let result = style |> Style.toTag |> Tag.toString
        Assert.DoesNotContain("]]><script>", result)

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
