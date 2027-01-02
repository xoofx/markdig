// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Extensions.Tables;
using Markdig.Syntax;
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
        if (isParsedCountValid && delimiterCount != obj.DelimiterCount && IsAfterDelimiter(renderer, obj))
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

    /// <summary>
    /// Checks if the text before the code contains the character that delimits the code.
    /// </summary>
    private static bool IsAfterDelimiter(NormalizeRenderer renderer, CodeInline code)
    {
        ContainerInline? root = code.Parent;
        while (root?.Parent is { } parent)
        {
            root = parent;
        }

        // A code can span several cells of a pipe table, unless the table is a GFM one
        MarkdownObject? scope = !renderer.EscapeTablePipes && root?.ParentBlock?.Parent is TableCell { Parent.Parent: Table table }
            ? table
            : root;
        if (scope is null)
        {
            return false;
        }

        foreach (var descendant in scope.Descendants())
        {
            if (descendant == code)
            {
                break;
            }
            if (descendant is LiteralInline literal && literal.Content.AsSpan().IndexOf(code.Delimiter) >= 0)
            {
                return true;
            }
        }

        return false;
    }
}
