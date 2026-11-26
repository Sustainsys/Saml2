// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Xml;
using System;
using System.Collections.Generic;
using System.Text;

namespace Sustainsys.Saml2.Tests.Helpers;

public static class ReadResultExtensions
{
    extension<T> (ReadResult<T> result)
    {
        public T EnsureSuccess() =>
            result switch
            {
                T t => t,
                _ => throw new InvalidOperationException("result is not success"),
            };
    }
}
