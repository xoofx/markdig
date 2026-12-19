// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Syntax;

namespace Markdig.Renderers.Normalize;

/// <summary>
/// Represents the LinkReferenceDefinitionRenderer type.
/// </summary>
public class LinkReferenceDefinitionRenderer : NormalizeObjectRenderer<LinkReferenceDefinition>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(NormalizeRenderer renderer, LinkReferenceDefinition linkDef)
    {
        renderer.EnsureLine();
        renderer.Write('[');            
        renderer.Write(linkDef.Label);
        renderer.Write("]: ");

        // A definition requires a destination, so an empty one is written as <>
        renderer.Write(NormalizeLinkFormatter.FormatDestination(linkDef.Url ?? string.Empty, emptyWithAngleBrackets: true, escapeTablePipes: false));

        if (linkDef.Title != null)
        {
            renderer.Write(' ').Write(NormalizeLinkFormatter.FormatTitle(linkDef.Title, escapeTablePipes: false));
        }
        // Only omit the blank line directly in a tight list item. In a nested quote,
        // for example, the next paragraph could otherwise become the definition's title.
        bool tightItem = renderer.CompactParagraph && linkDef.Parent is ListItemBlock;
        renderer.FinishBlock(linkDef.IsLastInRun && !tightItem);
    }
}
