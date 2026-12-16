// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Renderers.Normalize;

namespace Markdig.Extensions.Abbreviations;

/// <summary>
/// A Normalize renderer for a <see cref="AbbreviationInline"/>.
/// </summary>
/// <seealso cref="NormalizeObjectRenderer{AbbreviationInline}" />
public class NormalizeAbbreviationRenderer : NormalizeObjectRenderer<AbbreviationInline>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(NormalizeRenderer renderer, AbbreviationInline obj)
    {
        renderer.Write(obj.Abbreviation.Label);
    }
}
