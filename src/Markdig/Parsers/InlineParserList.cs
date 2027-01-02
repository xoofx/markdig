// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using System.Buffers;

namespace Markdig.Parsers;

/// <summary>
/// A list of <see cref="InlineParser"/>.
/// </summary>
/// <seealso cref="ParserList{InlineParser, InlineParserState}" />
public class InlineParserList : ParserList<InlineParser, InlineProcessor>
{
    // Parsers that search their possible matches themselves, or null if there are none.
    private readonly InlineParser[]? _searchingParsers;

    // The opening characters of all other parsers.
    private readonly SearchValues<char>? _otherOpeningCharacters;

    // The opening characters of the parsers that may change the open containers, or null if a global parser may.
    private readonly SearchValues<char>? _containerChangingCharacters;

    /// <summary>
    /// Initializes a new instance of the InlineParserList class.
    /// </summary>
    public InlineParserList(IEnumerable<InlineParser> parsers) : base(parsers)
    {
        // Prepare the list of post inline processors
        var postInlineProcessors = new List<IPostInlineProcessor>();
        foreach (var parser in this)
        {
            if (parser is IPostInlineProcessor delimProcessor)
            {
                postInlineProcessors.Add(delimProcessor);
            }
        }
        PostInlineProcessors = postInlineProcessors.ToArray();

        // A global parser is tried at every opening character, so skipping one would change its results
        if (GlobalParsers is null)
        {
            var searchingParsers = new List<InlineParser>();
            var otherOpeningCharacters = new List<char>();
            var containerChangingCharacters = new List<char>();
            foreach (var openingChar in OpeningCharacters)
            {
                var openingParsers = GetParsersForOpeningCharacter(openingChar)!;
                if (!Array.TrueForAll(openingParsers, openingParser => openingParser.KeepsOpenContainers))
                {
                    containerChangingCharacters.Add(openingChar);
                }

                if (!Array.TrueForAll(openingParsers, openingParser => openingParser.CanSearchPossibleMatch))
                {
                    otherOpeningCharacters.Add(openingChar);
                    continue;
                }

                foreach (var openingParser in openingParsers)
                {
                    if (!searchingParsers.Contains(openingParser))
                    {
                        searchingParsers.Add(openingParser);
                    }
                }
            }

            _containerChangingCharacters = SearchValues.Create(containerChangingCharacters.ToArray());

            if (searchingParsers.Count > 0)
            {
                _searchingParsers = searchingParsers.ToArray();
                _otherOpeningCharacters = SearchValues.Create(otherOpeningCharacters.ToArray());
            }
        }
    }

    /// <summary>
    /// Gets the registered post inline processors.
    /// </summary>
    public IPostInlineProcessor[] PostInlineProcessors { get; private set; }

    /// <summary>
    /// Determines whether all the parsers tried at the specified character keep the open containers as they are.
    /// </summary>
    /// <param name="c">The character.</param>
    /// <returns><c>true</c> if <see cref="InlineParser.KeepsOpenContainers"/> is <c>true</c> for all of them; <c>false</c> otherwise</returns>
    internal bool KeepsOpenContainers(char c)
    {
        return _containerChangingCharacters is not null && !_containerChangingCharacters.Contains(c);
    }

    /// <summary>
    /// Searches for an opening character like <see cref="ParserList{T, TState}.IndexOfOpeningCharacter"/>, skipping
    /// the positions where <see cref="InlineParser.IndexOfPossibleMatch"/> rules out every parser of the character.
    /// </summary>
    /// <param name="processor">The processor that parses the text. It keeps the last possible match found.</param>
    /// <param name="text">The text.</param>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    /// <returns>The position of the first opening character that may start a match; if not found, returns -1</returns>
    internal int IndexOfOpeningCharacterThatMayMatch(InlineProcessor processor, string text, int start, int end)
    {
        if (_searchingParsers is null)
        {
            return IndexOfOpeningCharacter(text, start, end);
        }

        // Both positions depend on the text alone, so the last ones found stay valid until the scan passes them.
        // Searching again at each call would scan the rest of the text each time, e.g. on a long line of links
        // without any other opening character.
        ref var possibleMatch = ref processor.PossibleMatch;
        if (!ReferenceEquals(possibleMatch.Text, text) || possibleMatch.End != end)
        {
            possibleMatch.Text = text;
            possibleMatch.End = end;
            possibleMatch.Start = int.MaxValue;
            possibleMatch.OtherStart = int.MaxValue;
        }

        if (start < possibleMatch.OtherStart || possibleMatch.OtherIndex < start)
        {
            int index = text.AsSpan(start, end - start + 1).IndexOfAny(_otherOpeningCharacters!);
            possibleMatch.OtherStart = start;
            possibleMatch.OtherIndex = index >= 0 ? index + start : int.MaxValue;
        }

        if (start < possibleMatch.Start || possibleMatch.Index < start)
        {
            SearchPossibleMatch(ref possibleMatch, text, start, end);
        }

        int next = Math.Min(possibleMatch.Index, possibleMatch.OtherIndex);
        return next <= end ? next : -1;
    }

    private void SearchPossibleMatch(ref PossibleMatch possibleMatch, string text, int start, int end)
    {
        int index = int.MaxValue;

        foreach (var parser in _searchingParsers!)
        {
            int parserIndex = parser.IndexOfPossibleMatch(text, start, end);
            if (parserIndex >= 0 && parserIndex < index)
            {
                index = parserIndex;
            }
        }

        possibleMatch.Start = start;
        possibleMatch.Index = index;
    }

    /// <summary>
    /// The first possible match of the searching parsers and the first opening character of the other parsers,
    /// searched from <see cref="Start"/> and <see cref="OtherStart"/> to <see cref="End"/> of a text.
    /// </summary>
    internal struct PossibleMatch
    {
        /// <summary>
        /// The text that was searched.
        /// </summary>
        public string? Text;

        /// <summary>
        /// The position from which the text was searched.
        /// </summary>
        public int Start;

        /// <summary>
        /// The last position of the text.
        /// </summary>
        public int End;

        /// <summary>
        /// The position of the possible match, or <see cref="int.MaxValue"/> if there is none.
        /// </summary>
        public int Index;

        /// <summary>
        /// The position from which the opening characters of the other parsers were searched.
        /// </summary>
        public int OtherStart;

        /// <summary>
        /// The position of the first opening character of the other parsers, or <see cref="int.MaxValue"/> if there is none.
        /// </summary>
        public int OtherIndex;
    }
}
