// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Sustainsys.Saml2.Saml;
using Sustainsys.Saml2.Validation;

namespace Sustainsys.Saml2.Tests.Validation;

public class AssertionValidatorTests
{
    private static AssertionValidator CreateSubject() =>
        new(new FakeTimeProvider(new(2025, 05, 28, 9, 34, 42, TimeSpan.Zero)));

    private static Assertion CreateAssertion() =>
        new()
        {
            TrustLevel = TrustLevel.TLS,
            Issuer = new()
            {
                Format = "urn:oasis:names:tc:SAML:2.0:nameid-format:entity",
                Value = "https://idp.example.com/Saml2"
            },
            AuthnStatement = new()
            {
                AuthnInstant = new(2025, 05, 28, 11, 14, 51),
                AuthnContext = new()
                {
                    AuthnContextClassRef = Constants.AuthnContextClasses.PasswordProtectedTransport
                }
            },
            Subject = new()
            {
                SubjectConfirmation = new()
                {
                    Method = "urn:oasis:names:tc:SAML:2.0:cm:bearer",
                    SubjectConfirmationData = new()
                    {
                        NotOnOrAfter = new(2025, 05, 28, 9, 39, 40),
                        Recipient = "https://sp.example.com/Saml2/Acs",
                        InResponseTo = "b123456"
                    }
                }
            },
            Conditions = new()
            {
                // Check with current time from TimeProvider
                NotBefore = new(2025, 05, 28, 9, 34, 42),
                NotOnOrAfter = new(2026, 05, 28, 9, 34, 41),
                AudienceRestrictions =
                {
                    new()
                    {
                        Audiences =
                        {
                            // At least one value should match validation params.
                            "https://other.value.example.com/Saml1.1",
                            "https://sp.example.com/Saml2",
                        }
                    }
                }
            },
        };

    private static AssertionValidationParameters CreateValidationParameters() =>
        new()
        {
            ValidIssuer = "https://idp.example.com/Saml2",
            ValidAudience = "https://sp.example.com/Saml2",
            ValidRecipient = "https://sp.example.com/Saml2/Acs",
            ValidInResponseTo = "b123456"
        };

    public static TheoryData<Action<Assertion>> Validate_MissingIsValid_Data =>
        new()
        {
            // The happy path that should just validate the default response
            // from the factory with the default parameters from the factory.
            {a => { } },

            // Removing non-required things should still pass validation.
            {a => {a.Conditions!.NotOnOrAfter = null!;}},
            {a => {a.Conditions!.NotBefore = null!;}},

            // Removing Issuer format is ok
            {a => {a.Issuer!.Format = null!;}},
            {a => {a.Subject!.SubjectConfirmation!.SubjectConfirmationData!.NotBefore = null!;}},
        };

    [Theory]
    [MemberData(nameof(Validate_MissingIsValid_Data))]
    public void Validate_MissingIsValid(Action<Assertion> destroy)
    {
        var subject = CreateSubject();
        var assertion = CreateAssertion();

        destroy(assertion);

        var parameters = CreateValidationParameters();

        subject.Validate(assertion, parameters)
            .Should().BeEmpty();
    }

