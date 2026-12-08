// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

using Markdig.Helpers;
using Markdig.Renderers;
using Markdig.Renderers.Roundtrip;

namespace Markdig.Extensions.Yaml;

/// <summary>
/// Represents the YamlFrontMatterRoundtripRenderer type.
/// </summary>
public class YamlFrontMatterRoundtripRenderer : MarkdownObjectRenderer<RoundtripRenderer, YamlFrontMatterBlock>
{
    private readonly CodeBlockRenderer _codeBlockRenderer;

    /// <summary>
    /// Initializes a new instance of the YamlFrontMatterRoundtripRenderer class.
    /// </summary>
    public YamlFrontMatterRoundtripRenderer()
    {
        _codeBlockRenderer = new CodeBlockRenderer();
    }

    /// <summary>
    /// Writes the object to the specified renderer.
    /// </summary>
    protected override void Write(RoundtripRenderer renderer, YamlFrontMatterBlock obj)
    {
        renderer.RenderLinesBefore(obj);
        renderer.Write(obj.TriviaBefore);
        renderer.Write(obj.FenceChar, 3);
        renderer.Write(obj.TriviaAfterOpeningFence);
        renderer.WriteLine(obj.OpeningNewLine == NewLine.None ? NewLine.LineFeed : obj.OpeningNewLine);
        _codeBlockRenderer.WriteLeafRawLines(renderer, obj);
        renderer.Write(obj.ClosingFenceChar == '\0' ? obj.FenceChar : obj.ClosingFenceChar, 3);
        renderer.Write(obj.TriviaAfter);
        renderer.WriteLine(obj.NewLine);
        renderer.RenderLinesAfter(obj);
    }
}
