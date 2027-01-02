// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using System.Diagnostics.CodeAnalysis;

using Markdig.Helpers;

namespace Markdig.Syntax;

/// <summary>
/// Extension methods for accessing <see cref="LinkReferenceDefinition"/> attached at the document level.
/// </summary>
public static class LinkReferenceDefinitionExtensions
{
    private static readonly object DocumentKey = typeof(LinkReferenceDefinitionGroup);

    /// <summary>
    /// Performs the contains link reference definition operation.
    /// </summary>
    public static bool ContainsLinkReferenceDefinition(this MarkdownDocument document, string label)
    {
        if (label is null) ThrowHelper.ArgumentNullException_label();
        var references = document.GetData(DocumentKey) as LinkReferenceDefinitionGroup;
        if (references is null)
        {
            return false;
        }
        return references.Links.ContainsKey(label);
    }

    /// <summary>
    /// Sets link reference definition.
    /// </summary>
    public static void SetLinkReferenceDefinition(this MarkdownDocument document, string label, LinkReferenceDefinition linkReferenceDefinition, bool addGroup)
    {
        if (label is null) ThrowHelper.ArgumentNullException_label();
        var references = document.GetLinkReferenceDefinitions(addGroup);
        references.Set(label, linkReferenceDefinition);
    }

    /// <summary>
    /// Attempts to get link reference definition.
    /// </summary>
    public static bool TryGetLinkReferenceDefinition(this MarkdownDocument document, string label, [NotNullWhen(true)] out LinkReferenceDefinition? linkReferenceDefinition)
    {
        if (label is null) ThrowHelper.ArgumentNullException_label();
        linkReferenceDefinition = null;
        var references = document.GetData(DocumentKey) as LinkReferenceDefinitionGroup;
        if (references is null)
        {
            return false;
        }
        return references.TryGet(label, out linkReferenceDefinition);
    }

    /// <summary>
    /// Gets the document-wide registry of link reference definitions.
    /// </summary>
    /// <remarks>
    /// Parsed definitions belong to their source containers, not to the registry in the syntax tree.
    /// The registry also includes definitions supplied by extensions. The <paramref name="addGroup"/>
    /// flag only applies when creating the registry.
    /// </remarks>
    public static LinkReferenceDefinitionGroup GetLinkReferenceDefinitions(this MarkdownDocument document, bool addGroup)
    {
        var references = document.GetData(DocumentKey) as LinkReferenceDefinitionGroup;
        if (references is null)
        {
            references = new LinkReferenceDefinitionGroup();
            document.SetData(DocumentKey, references);
            if (addGroup)
            {
                document.Add(references);
            }
        }
        return references;
    }

    /// <summary>
    /// Gets the link reference definitions of the document if any, without creating them.
    /// </summary>
    internal static LinkReferenceDefinitionGroup? GetLinkReferenceDefinitionGroupOrNull(this MarkdownDocument document)
    {
        return document.GetData(DocumentKey) as LinkReferenceDefinitionGroup;
    }
}

/// <summary>
/// Bounds the total size added by expanding definitions, as in cmark:
/// at most the document size, and always at least 100,000 characters.
/// Past the budget a definition is no longer resolved and stays as text.
/// </summary>
internal static class ReferenceExpansionBudget
{
    internal static void Initialize(MarkdownDocument document, int documentSize)
    {
        document.RemainingReferenceExpansion = Math.Max(documentSize, 100_000);
    }

    internal static bool TryCharge(MarkdownDocument document, int size)
    {
        if (size <= 0 || document.RemainingReferenceExpansion < 0)
        {
            return true;
        }

        if (size > document.RemainingReferenceExpansion)
        {
            return false;
        }

        document.RemainingReferenceExpansion -= size;
        return true;
    }
}