    public static TheoryData<Action<Assertion>, (ValidationErrorCode Error, string Message)[]> Validate_MissingOrIncorrect_Data =>
        new()
        {
            {a => {a.Subject = null!;}, [(ValidationErrorCode.MissingSubject, "*subject*")]},
            {a => {a.Subject!.SubjectConfirmation = null!;}, [(ValidationErrorCode.MissingSubjectConfirmation, "*SubjectConfirmation*")]},
            {a => {a.Subject!.SubjectConfirmation!.Method = null!;}, [(ValidationErrorCode.MissingSubjectConfirmationMethod, "*SubjectConfirmation Method*")]},
            {a => {a.Subject!.SubjectConfirmation!.Method ="urn:Invalid";}, [(ValidationErrorCode.SubjectConfirmationMethodNotBearer, $"*Method*urn:Invalid*")]},
            {a => {a.Subject!.SubjectConfirmation!.SubjectConfirmationData = null!;}, [(ValidationErrorCode.MissingSubjectConfirmationData, "*SubjectConfirmationData*missing*")]},
            {a => {a.Subject!.SubjectConfirmation!.SubjectConfirmationData!.Recipient = null!;}, [(ValidationErrorCode.MissingSubjectConfirmationDataRecipient, "*Recipient missing*")]},
            {a => {a.Subject!.SubjectConfirmation!.SubjectConfirmationData!.Recipient ="https://unexpected";}, [(ValidationErrorCode.InvalidSubjectConfirmationDataRecipient, "*Recipient*https://unexpected*https://sp.example.com/Saml2/Acs*")]},
            {a => {a.Subject!.SubjectConfirmation!.SubjectConfirmationData!.NotOnOrAfter = null!;}, [(ValidationErrorCode.MissingSubjectConfirmationDataNotOnOrAfter, "*NotOnOrAfter*required*")]},
            {a => {a.Subject!.SubjectConfirmation!.SubjectConfirmationData!.NotOnOrAfter = new(2024,02,10,17,50,13);}, [(ValidationErrorCode.SubjectConfirmationDataNotOnOrAfterPassed, "*NotOnOrAfter*")]},
            {a => {a.Subject!.SubjectConfirmation!.SubjectConfirmationData!.NotBefore = new(2025, 05, 28, 9, 34, 42);}, [(ValidationErrorCode.NotBeforePresent, "*NotBefore*not allowed*")]},
            {a => {a.Subject!.SubjectConfirmation!.SubjectConfirmationData!.InResponseTo = "1234";}, [(ValidationErrorCode.InvalidInResponseTo, "*InResponseTo*b123456*")]},
            {a => {a.Subject!.SubjectConfirmation!.SubjectConfirmationData!.InResponseTo = null;}, [(ValidationErrorCode.MissingInResponseTo, "Missing InResponseTo")]},
            {a => {a.Conditions = null!;}, [(ValidationErrorCode.MissingConditions, "*conditions*")]},
            {a => {a.Conditions!.AudienceRestrictions[0].Audiences[1] = "https://unexpected";}, [(ValidationErrorCode.InvalidAudience, "*audiences*expected https://sp.example.com/Saml2*")]},
            {a => {a.Conditions!.AudienceRestrictions.Clear();}, [(ValidationErrorCode.MissingAudienceRestriction, "*AudienceRestriction is required*")]},
            {a => {a.Conditions!.NotOnOrAfter = new(2025, 05, 28, 9, 34, 42);}, [(ValidationErrorCode.ConditionDataNotOnOrAfterPassed, "*NotOnOrAfter*")]},
            {a => {a.Conditions!.NotBefore = new(2025, 05, 28, 9, 34, 43);}, [(ValidationErrorCode.ConditionNotBeforeFuture, "*NotBefore*")]},
            {a => {a.Issuer = null!;}, [(ValidationErrorCode.MissingIssuer, "*Issuer*missing*")]},
            {a => {a.Issuer.Value = "https://unexpected";}, [(ValidationErrorCode.InvalidIssuer, "*Issuer*https://unexpected*https://idp.example.com/Saml2*")]},
            {a => {a.Issuer.Format ="urn:invalid";}, [(ValidationErrorCode.InvalidIssuerFormat, "*Issuer*format*urn:oasis:names:tc:SAML:2.0:nameid-format:entity*")]},
            {a => {a.TrustLevel = TrustLevel.Http;}, [(ValidationErrorCode.TrustLevelTooLow, "*TrustLevel*Http*")]},
            {a => {a.AuthnStatement = null!;}, [(ValidationErrorCode.MissingAuthnStatement, "*AuthnStatement*missing*required*")]},
            {a => {a.AuthnStatement!.AuthnContext = null!; }, [(ValidationErrorCode.MissingAuthnContext, "*AuthnContext*missing*required*")]},
            {a => {a.AuthnStatement!.AuthnContext = new AuthnContext();}, [(ValidationErrorCode.MissingAuthnContextClassRef, "*AuthnContextClassRef*missing*required*")]},
            {a => {
                a.Subject!.SubjectConfirmation!.SubjectConfirmationData!.NotOnOrAfter = new(2024, 02, 10, 17, 50, 13);
                a.Subject.SubjectConfirmation.SubjectConfirmationData.InResponseTo = "123";
                a.Subject.SubjectConfirmation.SubjectConfirmationData.Recipient = "https://invalid";
            }, [(ValidationErrorCode.InvalidSubjectConfirmationDataRecipient, "*Recipient*"),
                (ValidationErrorCode.SubjectConfirmationDataNotOnOrAfterPassed, "*NotOnOrAfter*"),
                (ValidationErrorCode.InvalidInResponseTo, "*InResponseTo*"),]},
        };

    [Theory]
    [MemberData(nameof(Validate_MissingOrIncorrect_Data))]
    public void Validate_MissingOrIncorrect(Action<Assertion> destroy, (ValidationErrorCode Error, string Message)[] errors)
    {
        var subject = CreateSubject();
        var assertion = CreateAssertion();

        destroy(assertion);

        var parameters = CreateValidationParameters();

        // We know the implementation is a list
        var actualErrors = (IList<ValidationError>)subject.Validate(assertion, parameters) ;

        actualErrors.Should().HaveCount(errors.Length);

        for (int i = 0; i < errors.Length; i++)
        {
            actualErrors[i].Error.Should().Be(errors[i].Error);
            actualErrors[i].Message.Should().Match(errors[i].Message);
        }
    }
}