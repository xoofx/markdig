// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
using Markdig.Syntax.Inlines;

namespace Markdig.Renderers.Roundtrip.Inlines;

/// <summary>
/// A Normalize renderer for a <see cref="LiteralInline"/>.
/// </summary>
/// <seealso cref="RoundtripObjectRenderer{LiteralInline}" />
public class LiteralInlineRenderer : RoundtripObjectRenderer<LiteralInline>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(RoundtripRenderer renderer, LiteralInline obj)
    {
        if (obj.IsFirstCharacterEscaped && obj.Content.Length > 0 && obj.Content[obj.Content.Start].IsAsciiPunctuation())
        {
            renderer.Write('\\');
        }

        if (renderer.EscapeTablePipes && obj.Content.AsSpan().IndexOf('|') >= 0)
        {
            var slice = obj.Content;
            int start = slice.Start;
            for (int i = start; i <= slice.End; i++)
            {
                if (slice.Text[i] == '|')
                {
                    if (i > start)
                    {
                        var segment = new StringSlice(slice.Text, start, i - 1);
                        renderer.Write(ref segment);
                    }
                    renderer.Write("\\|");
                    start = i + 1;
                }
            }
            if (start <= slice.End)
            {
                var tail = new StringSlice(slice.Text, start, slice.End);
                renderer.Write(ref tail);
            }
            return;
        }

        renderer.Write(ref obj.Content);
    }
}
