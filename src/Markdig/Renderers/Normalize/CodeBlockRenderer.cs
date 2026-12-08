// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using System.Text;

using Markdig.Syntax;

namespace Markdig.Renderers.Normalize;

/// <summary>
/// An Normalize renderer for a <see cref="CodeBlock"/> and <see cref="FencedCodeBlock"/>.
/// </summary>
/// <seealso cref="NormalizeObjectRenderer{CodeBlock}" />
public class CodeBlockRenderer : NormalizeObjectRenderer<CodeBlock>
{
    /// <summary>
    /// Gets or sets the output attributes on pre.
    /// </summary>
    public bool OutputAttributesOnPre { get; set; }

    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(NormalizeRenderer renderer, CodeBlock obj)
    {
        if (obj is FencedCodeBlock fencedCodeBlock)
        {
            int fencedCharCount = GetFenceLength(fencedCodeBlock);

            char fenceChar = fencedCodeBlock.FencedChar;
            renderer.Write(fenceChar, fencedCharCount);
            if (!string.IsNullOrEmpty(fencedCodeBlock.Info))
            {
                // An info that starts with the fence character would lengthen the fence
                if (fencedCodeBlock.Info![0] == fenceChar)
                {
                    renderer.Write(' ');
                }
                renderer.Write(FormatInfo(fencedCodeBlock.Info, fenceChar, isArguments: false));
            }
            if (!string.IsNullOrEmpty(fencedCodeBlock.Arguments))
            {
                renderer.Write(' ').Write(FormatInfo(fencedCodeBlock.Arguments!, fenceChar, isArguments: true));
            }

            /* TODO do we need this causes a empty space and would render html attributes to markdown.
            var attributes = obj.TryGetAttributes();
            if (attributes != null)
            {
                renderer.Write(' ');
                renderer.Write(attributes);
            }
            */
            renderer.WriteLine();

            renderer.WriteLeafRawLines(obj, true);
            renderer.Write(fencedCodeBlock.FencedChar, fencedCharCount);
        }
        else
        {
            renderer.WriteLeafRawLines(obj, false, true);
        }

        renderer.FinishBlock(renderer.Options.EmptyLineAfterCodeBlock);
    }

    /// <summary>
    /// Escapes the decoded info or arguments of a fenced code block so that they parse back to the same value: the
    /// parser decodes backslash escapes and entities, ends the info at a space or a tab, and rejects a backtick
    /// after a backtick fence.
    /// </summary>
    private static string FormatInfo(string text, char fenceChar, bool isArguments)
    {
        if (text.AsSpan().IndexOfAny("\\&`\t ".AsSpan()) < 0)
        {
            return text;
        }

        var builder = new StringBuilder(text.Length + 8);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\\')
            {
                builder.Append("\\\\");
            }
            else if (c == '`' && fenceChar == '`')
            {
                builder.Append("&#96;");
            }
            else if (c == ' ' && !isArguments)
            {
                builder.Append("&#32;");
            }
            else if (c == '\t' && !isArguments)
            {
                builder.Append("&#9;");
            }
            else
            {
                NormalizeLinkFormatter.AppendCharacter(builder, text, i, escapeTablePipes: false);
            }
        }
        return builder.ToString();
    }

    /// <summary>
    /// Gets the length of both fences: the opening length, as a closing fence is never shorter and a block ended by
    /// the end of the document or of its container has none, made longer than any line of the code that would close
    /// it once written without the indent of the opening fence.
    /// </summary>
    private static int GetFenceLength(FencedCodeBlock block)
    {
        char fenceChar = block.FencedChar;
        int length = block.OpeningFencedCharCount;
        if (length < 3 && fenceChar is '`' or '~')
        {
            length = 3;
        }

        var lines = block.Lines;
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines.Lines[i].Slice;
            int indent = 0;
            while (indent < 4 && line.CurrentChar == ' ')
            {
                indent++;
                line.NextChar();
            }

            if (indent < 4 && line.CurrentChar == fenceChar)
            {
                int count = line.CountAndSkipChar(fenceChar);
                if (count >= length && line.IsEmptyOrWhitespace())
                {
                    length = count + 1;
                }
            }
        }

        return length;
    }
}
