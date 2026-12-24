namespace SharpVG

/// Validation and escaping helpers that keep caller-supplied names and CSS fragments
/// from injecting markup or style rules into SVG output.
module Markup =

    let private forbiddenNameChars = set [ '"'; '\''; '<'; '>'; '/'; '='; '&'; '`' ]

    /// True when the string can be used as an XML element or attribute name without
    /// breaking out of the tag (no whitespace, control characters or markup delimiters).
    let isValidName (name: string) =
        not (System.String.IsNullOrEmpty name)
        && name |> Seq.forall (fun c ->
            not (System.Char.IsWhiteSpace c)
            && not (System.Char.IsControl c)
            && not (forbiddenNameChars.Contains c))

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
