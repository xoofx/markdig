// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Markdig.Helpers;

namespace Markdig.Syntax;

/// <summary>
/// Contains all the <see cref="LinkReferenceDefinition"/> found in a document.
/// </summary>
/// <seealso cref="ContainerBlock" />
public class LinkReferenceDefinitionGroup : ContainerBlock
{
#if NETFRAMEWORK
    private static readonly StringComparer _unicodeIgnoreCaseComparer = StringComparer.InvariantCultureIgnoreCase;
#else
    private static readonly StringComparer _unicodeIgnoreCaseComparer = CultureInfo.InvariantCulture.CompareInfo.GetStringComparer(CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);
#endif

    /// <summary>
    /// Initializes a new instance of the <see cref="LinkReferenceDefinitionGroup"/> class.
    /// </summary>
    public LinkReferenceDefinitionGroup() : base(null)
    {
        Links = new Dictionary<string, LinkReferenceDefinition>(_unicodeIgnoreCaseComparer);
    }

    /// <summary>
    /// Gets an association between a label and the corresponding <see cref="LinkReferenceDefinition"/>
    /// </summary>
    public Dictionary<string, LinkReferenceDefinition> Links { get; }

    // Distinct spellings such as [a\b] and [a\\b] can share a public label.
    private Dictionary<string, LinkReferenceDefinition>? _otherSpellings;

    /// <summary>
    /// Performs the set operation.
    /// </summary>
    public void Set(string label, LinkReferenceDefinition link)
    {
        if (link is null) ThrowHelper.ArgumentNullException(nameof(link));
        // A new definition has no parent yet: the linear search of the children, which would make many definitions
        // quadratic, is only for a definition already attached to a block.
        if (link.Parent is null || (!ReferenceEquals(link.Parent, this) && !Contains(link)))
        {
            Add(link);
            if (!Links.TryAdd(label, link) && label.IndexOf('\\') >= 0)
            {
                _otherSpellings ??= new Dictionary<string, LinkReferenceDefinition>(Links.Comparer);
                _otherSpellings.TryAdd(LinkHelper.GetLabelKey(link, label) ?? label, link);
            }
        }
    }

    internal bool TryGetParsed(string label, string? labelKey, [NotNullWhen(true)] out LinkReferenceDefinition? link)
    {
        if (!Links.TryGetValue(label, out link))
        {
            return false;
        }

        // Implicit references (e.g. headings) are registered by text, not Markdown label syntax.
        if (link.Label is null || label.IndexOf('\\') < 0 ||
            Links.Comparer.Equals(LinkHelper.GetLabelKey(link, link.Label) ?? link.Label, labelKey ?? label))
        {
            return true;
        }

        link = null;
        return _otherSpellings is not null && _otherSpellings.TryGetValue(labelKey ?? label, out link);
    }

    /// <summary>
    /// Attempts to get.
    /// </summary>
    public bool TryGet(string label, [NotNullWhen(true)] out LinkReferenceDefinition? link)
    {
        return Links.TryGetValue(label, out link);
    }
}
