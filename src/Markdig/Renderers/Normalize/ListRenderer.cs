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
        if (listBlock.IsOrdered)
        {
            int index = 0;
            if (listBlock.OrderedStart != null)
            {
                switch (listBlock.BulletType)
                {
                    case '1':
                        int.TryParse(listBlock.OrderedStart, out index);
                        break;
                }
            }
            for (var i = 0; i < listBlock.Count; i++)
            {
                var item = listBlock[i];
                var listItem = (ListItemBlock) item;
                renderer.EnsureLine();
                var marker = FormatMarker(listBlock.BulletType, listItem.Order, index);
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
                switch (listBlock.BulletType)
                {
                    case '1':
                        index++;
                        break;
                }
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

        renderer.FinishBlock(true);
    }

    private static string FormatMarker(char bulletType, int order, int index)
    {
        if (bulletType is 'a' or 'A' && order is >= 1 and <= 26)
        {
            return ((char)(bulletType + order - 1)).ToString();
        }

        if (bulletType is 'i' or 'I' && order > 0)
        {
            // ListExtras recognizes only I, V and X, so 40 must be XXXX, not XL.
            var roman = new string('X', order / 10) + RomanUnits[order % 10];
            return bulletType == 'i' ? roman.ToLowerInvariant() : roman;
        }

        return index.ToString(CultureInfo.InvariantCulture);
    }

    private static readonly string[] RomanUnits = ["", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX"];
}
