// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Saml;

namespace Sustainsys.Saml2.Validation;

/// <summary>
/// Saml Assertion validator
/// </summary>
/// <remarks>
/// The assertion validator specifically enforces the WebSSO profile rules. It may require or disallow some
/// elements that are optional according to the core spec.
/// </remarks>
public class AssertionValidator(TimeProvider timeProvider) : IValidator<Assertion, AssertionValidationParameters>
{
    private readonly List<ValidationError> errors = [];

    private void AddError(ValidationErrorCode errorCode, string message, object? data = null)
        => errors.Add(new(errorCode, message, data));

    /// <inheritdoc/>
    public IEnumerable<ValidationError> Validate(
        Assertion assertion,
        AssertionValidationParameters parameters)
    {
        ValidateTrustLevel(assertion, parameters);
        ValidateIssuer(assertion, parameters);
        ValidateAuthnStatement(assertion.AuthnStatement, parameters);
        ValidateConditions(assertion.Conditions, parameters);
        ValidateSubject(assertion.Subject, parameters);

        // Attributes: An AttributeStatement must have at least one Attribute (Core 2.7.3).
        // In our object model, we allow an empty list. The validation of empty AttributeStatements
        // is handled in the Xml reader.

        return errors;
    }

    /// <summary>
    /// Validates the trust level of the assertion
    /// </summary>
    /// <param name="assertion">Saml ssseertion</param>
    /// <param name="parameters">Validation parameters</param>
    /// <exception cref="SamlValidationException{Assertion}">On validation failure</exception>
    protected virtual void ValidateTrustLevel(Assertion assertion, AssertionValidationParameters parameters)
    {
        if (assertion.TrustLevel < parameters.RequiredTrustLevel)
        {
            AddError(ValidationErrorCode.TrustLevelTooLow,
                $"TrustLevel of assertion is {assertion.TrustLevel}, which is less than required {parameters.RequiredTrustLevel}",
                assertion.TrustLevel);
        }
    }

    /// <summary>
    /// Validate the issuer
    /// </summary>
    /// <param name="assertion">Saml assertion</param>
    /// <param name="parameters">Validation parameters</param>
    /// <exception cref="SamlValidationException{Assertion}">On validation failure</exception>
    protected virtual void ValidateIssuer(
        Assertion assertion,
        AssertionValidationParameters parameters)
    {
        if (assertion.Issuer == null)
        {
            AddError(ValidationErrorCode.MissingIssuer, "Issuer is missing");
            return;
        }

        if (assertion.Issuer.Value != parameters.ValidIssuer)
        {
            AddError(ValidationErrorCode.InvalidIssuer,
                $"Assertion Issuer value {assertion.Issuer.Value} does not match expected {parameters.ValidIssuer}",
                assertion.Issuer.Value);
        }

        if (assertion.Issuer.Format != null && assertion.Issuer.Format != Constants.NameIdFormats.Entity)
        {
            AddError(ValidationErrorCode.InvalidIssuerFormat,
                $"If Issuer format is specified, it must be {Constants.NameIdFormats.Entity}",
                assertion.Issuer.Format);
        }
    }

    ///<summary>
    /// Validate AuthnStatement of an Assertion
    /// </summary>
    /// <param name="authnStatement">AuthnStatement to validate</param>
    /// <param name="parameters">Validation parameters</param>
    /// <exception cref="SamlValidationException{Assertion}">On validation failure</exception>
    protected virtual void ValidateAuthnStatement(AuthnStatement? authnStatement, AssertionValidationParameters parameters)
    {
        if (authnStatement == null)
        {
            AddError(ValidationErrorCode.MissingAuthnStatement, "AuthnStatement is missing, at least one is required.");
            return;
        }

        ValidateAuthnContext(authnStatement.AuthnContext, parameters);

    }

    /// <summary>
    /// Validate AuthnContext of an Assertion
    /// </summary>
    /// <param name="authnContext">AuthnContext to validate</param>
    /// <param name="parameters">Validation parameters</param>
    protected virtual void ValidateAuthnContext(AuthnContext authnContext, AssertionValidationParameters parameters)
    {
        if (authnContext == null)
        {
            AddError(ValidationErrorCode.MissingAuthnContext, "AuthnContext is missing, it is required");
            return;
        }

        if (string.IsNullOrEmpty(authnContext.AuthnContextClassRef))
        {
            AddError(ValidationErrorCode.MissingAuthnContextClassRef,
                "AuthnContextClassRef is missing, it is required.");
        }
    }

    /// <summary>
    /// Validate Conditions of an Assertion
    /// </summary>
    /// <param name="conditions">Saml conditions</param>
    /// <param name="parameters">Validation parameters</param>
    /// <exception cref="SamlValidationException{Assertion}">On validation failure</exception>
    protected virtual void ValidateConditions(
        Conditions? conditions,
        AssertionValidationParameters parameters)
    {
        if (conditions == null)
        {
            AddError(ValidationErrorCode.MissingConditions,
                "No conditions found on assertion, conditions are required.");
            return;
        }

        // Core 2.5.1.2 NotBefore, NotOnOrAfter
        if (timeProvider.GetUtcNow() < conditions.NotBefore)
        {
            AddError(ValidationErrorCode.ConditionNotBeforeFuture,
                $"NotBefore {conditions.NotBefore} is after {timeProvider.GetUtcNow()}");
        }

        if (timeProvider.GetUtcNow() >= conditions.NotOnOrAfter)
        {
            AddError(ValidationErrorCode.ConditionDataNotOnOrAfterPassed,
                $"NotOnOrAfter {conditions.NotOnOrAfter} is before {timeProvider.GetUtcNow()}");
        }

        var audienceRestrictions = conditions.AudienceRestrictions;

        if (audienceRestrictions.Count == 0)
        {
            AddError(ValidationErrorCode.MissingAudienceRestriction,
                "At least one AudienceRestriction is required in Conditions");
        }
        else
        {
            // Core 2.5.1.4 AudienceRestriction, Audience
            foreach (var audienceRestriction in audienceRestrictions)
            {
                if (!audienceRestriction.Audiences
                    .Where(a => a != null)
                    .Any(a => a == parameters.ValidAudience))
                {
                    AddError(ValidationErrorCode.InvalidAudience,
                        $"None of audiences {string.Join(", ", audienceRestriction.Audiences)} matches expected {parameters.ValidAudience}");
                }
            }
        }


        // Later: Core 2.5.1.6 ProxyRestriction. A simple service provider (client application) do not have
        // to care about proxy restrictions. They are only valid if the SP is a proxy that acts as an IDP
        // to other applications. We'll just ignore proxy restrictions for now.
    }

