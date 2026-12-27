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

    let private forbiddenSelectorChars = set [ '{'; '}'; ';'; '<'; '@'; '\\'; '/'; '"'; '\'' ]

    /// True when the string can be used as a CSS selector without starting a new rule,
    /// at-rule, comment or string.
    let isSafeCssSelector (selector: string) =
        not (System.String.IsNullOrEmpty selector)
        && selector |> Seq.forall (fun c ->
            not (System.Char.IsControl c) && not (forbiddenSelectorChars.Contains c))

    let private cssSpecialChars = set [ '{'; '}'; ';'; '('; ')'; '<'; '>'; '"'; '\''; '\\'; '/'; ':'; ','; '!'; '@' ]

    /// Escape characters in a CSS identifier (such as the id in url(#id)) that could end
    /// the value or rule. Ordinary ids are returned unchanged.
    let escapeCssIdentifier (identifier: string) =
        if isNull identifier then "" else
        identifier
        |> Seq.map (fun c ->
            if System.Char.IsWhiteSpace c || System.Char.IsControl c || cssSpecialChars.Contains c then
                "\\" + (int c).ToString("x") + " "
            else
                string c)
        |> String.concat ""
