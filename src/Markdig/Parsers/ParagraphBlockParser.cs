// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
using Markdig.Syntax;

namespace Markdig.Parsers;

/// <summary>
/// Block parser for a <see cref="ParagraphBlock"/>.
/// </summary>
/// <seealso cref="BlockParser" />
public class ParagraphBlockParser : BlockParser
{
    /// <summary>
    /// Gets or sets a value indicating whether setext headings are parsed.
    /// </summary>
    public bool ParseSetextHeadings { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether setext headings are parsed.
    /// </summary>
    [Obsolete("Use ParseSetextHeadings instead.", error: false)]
    public bool ParseSetexHeadings
    {
        get => ParseSetextHeadings;
        set => ParseSetextHeadings = value;
    }

    /// <summary>
    /// Attempts to open a block at the current parser position.
    /// </summary>
    public override BlockState TryOpen(BlockProcessor processor)
    {
        if (processor.IsBlankLine)
        {
            return BlockState.None;
        }

        // We continue trying to match by default
        var paragraph = new ParagraphBlock(this)
        {
            Column = processor.Column,
            Span = new SourceSpan(processor.Line.Start, processor.Line.End),
        };

        if (processor.TrackTrivia)
        {
            paragraph.LinesBefore = processor.TakeLinesBefore();
            paragraph.NewLine = processor.Line.NewLine;
        }

        processor.NewBlocks.Push(paragraph);
        return BlockState.Continue;
    }

    /// <summary>
    /// Attempts to continue parsing the specified block.
    /// </summary>
    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        if (processor.IsBlankLine)
        {
            return BlockState.BreakDiscard;
        }

        if (!processor.IsCodeIndent && ParseSetextHeadings)
        {
            return TryParseSetextHeading(processor, block);
        }
        block.NewLine = processor.Line.NewLine;
        block.UpdateSpanEnd(processor.Line.End);
        return BlockState.Continue;
    }

    /// <summary>
    /// Performs the close operation.
    /// </summary>
    public override bool Close(BlockProcessor processor, Block block)
    {
        if (block is ParagraphBlock paragraph)
        {
            ref var lines = ref paragraph.Lines;

            if (processor.TrackTrivia)
            {
                TryMatchLinkReferenceDefinitionTrivia(ref lines, processor, paragraph);
            }
            else
            {
                TryMatchLinkReferenceDefinition(ref lines, processor, paragraph);
            }

            int lineCount = lines.Count;

            // If Paragraph is empty, we can discard it
            if (lineCount == 0)
            {
                return false;
            }

            if (!processor.TrackTrivia)
            {
                for (int i = 0; i < lineCount; i++)
                {
                    lines.Lines[i].Slice.TrimStartSpaceOrTab();
                }
                lines.Lines[lineCount - 1].Slice.TrimEndSpaceOrTab();
            }
        }

        return true;
    }

