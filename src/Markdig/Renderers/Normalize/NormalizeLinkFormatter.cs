// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using System.Text;

using Markdig.Helpers;
using Markdig.Syntax;

namespace Markdig.Renderers.Normalize;

/// <summary>
/// Formats the destination and the title of links and link reference definitions so that they parse back to the
/// same values.
/// </summary>
internal static class NormalizeLinkFormatter
{
    // Same limit as LinkHelper.TryParseUrl for a destination without angle brackets
    private const int MaxDestinationParenthesesNesting = 32;

    /// <summary>
    /// Formats a link destination. An empty destination is written as <c>&lt;&gt;</c> when
    /// <paramref name="emptyWithAngleBrackets"/> is <c>true</c>, as required after a title or in a definition.
    /// </summary>
    public static string FormatDestination(string url, bool emptyWithAngleBrackets, bool escapeTablePipes, bool escapeEntities = true)
    {
        if (url.Length == 0)
        {
            return emptyWithAngleBrackets ? "<>" : string.Empty;
        }

        // A destination without angle brackets can't start with <, nor contain spaces or control characters, and its
        // parentheses must be balanced and nested at most 32 levels, otherwise they are escaped.
        bool useAngleBrackets = url[0] == '<';
        bool escapeParentheses = false;
        int depth = 0;
        foreach (var c in url)
        {
            if (c <= ' ' || c == '\x7F')
            {
                useAngleBrackets = true;
            }
            else if (c == '(')
            {
                depth++;
                escapeParentheses |= depth > MaxDestinationParenthesesNesting;
            }
            else if (c == ')')
            {
                depth--;
                escapeParentheses |= depth < 0;
            }
        }
        escapeParentheses |= depth != 0;

        var builder = new StringBuilder(url.Length + 2);
        if (useAngleBrackets)
        {
            builder.Append('<');
        }

        for (int i = 0; i < url.Length; i++)
        {
            char c = url[i];
            switch (c)
            {
                case '\\':
                case '<' when useAngleBrackets:
                case '>' when useAngleBrackets:
                case '(' when escapeParentheses && !useAngleBrackets:
                case ')' when escapeParentheses && !useAngleBrackets:
                    builder.Append('\\').Append(c);
                    break;
                // A line ending can't be written in a destination, only as an entity
                case '\n':
                    builder.Append("&#10;");
                    break;
                case '\r':
                    builder.Append("&#13;");
                    break;
                default:
                    AppendCharacter(builder, url, i, escapeTablePipes, escapeEntities);
                    break;
            }
        }

        if (useAngleBrackets)
        {
            builder.Append('>');
        }

        return builder.ToString();
    }

    /// <summary>
    /// Restore the spelling used for matching, including doubled backslashes and escaped brackets.
    /// </summary>
    public static string? FormatLabel(MarkdownObject node, string? label) =>
        (LinkHelper.GetLabelKey(node, label) ?? label)?.Replace("[", "\\[").Replace("]", "\\]");

    /// <summary>
    /// Formats a link title enclosed in double quotes.
    /// </summary>
    public static string FormatTitle(string title, bool escapeTablePipes, bool escapeEntities = true)
    {
        var builder = new StringBuilder(title.Length + 2);
        builder.Append('"');
        for (int i = 0; i < title.Length; i++)
        {
            char c = title[i];
            if (c is '\\' or '"')
            {
                builder.Append('\\').Append(c);
            }
            else
            {
                AppendCharacter(builder, title, i, escapeTablePipes, escapeEntities);
            }
        }
        builder.Append('"');
        return builder.ToString();
    }

    /// <summary>
    /// Appends the character at <paramref name="index"/>, written as <c>&amp;amp;</c> when it is a <c>&amp;</c> that
    /// would start an entity and <paramref name="escapeEntities"/> is set, and as <c>\|</c> for a pipe when
    /// <paramref name="escapeTablePipes"/> is set.
    /// </summary>
    internal static void AppendCharacter(StringBuilder builder, string text, int index, bool escapeTablePipes, bool escapeEntities = true)
    {
        char c = text[index];
        if (c == '|' && escapeTablePipes)
        {
            builder.Append("\\|");
        }
        else if (c == '&' && escapeEntities && HtmlHelper.ScanEntity(new StringSlice(text, index, text.Length - 1), out _, out _, out _) > 0)
        {
            // A literal & that starts an entity would be decoded when parsed again
            builder.Append("&amp;");
        }
        else
        {
            builder.Append(c);
        }
    }
}
