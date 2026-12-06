// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Validation;

namespace Sustainsys.Saml2.Tests.Helpers;

/// <summary>
/// A no operations (i.e. dummy) validator. Used to make test data available as
/// <see cref="Valid{TData}"/>
/// </summary>
/// <param name="error">Error to report</param>
/// <typeparam name="TData"></typeparam>
/// <typeparam name="TValidatorParams"></typeparam>
public class NoOpValidator<TData>(ValidationError? error = null) : IValidator<TData, object>
{
    public IEnumerable<ValidationError> Validate(TData data, object _) => 
        error == null ? [] : [error];
}

public static class NoOpValidatorExtensions
{
    public static Valid<TData> FakeValidate<TData>(this TData data)
    {
        var validator = new NoOpValidator<TData>();

        // The parameters is ignored, we just need an object to pass. Data will do.
        return data.Validate([validator], data!) switch
        {
            Valid<TData> v => v,
            InValid<TData> => throw new InvalidOperationException("Impossible!")
        };
    }
}