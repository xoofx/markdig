// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using Markdig.Renderers.Normalize;

namespace Markdig.Extensions.Mathematics;

/// <summary>
/// A Normalize renderer for a <see cref="MathInline"/>.
/// </summary>
/// <seealso cref="NormalizeObjectRenderer{MathInline}" />
public class NormalizeMathInlineRenderer : NormalizeObjectRenderer<MathInline>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(NormalizeRenderer renderer, MathInline obj)
    {
        renderer.Write(obj.Delimiter, obj.DelimiterCount);
        var content = obj.Content.AsSpan();
        // Escaped trailing whitespace is part of the formula. The parser needs matching opening whitespace.
        if (!content.IsEmpty && content[content.Length - 1] is ' ' or '\t')
        {
            renderer.Write(' ');
        }

        if (renderer.EscapeTablePipes && content.IndexOf('|') >= 0)
        {
            renderer.Write(content.ToString().Replace("|", "\\|"));
        }
        else
        {
            renderer.Write(content);
        }
        renderer.Write(obj.Delimiter, obj.DelimiterCount);
    }
}
