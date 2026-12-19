// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using System.Globalization;
using Markdig.Syntax;

namespace Markdig.Renderers.Normalize;

/// <summary>
/// A Normalize renderer for a <see cref="ListBlock"/>.
/// </summary>
/// <seealso cref="NormalizeObjectRenderer{ListBlock}" />
public class ListRenderer : NormalizeObjectRenderer<ListBlock>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(NormalizeRenderer renderer, ListBlock listBlock)
    {
        renderer.EnsureLine();
        var compact = renderer.CompactParagraph;
        renderer.CompactParagraph = !listBlock.IsLoose;
        // The block index is the index of this list only when its parent writes it with its other children.
        var parent = listBlock.Parent;
        int blockIndex = renderer.BlockIndex;
        bool hasSiblings = parent is not null && (uint)blockIndex < (uint)parent.Count && ReferenceEquals(parent[blockIndex], listBlock);
        if (listBlock.IsOrdered)
        {
            int.TryParse(listBlock.OrderedStart, out int start);
            // After a non-Roman list, ListExtras reads a single I, V or X as a letter.
            bool afterNonRomanList = listBlock.BulletType is 'i' or 'I' && hasSiblings && blockIndex > 0 &&
                parent![blockIndex - 1] is ListBlock { BulletType: not ('i' or 'I') };
            for (var i = 0; i < listBlock.Count; i++)
            {
                var item = listBlock[i];
                var listItem = (ListItemBlock) item;
                renderer.EnsureLine();
                var marker = FormatMarker(listBlock.BulletType, start + i, listItem.Order, i == 0 && afterNonRomanList);
                renderer.PushHangingIndent($"{marker}{listBlock.OrderedDelimiter} ");
                if (listItem.Count == 0)
                {
                    renderer.Write(""); // trigger writing of indent
                }
                else
                {
                    renderer.WriteChildren(listItem);
                }
                renderer.PopIndent();
                if (i + 1 < listBlock.Count && listBlock.IsLoose)
                {
                    renderer.EnsureLine();
                    renderer.WriteLine();
                }
            }
        }
        else
        {
            for (var i = 0; i < listBlock.Count; i++)
            {
                var item = listBlock[i];
                var listItem = (ListItemBlock) item;
                renderer.EnsureLine();
                renderer.PushHangingIndent($"{renderer.Options.ListItemCharacter ?? listBlock.BulletType} ");
                if (listItem.Count == 0)
                {
                    renderer.Write(""); // trigger writing of indent
                }
                else
                {
                    renderer.WriteChildren(listItem);
                }
                renderer.PopIndent();
                if (i + 1 < listBlock.Count && listBlock.IsLoose)
                {
                    renderer.EnsureLine();
                    renderer.WriteLine();
                }
            }
        }
        renderer.CompactParagraph = compact;

        // A blank line between nested lists would make the containing list loose.
        bool betweenNestedLists = compact && hasSiblings && parent is ListItemBlock &&
            blockIndex + 1 < parent.Count && parent[blockIndex + 1] is ListBlock;
        renderer.FinishBlock(!betweenNestedLists);
    }

    private static string FormatMarker(char bulletType, int index, int order, bool requireMultipleLetters)
    {
        if (bulletType is 'a' or 'A')
        {
            // ListExtras accepts only a single letter. Keep the parsed marker past Z.
            int letter = index is >= 1 and <= 26 ? index : order;
            return letter is >= 1 and <= 26 ? ((char)(bulletType + letter - 1)).ToString() : bulletType.ToString();
        }

        if (bulletType is 'i' or 'I')
        {
            // After XXXIX a conventional numeral needs L. Keep the parsed value
            // instead of generating unbounded runs of X for long lists of short items.
            int value = index is >= 1 and <= 39 ? index : order;
            if (value <= 0)
            {
                return bulletType.ToString();
            }

            var roman = value switch
            {
                5 when requireMultipleLetters => "IIIII",
                10 when requireMultipleLetters => "VV",
                _ => new string('X', value / 10) + RomanUnits[value % 10],
            };
            return bulletType == 'i' ? roman.ToLowerInvariant() : roman;
        }

        return bulletType == '1' ? index.ToString(CultureInfo.InvariantCulture) : "0";
    }

    private static readonly string[] RomanUnits = ["", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX"];
}
