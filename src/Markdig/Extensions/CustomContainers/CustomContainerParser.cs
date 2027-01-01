// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Parsers;
using Markdig.Syntax;

namespace Markdig.Extensions.CustomContainers;

/// <summary>
/// The block parser for a <see cref="CustomContainer"/>.
/// </summary>
/// <seealso cref="FencedBlockParserBase{CustomContainer}" />
public class CustomContainerParser : FencedBlockParserBase<CustomContainer>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CustomContainerParser"/> class.
    /// </summary>
    public CustomContainerParser()
    {
        OpeningCharacters = [':'];

        // We don't need a prefix
        InfoPrefix = null;
    }

    /// <summary>
    /// Performs the create fenced block operation.
    /// </summary>
    protected override CustomContainer CreateFencedBlock(BlockProcessor processor)
    {
        return new CustomContainer(this);
    }

    /// <summary>
    /// Attempts to continue parsing the specified block.
    /// </summary>
    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        if (block is CustomContainer container && processor.CurrentChar == container.FencedChar && !processor.IsCodeIndent)
        {
            var line = processor.Line;
            int count = line.CountAndSkipChar(container.FencedChar);
            if (count >= container.OpeningFencedCharCount && line.TrimEnd() &&
                CanCloseNestedContainer(processor, count))
            {
                // Leave the fence and its indentation for the next matching container.
                processor.GoToColumn(processor.ColumnBeforeIndent);
                return BlockState.Continue;
            }
        }

        return base.TryContinue(processor, block);
    }

    private static bool CanCloseNestedContainer(BlockProcessor processor, int count)
    {
        // Each matching container defers to the next one, so no descendant search is needed on ordinary lines.
        int indent = processor.Indent;
        for (int offset = 1; ; offset++)
        {
            switch (processor.PeekContinue(offset))
            {
                case CustomContainer nested:
                    if (nested.FencedChar == processor.CurrentChar && nested.OpeningFencedCharCount <= count)
                    {
                        return true;
                    }
                    break;
                case ListBlock:
                    break;
                case ListItemBlock item:
                    indent -= Math.Abs(item.ColumnWidth);
                    if (indent < 0)
                    {
                        return false;
                    }
                    break;
                default:
                    // In particular, a bare fence cannot continue a block quote without its '>' prefix.
                    return false;
            }
        }
    }
}
