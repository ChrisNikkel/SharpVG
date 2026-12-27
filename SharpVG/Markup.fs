namespace SharpVG

/// Validation and escaping helpers that keep caller-supplied names and CSS fragments
/// from injecting markup or style rules into SVG output.
module Markup =

    let private isNameStartChar (c: char) =
        System.Char.IsLetter c || c = '_'

    let private isNameChar (c: char) =
        System.Char.IsLetterOrDigit c || c = '_' || c = '-' || c = '.' || c = ':'

    /// True when the string is a valid XML element or attribute name (starts with a
    /// letter or underscore, followed by letters, digits, '_', '-', '.' or a single
    /// internal ':' for a namespace prefix).
    let isValidName (name: string) =
        if System.String.IsNullOrEmpty name then false
        elif not (isNameStartChar name.[0]) then false
        else
            let mutable valid = true
            let mutable colons = 0
            let mutable i = 1
            while valid && i < name.Length do
                let c = name.[i]
                if not (isNameChar c) then
                    valid <- false
                elif c = ':' then
                    colons <- colons + 1
                    if colons > 1 || i = name.Length - 1 || not (isNameStartChar name.[i + 1]) then
                        valid <- false
                i <- i + 1
            valid

    /// Throw ArgumentException if the name is not a safe XML name.
    let validateName (kind: string) (name: string) =
        if not (isValidName name) then
            invalidArg kind (sprintf "Invalid %s name: %A" kind name)

    let private isForbiddenSelectorChar (c: char) =
        match c with
        | '{' | '}' | ';' | '<' | '@' | '\\' | '/' | '"' | '\'' -> true
        | _ -> System.Char.IsControl c

    /// True when the string can be used as a CSS selector without starting a new rule,
    /// at-rule, comment or string.
    let isSafeCssSelector (selector: string) =
        if System.String.IsNullOrEmpty selector then
            false
        else
            let mutable safe = true
            let mutable i = 0
            while safe && i < selector.Length do
                if isForbiddenSelectorChar selector.[i] then
                    safe <- false
                i <- i + 1
            safe

    let private isCssSpecialChar (c: char) =
        match c with
        | '{' | '}' | ';' | '(' | ')' | '<' | '>' | '"' | '\'' | '\\' | '/' | ':' | ',' | '!' | '@' -> true
        | _ -> System.Char.IsWhiteSpace c || System.Char.IsControl c

    /// Escape characters in a CSS identifier (such as the id in url(#id)) that could end
    /// the value or rule. Ordinary ids are returned unchanged.
    let escapeCssIdentifier (identifier: string) =
        if isNull identifier then
            ""
        else
            let mutable firstSpecial = -1
            let mutable i = 0
            while firstSpecial = -1 && i < identifier.Length do
                if isCssSpecialChar identifier.[i] then
                    firstSpecial <- i
                i <- i + 1
            if firstSpecial = -1 then
                identifier
            else
                let sb = System.Text.StringBuilder(identifier.Length + 8)
                if firstSpecial > 0 then
                    sb.Append(identifier, 0, firstSpecial) |> ignore
                for j = firstSpecial to identifier.Length - 1 do
                    let c = identifier.[j]
                    if isCssSpecialChar c then
                        sb.Append('\\').Append((int c).ToString("x")).Append(' ') |> ignore
                    else
                        sb.Append(c) |> ignore
                sb.ToString()
