// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Extensions.TaskLists;

/// <summary>
/// The inline parser for SmartyPants.
/// </summary>
public class TaskListInlineParser : InlineParser
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TaskListInlineParser"/> class.
    /// </summary>
    public TaskListInlineParser()
    {
        OpeningCharacters = ['['];
        ListClass = "contains-task-list";
        ListItemClass = "task-list-item";
    }

    /// <summary>
    /// Gets or sets the list class used for a task list.
    /// </summary>
    public string ListClass { get; set; }

    /// <summary>
    /// Gets or sets the list item class used for a task list.
    /// </summary>
    public string ListItemClass { get; set; }

    /// <summary>
    /// Attempts to match the parser at the current position.
    /// </summary>
    public override bool Match(InlineProcessor processor, ref StringSlice slice)
    {
        // A tasklist is either
        // [ ]
        // or [x] or [X]
        // at the start of the first paragraph of a list item, followed by a white space

        var block = processor.Block!;
        if (block.Parent is not ListItemBlock listItemBlock ||
            listItemBlock[0] != block ||
            block is not (ParagraphBlock or HeadingBlock { IsSetext: true }) ||
            !IsAtStart(processor.Root!))
        {
            return false;
        }

        var startingPosition = slice.Start;
        var c = slice.NextChar();
        if (!c.IsSpace() && c != 'x' && c != 'X')
        {
            return false;
        }
        if (slice.NextChar() != ']')
        {
            return false;
        }
        // Skip last ]
        var next = slice.NextChar();
        if (slice.IsEmpty)
        {
            // The paragraph trims trailing spaces and tabs, but the single-line slice retains its source.
            if (!c.IsSpace() && !slice.PeekCharExtra(0).IsSpaceOrTab() && processor.Document.ContainsLinkReferenceDefinition("x"))
            {
                return false;
            }
        }
        else if (!next.IsWhitespace())
        {
            return false;
        }

        // Create the TaskList
        var taskItem = new TaskList()
        {
            Span = { Start = processor.GetSourcePosition(startingPosition, out int line, out int column) },
            Line = line,
            Column = column,
            Checked = !c.IsSpace()
        };
        taskItem.Span.End = taskItem.Span.Start + 2;
        processor.Inline = taskItem;

        // Add proper class for task list
        if (!string.IsNullOrEmpty(ListItemClass))
        {
            listItemBlock.GetAttributes().AddClass(ListItemClass);
        }

        var listBlock = (ListBlock) listItemBlock.Parent!;
        if (!string.IsNullOrEmpty(ListClass))
        {
            listBlock.GetAttributes().AddClass(ListClass);
        }

        return true;
    }

    // When tracking trivia, the white space after the list marker is a literal of the paragraph
    private static bool IsAtStart(ContainerInline root) =>
        root.FirstChild is null ||
        (root.FirstChild is LiteralInline { NextSibling: null } literal && literal.Content.IsEmptyOrWhitespace());
}
