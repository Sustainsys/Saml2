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
        List<Error> errors =
            [
                new(ErrorReason.ConversionFailed, null, null, "foo"),
                new(ErrorReason.EmptyElement, null, null, "bar")
            ];

        object data = new();

        var subject = new ReadError<object>(data, errors, default!);

        subject.Errors[0].Ignore = true;

        var actual = subject.ReValidate();

        actual.EnsureFailure();

        subject.Errors[1].Ignore = true;

        actual = subject.ReValidate();

        actual.EnsureSuccess()
            .Should().BeSameAs(data);
    }
}
