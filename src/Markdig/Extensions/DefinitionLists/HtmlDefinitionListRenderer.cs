// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;

namespace Markdig.Extensions.DefinitionLists;

/// <summary>
/// A HTML renderer for <see cref="DefinitionList"/>, <see cref="DefinitionItem"/> and <see cref="DefinitionTerm"/>.
/// </summary>
/// <seealso cref="HtmlObjectRenderer{DefinitionList}" />
public class HtmlDefinitionListRenderer : HtmlObjectRenderer<DefinitionList>
{
    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(HtmlRenderer renderer, DefinitionList list)
    {
        renderer.EnsureLine();
        if (renderer.EnableHtmlForBlock)
        {
            renderer.Write("<dl").WriteAttributes(list).WriteLine('>');
        }
        foreach (var item in list)
        {
            bool hasOpendd = false;
            var definitionItem = (DefinitionItem) item;
            int countdd = 0;
            bool lastWasSimpleParagraph = false;
            for (int i = 0; i < definitionItem.Count; i++)
            {
                var definitionTermOrContent = definitionItem[i];
                if (definitionTermOrContent is LinkReferenceDefinition)
                {
                    continue;
                }
                var definitionTerm = definitionTermOrContent as DefinitionTerm;
                if (definitionTerm != null)
                {
                    if (hasOpendd)
                    {
                        if (renderer.EnableHtmlForBlock)
                        {
                            if (!lastWasSimpleParagraph)
                            {
                                renderer.EnsureLine();
                            }
                            renderer.WriteLine("</dd>");
                        }
                        else
                        {
                            renderer.EnsureLine();
                        }
                        lastWasSimpleParagraph = false;
                        hasOpendd = false;
                        countdd = 0;
                    }
                    if (renderer.EnableHtmlForBlock)
                    {
                        renderer.Write("<dt").WriteAttributes(definitionTerm).Write('>');
                    }
                    renderer.WriteLeafInline(definitionTerm);
                    if (renderer.EnableHtmlForBlock)
                    {
                        renderer.WriteLine("</dt>");
                    }
                    else
                    {
                        renderer.EnsureLine();
                    }
                }
                else
                {
                    if (!hasOpendd)
                    {
                        if (renderer.EnableHtmlForBlock)
                        {
                            renderer.Write("<dd").WriteAttributes(definitionItem).Write('>');
                        }
                        countdd = 0;
                        hasOpendd = true;
                    }

                    var nextTerm = definitionItem.NextNonReferenceBlock(i);
                    bool isSimpleParagraph = (nextTerm is null || nextTerm is DefinitionItem) && countdd == 0 &&
                                             definitionTermOrContent is ParagraphBlock;

                    // Don't inherit the state of an enclosing tight list: only a simple definition omits <p>
                    var saveImplicitParagraph = renderer.ImplicitParagraph;
                    renderer.ImplicitParagraph = isSimpleParagraph;
                    if (isSimpleParagraph)
                    {
                        lastWasSimpleParagraph = true;
                    }
                    renderer.Write(definitionTermOrContent);
                    renderer.ImplicitParagraph = saveImplicitParagraph;
                    countdd++;
                }
            }
            if (hasOpendd)
            {
                if (renderer.EnableHtmlForBlock)
                {
                    if (!lastWasSimpleParagraph)
                    {
                        renderer.EnsureLine();
                    }
                    renderer.WriteLine("</dd>");
                }
                else
                {
                    renderer.EnsureLine();
                }
            }
        }
        renderer.EnsureLine();
        if (renderer.EnableHtmlForBlock)
        {
            renderer.WriteLine("</dl>");
        }
    }
}
