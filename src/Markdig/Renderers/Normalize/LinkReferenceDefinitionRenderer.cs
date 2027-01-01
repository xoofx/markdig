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
        renderer.Write(NormalizeLinkFormatter.FormatLabel(linkDef, linkDef.Label));
        renderer.Write("]: ");

        // A definition requires a destination, so an empty one is written as <>
        // Its url and title keep their entities until a link uses them, so the & of an entity is not escaped again
        renderer.Write(NormalizeLinkFormatter.FormatDestination(linkDef.Url ?? string.Empty, emptyWithAngleBrackets: true, escapeTablePipes: false, escapeEntities: false));

        if (linkDef.Title != null)
        {
            renderer.Write(' ').Write(NormalizeLinkFormatter.FormatTitle(linkDef.Title, escapeTablePipes: false, escapeEntities: false));
        }
        // Consecutive definitions stay on consecutive lines. A blank line separates the last one from
        // the next block, which could otherwise become its title, except directly in a tight list
        // item: a blank line there would make the list loose.
        var parent = linkDef.Parent;
        int index = renderer.GetSiblingIndex(linkDef);
        bool beforeDefinition = index >= 0 && index + 1 < parent!.Count && parent[index + 1] is LinkReferenceDefinition;
        bool tightItem = renderer.CompactParagraph && parent is ListItemBlock;
        renderer.FinishBlock(!beforeDefinition && !tightItem);
    }
}
