// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

namespace Sustainsys.Saml2.Metadata;
/// <summary>
/// Options for metadata loading
/// </summary>
public class MetadataOptions
{
    /// <summary>
    /// Max number of node levels (elements and text) the reader accepts.
    /// Default is 32.
    /// </summary>
    public int MaxXmlDepth { get; set; } = 32;
}