namespace SharpVG

module Script =
    let toString script =
        "<script type=\"application/ecmascript\">" + Tag.toCData script + "</script>"