    private BlockState TryParseSetextHeading(BlockProcessor state, Block block)
    {
        var line = state.Line;
        var sourcePosition = line.Start;
        int count = 0;
        char headingChar = GetHeadingChar(ref line, ref count);

        if (headingChar != 0)
        {
            var paragraph = (ParagraphBlock)block;

            bool foundLrd;
            if (state.TrackTrivia)
            {
                foundLrd = TryMatchLinkReferenceDefinitionTrivia(ref paragraph.Lines, state, paragraph);
            }
            else
            {
                foundLrd = TryMatchLinkReferenceDefinition(ref paragraph.Lines, state, paragraph);
            }

            // If we matched a LinkReferenceDefinition before matching the heading, and the remaining
            // lines are empty, we can early exit and remove the paragraph
            var parent = block.Parent;
            // A setext underline cannot be a lazy continuation line, so every container
            // around the paragraph must continue on this line
            bool isSetTextHeading = !state.IsLazy || !state.HasUnmatchedBlocks || !(parent is QuoteBlock || parent is ListItemBlock);
            if (!(foundLrd && paragraph.Lines.Count == 0) && isSetTextHeading)
            {
                // We discard the paragraph that will be transformed to a heading
                state.Discard(paragraph);

                while (state.CurrentChar == headingChar)
                {
                    state.NextChar();
                }

                int level = headingChar == '=' ? 1 : 2;

                var heading = new HeadingBlock(this)
                {
                    Column = paragraph.Column,
                    Span = new SourceSpan(paragraph.Span.Start, line.End),
                    Level = level,
                    Lines = paragraph.Lines,
                    IsSetext = true,
                    HeaderCharCount = count,
                };

                if (state.TrackTrivia)
                {
                    heading.LinesBefore = paragraph.LinesBefore;
                    heading.TriviaBefore = state.UseTrivia(sourcePosition - 1); // remove dashes
                    heading.TriviaAfter = new StringSlice(state.Line.Text, state.Start, line.End);
                    heading.NewLine = state.Line.NewLine;
                    heading.SetextNewline = paragraph.NewLine;
                }
                else
                {
                    // Trim like a paragraph: the trailing spaces of a line before the last one
                    // can make a hard line break
                    var lines = heading.Lines.Lines;
                    for (int i = 0; i < heading.Lines.Count; i++)
                    {
                        lines[i].Slice.TrimStartSpaceOrTab();
                    }
                    lines[heading.Lines.Count - 1].Slice.TrimEndSpaceOrTab();
                }

                // Remove the paragraph as a pending block
                state.NewBlocks.Push(heading);

                return BlockState.BreakDiscard;
            }

            if (foundLrd)
            {
                KeepAsLastBlock(paragraph);
            }
        }

        block.UpdateSpanEnd(state.Line.End);

        return BlockState.Continue;
    }

    // The first definitions of a document add their group to the document, after this paragraph when it is
    // a child of the document. A paragraph that stays open must remain the last block: the parsers of the
    // next lines look at the last block to know that they interrupt a paragraph.
    private static void KeepAsLastBlock(ParagraphBlock paragraph)
    {
        var parent = paragraph.Parent!;
        int last = parent.Count - 1;
        if (last > 0 && parent[last] is LinkReferenceDefinitionGroup group && ReferenceEquals(parent[last - 1], paragraph))
        {
            parent.RemoveAt(last);
            parent.Insert(last - 1, group);
        }
    }

    private static char GetHeadingChar(ref StringSlice line, ref int count)
    {
        char headingChar = line.CurrentChar;

        if (headingChar == '=' || headingChar == '-')
        {
            count = line.CountAndSkipChar(headingChar);

            while (line.CurrentChar.IsSpaceOrTab())
            {
                line.NextChar();
            }

            if (line.IsEmpty)
            {
                return headingChar;
            }
        }

        return (char)0;
    }

    private static void RegisterSourceDefinition(MarkdownDocument document, LinkReferenceDefinition definition)
    {
        var references = document.GetLinkReferenceDefinitions(false);
        // An extension may have attached the registry before the first parsed definition.
        // Once definitions have source nodes, the registry must remain a detached lookup.
        if (ReferenceEquals(references.Parent, document))
        {
            document.Remove(references);
        }
        references.Set(definition.Label!, definition);
        definition.Parent = null;
    }

