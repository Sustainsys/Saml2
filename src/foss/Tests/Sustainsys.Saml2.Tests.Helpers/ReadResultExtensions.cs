// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using FluentAssertions;
using FluentAssertions.Execution;
using Sustainsys.Saml2.Xml;
using System;
using System.Collections.Generic;
using System.Text;

namespace Sustainsys.Saml2.Tests.Helpers;

public static class ReadResultExtensions
{
    extension<T>(ReadResult<T> result)
    {
        public T EnsureSuccess() =>
            result switch
            {
                ReadSuccess<T> s => s.Data,
                ReadError<T> e => throw new AssertionFailedException("Expected ReadResult<T> to be success, but found ReadError<T> " +
                    string.Join(", ", e.Errors.Select(err => err.Message))),
                _ => throw new InvalidOperationException()
            };

        public ReadError<T> EnsureFailure() =>
            result switch
            {
                ReadError<T> re => re,
                _ => throw new AssertionFailedException("Expected ReadResult<T> to be ReadError<T>, but found success.")
            };
    }

    extension<T>(ReadError<T> error)
    {
        public ReadError<T> WithErrors(params ErrorReason[] expected)
        {
            error.Errors.Select(e => e.Reason).Should().BeEquivalentTo(expected);
            return error;
        }

        public ReadError<T> WithLocalName(string localName)
        {
            error.Errors.Should().AllSatisfy(e => e.LocalName.Should().Be(localName));
            return error;
        }
    }
}