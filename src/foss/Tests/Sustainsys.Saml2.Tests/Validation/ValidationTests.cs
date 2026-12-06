// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Tests.Helpers;
using Sustainsys.Saml2.Validation;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Sustainsys.Saml2.Tests.Validation;

public class ValidationTests
{
    private class MyClass
    {
        public required object Property { get; set; }
    }

    private static ValidationResult<MyClass> CreateSubject(out MyClass data)
    {
        data = new()
        {
            Property = new()
        };
        object pars = new();
        NoOpValidator<MyClass> validator = new();

        return data.Validate([validator], pars);
    }

    [Fact]
    public void Validate_RequiresAtLeastOneValidator()
    {
        MyClass data = new()
        {
            Property = new()
        };

        IValidator<object, object>[] empty = [];

        data.Invoking(d => d.Validate(empty, new()))
            .Should().Throw<ArgumentException>()
            .WithParameterName("validators");            
    }

    [Fact]
    public void TryCreate_Success()
    {
        var subject = CreateSubject(out var data);
        var valid = subject.EnsureValid();
       
        valid.Value.Should().BeSameAs(data);
        MyClass implicitConvert = valid;
        implicitConvert.Should().BeSameAs(data);
    }

    [Fact]
    public void Validate_Failure()
    {
        MyClass data = new()
        {
            Property = new()
        };
        
        object pars = new();

        ValidationError error = new()
        {
            Data = data,
            Error = ValidationErrorCode.MissingRelayState,
            Message = "ABC123"
        };

        NoOpValidator<MyClass> validator = new(error);

        var actual = data.Validate([validator], pars);

        actual.EnsureInvalid()
            .Message.Should().Match("*MissingRelayState*ABC123");
    }

    [Fact]
    public void GetValidated()
    {
        var subject = CreateSubject(out var data);
        var valid = subject.EnsureValid();

        var validatedProperty = valid.GetValid(c => c.Property);

        validatedProperty.Value.Should().BeSameAs(data.Property);
    }
}