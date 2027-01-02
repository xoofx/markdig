// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Syntax.Inlines;

namespace Markdig.Renderers.Normalize.Inlines;

/// <summary>
/// A Normalize renderer for a <see cref="CodeInline"/>.
/// </summary>
/// <seealso cref="NormalizeObjectRenderer{CodeInline}" />
public class CodeInlineRenderer : NormalizeObjectRenderer<CodeInline>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(NormalizeRenderer renderer, CodeInline obj)
    {
        var delimiterCount = 0;
        bool isParsedCountValid = obj.DelimiterCount > 0;
        string content = renderer.EscapeTablePipes ? obj.Content.Replace("|", "\\|") : obj.Content;
        for (var i = 0; i < content.Length; i++)
        {
            var index = content.IndexOf(obj.Delimiter, i);
            if (index == -1) break;

            var count = 1;
            for (i = index + 1; i < content.Length; i++)
            {
                if (content[i] == obj.Delimiter) count++;
                else break;
            }

            if (delimiterCount < count)
                delimiterCount = count;
            if (count == obj.DelimiterCount)
                isParsedCountValid = false;
        }
        delimiterCount++;

        // Delimiters of another length could match backticks in the text before the code
        if (isParsedCountValid && obj.Delimiter == '`' && renderer.HasLiteralBacktick)
        {
            delimiterCount = obj.DelimiterCount;
        }

        renderer.Write(obj.Delimiter, delimiterCount);
        if (content.Length != 0)
        {
            // Parsing strips one space from each end only when both are present
            // and the content is not entirely spaces.
            var first = content[0];
            var last = content[content.Length - 1];
            bool needsPadding = first == obj.Delimiter || last == obj.Delimiter ||
                                (first == ' ' && last == ' ' && !content.AsSpan().Trim(' ').IsEmpty);

            if (needsPadding)
            {
                renderer.Write(' ');
            }
            renderer.Write(content);
            if (needsPadding)
            {
                renderer.Write(' ');
            }
        }
        else
        {
            renderer.Write(' ');
        }
        renderer.Write(obj.Delimiter, delimiterCount);
    }
}
