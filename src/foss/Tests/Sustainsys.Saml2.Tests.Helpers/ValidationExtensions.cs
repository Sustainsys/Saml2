// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using FluentAssertions.Execution;
using Sustainsys.Saml2.Validation;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace Sustainsys.Saml2.Tests.Helpers;

public static class ValidationExtensions
{
    extension<T>(ValidationResult<T> result)
    {
        public Valid<T> EnsureValid() =>
            result switch
            {
                Valid<T> v => v,
                InValid<T> iv => throw new AssertionFailedException(iv.Message)
            };

        public InValid<T> EnsureInvalid() =>
            result switch
            {
                InValid<T> iv => iv,
                Valid<T> => throw new AssertionFailedException("Expected Invalid<T>")
            };
    }
}
