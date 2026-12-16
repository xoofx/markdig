// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using Markdig.Helpers;

namespace Markdig.Syntax;

/// <summary>
/// Groups <see cref="LinkReferenceDefinition"/> objects, either in a document-wide registry or at their source location.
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
            Links.TryAdd(label, link);
        }
    }

    /// <summary>
    /// Attempts to get.
    /// </summary>
    public bool TryGet(string label, [NotNullWhen(true)] out LinkReferenceDefinition? link)
    {
        return Links.TryGetValue(label, out link);
    }
}
