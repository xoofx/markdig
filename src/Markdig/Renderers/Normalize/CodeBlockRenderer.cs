// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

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

            renderer.Write(fencedCodeBlock.FencedChar, fencedCharCount);
            if (fencedCodeBlock.Info != null)
            {
                renderer.Write(fencedCodeBlock.Info);
            }
            if (!string.IsNullOrEmpty(fencedCodeBlock.Arguments))
            {
                renderer.Write(' ').Write(fencedCodeBlock.Arguments);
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