    private static bool TryMatchLinkReferenceDefinition(ref StringLineGroup lines, BlockProcessor state, ParagraphBlock paragraph)
    {
        bool atLeastOneFound = false;
        LinkReferenceDefinitionGroup? group = null;
        int lineIndex = 0;
        int charCount = lines.GetCharCount(0, lines.Count);

        while (lineIndex < lines.Count)
        {
            // If we have found a LinkReferenceDefinition, we can discard the previous paragraph
            var iterator = lines.ToCharIterator(lineIndex, charCount);
            if (LinkReferenceDefinition.TryParse(ref iterator, out LinkReferenceDefinition? linkReferenceDefinition))
            {
                RegisterSourceDefinition(state.Document, linkReferenceDefinition);
                atLeastOneFound = true;

                // Correct the locations of each field
                linkReferenceDefinition.Line = lines.Lines[lineIndex].Line;

                linkReferenceDefinition.Span = lines.ConvertToAbsoluteSpan(linkReferenceDefinition.Span, lineIndex);
                linkReferenceDefinition.LabelSpan = lines.ConvertToAbsoluteSpan(linkReferenceDefinition.LabelSpan, lineIndex);
                linkReferenceDefinition.UrlSpan = lines.ConvertToAbsoluteSpan(linkReferenceDefinition.UrlSpan, lineIndex);
                linkReferenceDefinition.TitleSpan = lines.ConvertToAbsoluteSpan(linkReferenceDefinition.TitleSpan, lineIndex);
                // Keep each run of definitions where its paragraph was, while retaining the document-wide lookup.
                if (group is null)
                {
                    group = new LinkReferenceDefinitionGroup
                    {
                        Line = linkReferenceDefinition.Line,
                        Span = linkReferenceDefinition.Span,
                    };
                    var parent = paragraph.Parent!;
                    int index = ReferenceEquals(parent.LastChild, paragraph) ? parent.Count - 1 : parent.IndexOf(paragraph);
                    parent.Insert(index, group);
                }
                group.Set(linkReferenceDefinition.Label!, linkReferenceDefinition);
                SkipParsedLines(ref lines, in iterator, ref lineIndex, ref charCount);
            }
            else
            {
                break;
            }
        }

        RemoveParsedLines(ref lines, lineIndex);
        UpdateStartOfRemainingParagraph(atLeastOneFound, ref lines, paragraph);
        return atLeastOneFound;
    }

    // Moves past the lines that a definition took, as StringLineGroup.Iterator.Remaining does, but without copying the
    // remaining lines or summing their length again: consecutive definitions in a paragraph are parsed in linear time.
    private static void SkipParsedLines(ref StringLineGroup lines, in StringLineGroup.Iterator iterator, ref int lineIndex, ref int charCount)
    {
        if (iterator.IsEmpty)
        {
            lineIndex = lines.Count;
            charCount = 0;
            return;
        }

        int nextLine = Math.Min(iterator.SliceIndex, lines.Count);
        charCount -= lines.GetCharCount(lineIndex, nextLine);
        lineIndex = nextLine;

        // The definition ended inside this line: the rest of it starts the remaining lines
        int offset = iterator.Offset;
        if (lineIndex < lines.Count && offset > 0)
        {
            ref StringLine line = ref lines.Lines[lineIndex];
            line.Column += offset;
            line.Slice.Start += offset;
            charCount -= offset;
        }
    }

    private static void RemoveParsedLines(ref StringLineGroup lines, int lineIndex)
    {
        if (lineIndex >= lines.Count)
        {
            if (lines.Count > 0)
            {
                lines.Clear();
            }
        }
        else if (lineIndex > 0)
        {
            lines.RemoveStartRange(lineIndex);
        }
    }

    // The paragraph that remains after its link reference definitions starts at its first remaining line
    private static void UpdateStartOfRemainingParagraph(bool atLeastOneFound, ref StringLineGroup lines, ParagraphBlock paragraph)
    {
        if (atLeastOneFound && lines.Count > 0)
        {
            ref var firstLine = ref lines.Lines[0];
            paragraph.Line = firstLine.Line;
            paragraph.Column = firstLine.Column;
            paragraph.Span.Start = firstLine.Slice.Start;
        }
    }

