// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license. 
// See the license.txt file in the project root for more information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Markdig.Helpers;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Markdig.Renderers;

/// <summary>
/// Base class for a <see cref="IMarkdownRenderer"/>.
/// </summary>
/// <seealso cref="IMarkdownRenderer" />
public abstract class RendererBase : IMarkdownRenderer
{
    private const int SubTableCount = 32;

    private readonly struct RendererEntry
    {
        public readonly IntPtr Key;
        public readonly IMarkdownObjectRenderer? Renderer;

        public RendererEntry(IntPtr key, IMarkdownObjectRenderer? renderer)
        {
            Key = key;
            Renderer = renderer;
        }
    }

    private readonly RendererEntry[][] _renderersPerType;

    internal int _childrenDepth = 0;
    private int _maximumNestingDepth = ThrowHelper.DefaultDepthLimit;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IntPtr GetKeyForType(MarkdownObject obj) => Type.GetTypeHandle(obj).Value;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int SubTableIndex(IntPtr key) => (int)((((ulong)key) / 64) & (SubTableCount - 1));

    /// <summary>
    /// Initializes a new instance of the <see cref="RendererBase"/> class.
    /// </summary>
    protected RendererBase()
    {
        var entries = _renderersPerType = new RendererEntry[SubTableCount][];
        for (int i = 0; i < entries.Length; i++)
        {
            entries[i] ??= [];
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private IMarkdownObjectRenderer? GetRendererInstance(MarkdownObject obj)
    {
        Type objectType = obj.GetType();
        IMarkdownObjectRenderer? renderer = null;

        foreach (var potentialRenderer in ObjectRenderers)
        {
            if (potentialRenderer.Accept(this, objectType))
            {
                renderer = potentialRenderer;
                break;
            }
        }

        IntPtr key = GetKeyForType(obj);

        ref RendererEntry[] entries = ref _renderersPerType[SubTableIndex(key)];
        Array.Resize(ref entries, entries.Length + 1);
        entries[entries.Length - 1] = new RendererEntry(key, renderer);

        return renderer;
    }

    /// <summary>
    /// Gets the object renderers.
    /// </summary>
    public ObjectRendererCollection ObjectRenderers { get; } = new();

    /// <summary>
    /// Performs the render operation.
    /// </summary>
    public abstract object Render(MarkdownObject markdownObject);

    /// <summary>
    /// Gets or sets the is first in container.
    /// </summary>
    public bool IsFirstInContainer { get; private set; }

    private int _blockIndex;

    // Lets a block renderer look at the siblings of its block without a linear search per block: the index of
    // the block in its parent, or -1 when the parent is not writing it with its other children.
    internal int GetSiblingIndex(Block block)
    {
        var parent = block.Parent;
        int index = _blockIndex;
        return parent is not null && (uint)index < (uint)parent.Count && ReferenceEquals(parent[index], block) ? index : -1;
    }

    /// <summary>
    /// Gets or sets the is last in container.
    /// </summary>
    public bool IsLastInContainer { get; internal set; }

    /// <summary>
    /// Gets or sets the maximum nesting depth allowed while rendering Markdown objects.
    /// </summary>
    /// <remarks>The default value is 128. Raising this value allows deeper documents but can increase rendering stack usage.</remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is less than or equal to zero.</exception>
    public int MaximumNestingDepth
    {
        get => _maximumNestingDepth;
        set
        {
            if (value <= 0) ThrowHelper.ArgumentOutOfRangeException("The maximum nesting depth must be greater than zero.", nameof(value));

            _maximumNestingDepth = value;
        }
    }

    /// <summary>
    /// Occurs before writing an object.
    /// </summary>
    public event Action<IMarkdownRenderer, MarkdownObject>? ObjectWriteBefore;

    /// <summary>
    /// Occurs after writing an object.
    /// </summary>
    public event Action<IMarkdownRenderer, MarkdownObject>? ObjectWriteAfter;

    /// <summary>
    /// Writes the children of the specified <see cref="ContainerBlock"/>.
    /// </summary>
    /// <param name="containerBlock">The container block.</param>
    public void WriteChildren(ContainerBlock containerBlock)
    {
        if (containerBlock is null)
        {
            return;
        }

        ThrowHelper.CheckDepthLimit(_childrenDepth++, MaximumNestingDepth);

        bool saveIsFirstInContainer = IsFirstInContainer;
        bool saveIsLastInContainer = IsLastInContainer;

        int saveBlockIndex = _blockIndex;
        for (int i = 0; i < containerBlock.Count; i++)
        {
            _blockIndex = i;
            IsFirstInContainer = i == 0;
            IsLastInContainer = i + 1 == containerBlock.Count;
            Write(containerBlock[i]);
        }

        _blockIndex = saveBlockIndex;
        IsFirstInContainer = saveIsFirstInContainer;
        IsLastInContainer = saveIsLastInContainer;

        _childrenDepth--;
    }

    /// <summary>
    /// Writes the children of the specified <see cref="ContainerInline"/>.
    /// </summary>
    /// <param name="containerInline">The container inline.</param>
    public void WriteChildren(ContainerInline containerInline)
    {
        if (containerInline is null)
        {
            return;
        }

        ThrowHelper.CheckDepthLimit(_childrenDepth++, MaximumNestingDepth);

        bool saveIsFirstInContainer = IsFirstInContainer;
        bool saveIsLastInContainer = IsLastInContainer;

        bool isFirst = true;
        var inline = containerInline.FirstChild;
        while (inline != null)
        {
            IsFirstInContainer = isFirst;
            IsLastInContainer = inline.NextSibling is null;

            Write(inline);
            inline = inline.NextSibling;

            isFirst = false;
        }

        IsFirstInContainer = saveIsFirstInContainer;
        IsLastInContainer = saveIsLastInContainer;

        _childrenDepth--;
    }

    /// <summary>
    /// Writes the specified Markdown object.
    /// </summary>
    /// <param name="obj">The Markdown object to write to this renderer.</param>
    public void Write(MarkdownObject obj)
    {
        if (obj is null)
        {
            return;
        }

        // Calls before writing an object
        ObjectWriteBefore?.Invoke(this, obj);

        IMarkdownObjectRenderer? renderer = null;
        IntPtr key = GetKeyForType(obj);

#if NETFRAMEWORK || NETSTANDARD
        RendererEntry[] renderers = _renderersPerType[SubTableIndex(key)];
#else
        RendererEntry[] renderers = Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_renderersPerType), SubTableIndex(key));
#endif

        foreach (RendererEntry entry in renderers)
        {
            if (key == entry.Key)
            {
                renderer = entry.Renderer;
                goto Render;
            }
        }

        renderer = GetRendererInstance(obj);

    Render:
        if (renderer is not null)
        {
            renderer.Write(this, obj);
        }
        else if (obj.IsContainerInline)
        {
            WriteChildren(Unsafe.As<ContainerInline>(obj));
        }
        else if (obj.IsContainerBlock)
        {
            WriteChildren(Unsafe.As<ContainerBlock>(obj));
        }

        // Calls after writing an object
        ObjectWriteAfter?.Invoke(this, obj);
    }
}
