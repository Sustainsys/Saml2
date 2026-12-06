// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Tests.Helpers;
using Sustainsys.Saml2.Xml;
using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;

namespace Sustainsys.Saml2.Tests.Xml;

public class ReadResultTests
{
    [Fact]
    public void IgnoreSupressedError()
    {
        XmlDocument xmlDocument = new();
        xmlDocument.LoadXml("<xml xmlns=\"urn:bar\"/>");

        var source = XmlHelpers.GetXmlTraverser(xmlDocument.DocumentElement!);

        source.EnsureName("something", "https://sustainsys.com");

        source.MoveNext(true);

        object data = new();

        var subject = ReadResult<object>.Create(data, source)
            .EnsureFailure();

        subject.Errors[0].Ignore = true;

        var actual = subject.TryGetSuccess();

        actual.EnsureFailure();

        subject.Errors[1].Ignore = true;

        actual = subject.TryGetSuccess();

        actual.EnsureSuccess()
            .Should().BeSameAs(data);
    }
}