    private static bool TryMatchLinkReferenceDefinitionTrivia(ref StringLineGroup lines, BlockProcessor state, ParagraphBlock paragraph)
    {
        bool atLeastOneFound = false;
        int lineIndex = 0;
        int charCount = lines.GetCharCount(0, lines.Count);
        int insertIndex = -1;

        while (lineIndex < lines.Count)
        {
            // If we have found a LinkReferenceDefinition, we can discard the previous paragraph
            var iterator = lines.ToCharIterator(lineIndex, charCount);
            if (LinkReferenceDefinition.TryParseTrivia(
                ref iterator,
                out LinkReferenceDefinition? lrd,
                out SourceSpan triviaBeforeLabel,
                out SourceSpan labelWithTrivia,
                out SourceSpan triviaBeforeUrl,
                out SourceSpan unescapedUrl,
                out SourceSpan triviaBeforeTitle,
                out SourceSpan unescapedTitle,
                out SourceSpan triviaAfterTitle))
            {
                RegisterSourceDefinition(state.Document, lrd);
                atLeastOneFound = true;

                // Correct the locations of each field
                lrd.Line = lines.Lines[lineIndex].Line;
                var text = lines.Lines[lineIndex].Slice.Text;

                triviaBeforeLabel = lines.ConvertToAbsoluteSpan(triviaBeforeLabel, lineIndex);
                labelWithTrivia = lines.ConvertToAbsoluteSpan(labelWithTrivia, lineIndex);
                triviaBeforeUrl = lines.ConvertToAbsoluteSpan(triviaBeforeUrl, lineIndex);
                unescapedUrl = lines.ConvertToAbsoluteSpan(unescapedUrl, lineIndex);
                triviaBeforeTitle = lines.ConvertToAbsoluteSpan(triviaBeforeTitle, lineIndex);
                unescapedTitle = lines.ConvertToAbsoluteSpan(unescapedTitle, lineIndex);
                triviaAfterTitle = lines.ConvertToAbsoluteSpan(triviaAfterTitle, lineIndex);
                lrd.Span = lines.ConvertToAbsoluteSpan(lrd.Span, lineIndex);
                lrd.TriviaBefore = new StringSlice(text, triviaBeforeLabel.Start, triviaBeforeLabel.End);
                lrd.LabelSpan = lines.ConvertToAbsoluteSpan(lrd.LabelSpan, lineIndex);
                lrd.LabelWithTrivia = new StringSlice(text, labelWithTrivia.Start, labelWithTrivia.End);
                lrd.TriviaBeforeUrl = new StringSlice(text, triviaBeforeUrl.Start, triviaBeforeUrl.End);
                lrd.UrlSpan = lines.ConvertToAbsoluteSpan(lrd.UrlSpan, lineIndex);
                lrd.UnescapedUrl = new StringSlice(text, unescapedUrl.Start, unescapedUrl.End);
                lrd.TriviaBeforeTitle = new StringSlice(text, triviaBeforeTitle.Start, triviaBeforeTitle.End);
                lrd.TitleSpan = lines.ConvertToAbsoluteSpan(lrd.TitleSpan, lineIndex);
                lrd.UnescapedTitle = new StringSlice(text, unescapedTitle.Start, unescapedTitle.End);
                lrd.TriviaAfter = new StringSlice(text, triviaAfterTitle.Start, triviaAfterTitle.End);
                // The blank lines before the paragraph go to its first definition
                lrd.LinesBefore = paragraph.LinesBefore;
                paragraph.LinesBefore = null;

                SkipParsedLines(ref lines, in iterator, ref lineIndex, ref charCount);
                if (lineIndex >= lines.Count)
                {
                    state.LinesBefore = paragraph.LinesAfter; // ensure closed paragraph with linesafter placed back on stack
                }

                // The definitions go before the paragraph, in their order
                if (insertIndex < 0)
                {
                    insertIndex = paragraph.Parent!.IndexOf(paragraph);
                }
                paragraph.Parent!.Insert(insertIndex++, lrd);
            }
            else
            {
                break;
            }
        }

        RemoveParsedLines(ref lines, lineIndex);
        UpdateStartOfRemainingParagraph(atLeastOneFound, ref lines, paragraph);
        return atLeastOneFound;
    }

}