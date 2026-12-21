// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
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
        // Block continue walks from the outer container inward. A closing fence that can
        // close a nested container must not be consumed by the outer container first.
        if (block is CustomContainer container)
        {
            var nested = FindInnermostOpenContainer(container);
            if (nested is not null && IsClosingFence(processor, nested))
            {
                // Match FencedBlockParserBase: keep the line intact for inner blocks.
                processor.GoToColumn(processor.ColumnBeforeIndent);
                return BlockState.Continue;
            }
        }

        return base.TryContinue(processor, block);
    }

    private static CustomContainer? FindInnermostOpenContainer(ContainerBlock container)
    {
        if (container.Count == 0)
        {
            return null;
        }

        var last = container.LastChild;
        if (last is CustomContainer nested)
        {
            if (nested.ClosingFencedCharCount != 0)
            {
                return null;
            }

            return FindInnermostOpenContainer(nested) ?? nested;
        }

        return last is ContainerBlock childContainer ? FindInnermostOpenContainer(childContainer) : null;
    }

    private static bool IsClosingFence(BlockProcessor processor, CustomContainer fence)
    {
        if (processor.IsCodeIndent)
        {
            return false;
        }

        var line = processor.Line;
        int closingCount = line.CountAndSkipChar(fence.FencedChar);
        char c = line.CurrentChar;

        // The line must contain only fence characters followed only by whitespaces.
        return fence.OpeningFencedCharCount <= closingCount &&
               c.IsWhiteSpaceOrZero() &&
               line.TrimEnd();
    }
}