    /// <summary>
    /// Validate Subject of an assertion.
    /// </summary>
    /// <param name="subject">Saml subject</param>
    /// <param name="parameters">Validation parameters</param>
    /// <returns>Validation errors</returns>
    protected virtual void ValidateSubject(Subject? subject, AssertionValidationParameters parameters)
    {
        if (subject == null)
        {
            AddError(ValidationErrorCode.MissingSubject, "No subject found on assertion, subject is required.");
            return;
        }

        ValidateSubjectConfirmation(subject.SubjectConfirmation, parameters);
    }

    /// <summary>
    /// Validate Subject Confirmation of an assertion. 
    /// </summary>
    /// <param name="subjectConfirmation">Saml subjectConfirmation</param>
    /// <param name="parameters">Validation parameters</param>
    protected virtual void ValidateSubjectConfirmation(SubjectConfirmation? subjectConfirmation, AssertionValidationParameters parameters)
    {
        if (subjectConfirmation == null)
        {
            AddError(ValidationErrorCode.MissingSubjectConfirmation, "No SubjectConfirmation found on assertion, SubjectConfirmation is required.");
            return;
        }

        if (string.IsNullOrEmpty(subjectConfirmation.Method))
        {
            AddError(ValidationErrorCode.MissingSubjectConfirmationMethod, "No SubjectConfirmation Method found, it is required");
        }
        else
        {
            if (subjectConfirmation.Method != parameters.ValidSubjectConfirmationMethod)
            {
                AddError(ValidationErrorCode.SubjectConfirmationMethodNotBearer,
                    $"The Method \"{subjectConfirmation.Method}\" in SubjectConfirmation does not match the expected \"{parameters.ValidSubjectConfirmationMethod}\"",
                    subjectConfirmation.Method);
            }
        }

        ValidateSubjectConfirmationData(subjectConfirmation.SubjectConfirmationData, parameters);
    }

    /// <summary>
    /// Validate Subject Confirmation Data.
    /// </summary>
    /// <param name="subjectConfirmationData">Saml subjectConfirmationData</param>
    /// <param name="parameters">Validation parameters</param>
    /// <exception cref="SamlValidationException{Assertion}">On validation failure</exception>
    protected virtual void ValidateSubjectConfirmationData(SubjectConfirmationData? subjectConfirmationData, AssertionValidationParameters parameters)
    {
        if (subjectConfirmationData == null)
        {
            AddError(ValidationErrorCode.MissingSubjectConfirmationData,
                "SubjectConfirmationData is missing, SubjectConfirmationData is required.");
            return;
        }

        if (string.IsNullOrEmpty(subjectConfirmationData.Recipient))
        {
            AddError(ValidationErrorCode.MissingSubjectConfirmationDataRecipient,
                "Recipient missing in SubjectConfirmationData");
        }
        else
        {
            if (subjectConfirmationData.Recipient != parameters.ValidRecipient)
            {
                AddError(ValidationErrorCode.InvalidSubjectConfirmationDataRecipient,
                    $"The Recipient \"{subjectConfirmationData.Recipient}\" in subject confirmation data does not match the expected \"{parameters.ValidRecipient}\".",
                    subjectConfirmationData.Recipient);
            }
        }

        if (subjectConfirmationData.NotOnOrAfter == null)
        {
            AddError(ValidationErrorCode.MissingSubjectConfirmationDataNotOnOrAfter, "NotOnOrAfter is required in SubjectConfirmationData");
        }
        else
        {
            if (timeProvider.GetUtcNow() >= subjectConfirmationData.NotOnOrAfter)
            {
                AddError(ValidationErrorCode.SubjectConfirmationDataNotOnOrAfterPassed,
                    $"NotOnOrAfter {subjectConfirmationData.NotOnOrAfter} has passed, time is now {timeProvider.GetUtcNow()}",
                    subjectConfirmationData.NotOnOrAfter);
            }
        }

        if (subjectConfirmationData.NotBefore != null)
        {
            AddError(ValidationErrorCode.NotBeforePresent,
                "SubjectConformation NotBefore is not allowed in the web SSO profile.",
                subjectConfirmationData.NotBefore);
        }

        if (subjectConfirmationData.InResponseTo == null)
        {
            AddError(ValidationErrorCode.MissingInResponseTo, "Missing InResponseTo");
        }
        else
        {
            if (subjectConfirmationData.InResponseTo != parameters.ValidInResponseTo)
            {
                AddError(ValidationErrorCode.InvalidInResponseTo,
                    $"The InResponseTo \"{subjectConfirmationData.InResponseTo}\" does not match the expected \"{parameters.ValidInResponseTo}\"",
                    subjectConfirmationData.InResponseTo);
            }
        }
    }
}