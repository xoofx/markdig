// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using Markdig.Renderers;
using Markdig.Renderers.Html;

namespace Markdig.Extensions.CustomContainers;

/// <summary>
/// A HTML renderer for a <see cref="CustomContainer"/>.
/// </summary>
/// <seealso cref="HtmlObjectRenderer{CustomContainer}" />
public class HtmlCustomContainerRenderer : HtmlObjectRenderer<CustomContainer>
{
    private static readonly char[] s_argumentSeparators = [' ', '\t'];

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="CustomContainer.Arguments"/> are rendered as additional CSS classes. Default is <c>false</c>.
    /// </summary>
    public bool RenderArgumentsAsClasses { get; set; }

    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(HtmlRenderer renderer, CustomContainer obj)
    {
        renderer.EnsureLine();
        if (renderer.EnableHtmlForBlock)
        {
            renderer.Write("<div").WriteAttributes(GetAttributesToRender(obj)).Write('>');
        }
        // We don't escape a CustomContainer
        renderer.WriteChildren(obj);
        if (renderer.EnableHtmlForBlock)
        {
            renderer.WriteLine("</div>");
        }
    }

    private HtmlAttributes? GetAttributesToRender(CustomContainer obj)
    {
        var attributes = obj.TryGetAttributes();
        if (!RenderArgumentsAsClasses || string.IsNullOrEmpty(obj.Arguments))
        {
            return attributes;
        }

        // Work on a copy, as rendering must not modify the document
        var attributesWithArguments = new HtmlAttributes();
        attributes?.CopyTo(attributesWithArguments, shared: false);
        var classes = attributesWithArguments.Classes ??= new List<string>();
        var seen = new HashSet<string>(classes, StringComparer.Ordinal);
        foreach (var argument in obj.Arguments!.Split(s_argumentSeparators, StringSplitOptions.RemoveEmptyEntries))
        {
            if (seen.Add(argument))
            {
                classes.Add(argument);
            }
        }
        return attributesWithArguments;
    }
}
