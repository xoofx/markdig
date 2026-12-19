// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
using Markdig.Syntax;

namespace Markdig.Parsers;

/// <summary>
/// A block parser for a <see cref="QuoteBlock"/>.
/// </summary>
/// <seealso cref="BlockParser" />
public class QuoteBlockParser : BlockParser
{
    /// <summary>
    /// Initializes a new instance of the <see cref="QuoteBlockParser"/> class.
    /// </summary>
    public QuoteBlockParser()
    {
        OpeningCharacters = ['>'];
    }

    /// <summary>
    /// Attempts to open a block at the current parser position.
    /// </summary>
    public override BlockState TryOpen(BlockProcessor processor)
    {
        if (processor.IsCodeIndent)
        {
            return BlockState.None;
        }

        var quote = new QuoteBlock(this)
        {
            QuoteChar = processor.CurrentChar,
            Column = processor.Column,
            Span = new SourceSpan(processor.Start, processor.Line.End),
        };

        if (processor.TrackTrivia)
        {
            quote.LinesBefore = processor.TakeLinesBefore();
        }

        processor.NewBlocks.Push(quote);
        return ParseQuoteLine(processor, quote);
    }

    /// <summary>
    /// Attempts to continue parsing the specified block.
    /// </summary>
    public override BlockState TryContinue(BlockProcessor processor, Block block)
    {
        var quote = (QuoteBlock)block;
        if (processor.IsCodeIndent || processor.CurrentChar != quote.QuoteChar)
        {
            if (!processor.IsCodeIndent && processor.IsBlankLine)
            {
                return BlockState.BreakDiscard;
            }

            // Only a quote with content can have a lazy continuation line.
            if (processor.TrackTrivia && quote.Count != 0 && !processor.IsBlankLine)
            {
                quote.QuoteLines.Add(new QuoteBlockLine
                {
                    QuoteChar = false,
                    NewLine = processor.Line.NewLine,
                });
            }
            return BlockState.None;
        }

        block.UpdateSpanEnd(processor.Line.End);
        return ParseQuoteLine(processor, quote);
    }

    private static BlockState ParseQuoteLine(BlockProcessor processor, QuoteBlock quote)
    {
        var sourcePosition = processor.Start;
        var c = processor.NextChar();
        // A tab after the quote char stays in the trivia, even when the quote marker consumes all of it
        var triviaStart = processor.Start;
        if (c == ' ')
        {
            processor.NextColumn();
            processor.SkipFirstUnwindSpace = true;
            triviaStart = processor.Start;
        }
        else if (c == '\t')
        {
            processor.NextColumn();
        }

        if (!processor.TrackTrivia)
        {
            return BlockState.Continue;
        }

        var triviaBefore = processor.UseTrivia(sourcePosition - 1);
        processor.TriviaStart = triviaStart;
        // Only spaces and tabs make a blank line. Other Unicode whitespace can
        // still be quote trivia, but must be left for the child parser to process.
        var remaining = processor.Line;
        bool blank = remaining.TrimStartSpaceOrTab();
        var lines = quote.QuoteLines;
        if (!blank && quote.Count == 0 && lines.Count != 0)
        {
            // The first child needs the preceding line breaks to render its quote indents.
            // Their spaces and tabs already belong to the markers, so the slices are empty.
            processor.LinesBefore ??= new(lines.Count);
            foreach (var previous in lines)
            {
                var after = previous.TriviaAfter;
                processor.LinesBefore.Add(new StringSlice(after.Text, after.End + 1, after.End, previous.NewLine));
            }
        }

        lines.Add(new QuoteBlockLine
        {
            TriviaBefore = triviaBefore,
            TriviaAfter = remaining.IsEmptyOrWhitespace() ? processor.UseTrivia(processor.Line.End) : StringSlice.Empty,
            QuoteChar = true,
            HasSpaceAfterQuoteChar = c == ' ',
            NewLine = processor.Line.NewLine,
        });

        // Until a child starts, QuoteLines owns the entire line. Do not also queue a
        // blank line that could escape to a sibling when an enclosing container closes.
        return blank && quote.Count == 0 ? BlockState.ContinueDiscard : BlockState.Continue;
    }
}
