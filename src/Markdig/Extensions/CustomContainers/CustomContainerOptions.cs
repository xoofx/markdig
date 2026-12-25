// Copyright (c) Alexandre Mutel. All rights reserved.
// This file is licensed under the BSD-Clause 2 license.
// See the license.txt file in the project root for more information.

namespace Markdig.Extensions.CustomContainers;

/// <summary>
/// Options for the <see cref="CustomContainerExtension"/>.
/// </summary>
public class CustomContainerOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether the arguments of a block container (e.g. `b c` in `::: a b c`) are rendered as additional CSS classes. Default is <c>true</c>.
    /// </summary>
    public bool RenderArgumentsAsClasses { get; set; } = true;
}
