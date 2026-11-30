// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Tests.Helpers;
using Sustainsys.Saml2.Xml;
using System.Runtime.CompilerServices;
using System.Xml;

namespace Sustainsys.Saml2.Tests.Serialization;

public partial class SamlXmlReaderTests
{
    private static XmlElement GetXmlElement([CallerMemberName] string? fileName = null)
        => TestData.GetXmlDocument<SamlXmlReaderTests>(fileName)?.DocumentElement
        ?? throw new InvalidOperationException($"Missing file {fileName}");
}