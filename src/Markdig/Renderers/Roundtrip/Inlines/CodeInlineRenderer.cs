// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
using Markdig.Syntax.Inlines;

namespace Markdig.Renderers.Roundtrip.Inlines;

/// <summary>
/// A Normalize renderer for a <see cref="CodeInline"/>.
/// </summary>
/// <seealso cref="RoundtripObjectRenderer{CodeInline}" />
public class CodeInlineRenderer : RoundtripObjectRenderer<CodeInline>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(RoundtripRenderer renderer, CodeInline obj)
    {
        renderer.Write(obj.Delimiter, obj.DelimiterCount);
        if (!obj.ContentSpan.IsEmpty)
        {
            // Write line endings separately so the renderer restores each block quote prefix.
            var content = obj.ContentWithTrivia.AsSpan();
            int index;
            while ((index = content.IndexOfAny('\r', '\n')) >= 0)
            {
                renderer.Write(content.Slice(0, index));
                var newLine = content[index] == '\n' ? NewLine.LineFeed
                    : index + 1 < content.Length && content[index + 1] == '\n' ? NewLine.CarriageReturnLineFeed
                    : NewLine.CarriageReturn;
                renderer.WriteLine(newLine);
                content = content.Slice(index + newLine.Length());
            }
            renderer.Write(content);
        }
        renderer.Write(obj.Delimiter, obj.DelimiterCount);
    }
}
