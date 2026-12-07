// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Saml;
using Sustainsys.Saml2.Samlp;

namespace Sustainsys.Saml2.Validation;

/// <summary>
/// Validates a Saml Response
/// </summary>
/// /// <remarks>
/// The response validator specifically enforces the WebSSO profile rules. It may require or disallow some
/// elements that are optional according to the core spec.
/// </remarks>
public class ResponseValidator(IValidator<Assertion, AssertionValidationParameters> assertionValidator)
    : IValidator<Response, ResponseValidationParameters>
{
    private readonly List<ValidationError> errors = [];

    private void AddError(ValidationErrorCode errorCode, string message, object? data = null)
        => errors.Add(new(errorCode, message, data));

    /// <inheritdoc/>
    public IEnumerable<ValidationError> Validate(
        Response samlResponse,
        ResponseValidationParameters validationParameters)
    {
        // Core 2.7.2 AuthnStatement
        ValidateVersion(samlResponse);
        // Core 3.2.1
        ValidateDestination(samlResponse, validationParameters);
        // Profile 4.1.4.2, 4.1.4.3
        ValidateIssuer(samlResponse, validationParameters);
        ValidateInResponseTo(samlResponse, validationParameters);
        ValidateAssertionContentsAllowedForStatus(samlResponse, validationParameters);
        ValidateAssertions(samlResponse.Assertions, validationParameters.AssertionValidationParameters);

        ValidateStatusCode(samlResponse);

        return errors;
    }

    /// <summary> 
    /// Validate the destination.
    /// </summary>
    /// <param name="samlResponse">Saml response</param>
    /// <param name="validationParameters">Validation parameters</param>
    /// <exception cref="SamlValidationException{Response}">On validation failure</exception>
    protected virtual void ValidateDestination(
        Response samlResponse,
        ResponseValidationParameters validationParameters)
    {
        if (samlResponse.Destination != null &&
            samlResponse.Destination != validationParameters.ValidDestination)
        {
            throw new SamlValidationException<Response>(
                $"Response destination {samlResponse.Destination} does not match expected {validationParameters.ValidDestination}");
        }
    }

    /// <summary>
    /// Validate InResponseTo.
    /// </summary>
    /// <param name="samlResponse">Saml response</param>
    /// <param name="validationParameters">Validation parameters</param>
    /// <exception cref="SamlValidationException{Response}">On validation failure</exception>
    protected virtual void ValidateInResponseTo(
        Response samlResponse, ResponseValidationParameters validationParameters)
    {
        if (samlResponse.InResponseTo == null)
        {
            throw new SamlValidationException<Response>(
                $"InResponseTo is missing in response, expected {validationParameters.ValidInResponseTo}");
        }

        if (samlResponse.InResponseTo != validationParameters.ValidInResponseTo)
        {
            throw new SamlValidationException<Response>(
                $"InResponseTo {samlResponse.InResponseTo} doesn't match expected value {validationParameters.ValidInResponseTo}");
        }
    }

    /// <summary>
    /// Validate that the status code is <see cref="Constants.StatusCodes.Success"/>.
    /// </summary>
    /// <param name="samlResponse">Saml response</param>
    /// <exception cref="SamlValidationException{Response}">On validation failure</exception>
    protected virtual void ValidateStatusCode(Response samlResponse)
    {
        if (samlResponse.Status?.StatusCode?.Value != Constants.StatusCodes.Success)
        {
            throw new SamlValidationException<Response>($"Saml status code {samlResponse.Status?.StatusCode?.Value} is not success");
        }
    }

    /// <summary>
    /// Validate the issuer.
    /// </summary>
    /// <param name="samlResponse">Saml response</param>
    /// <param name="validationParameters">Validation parameters</param>
    /// <exception cref="SamlValidationException{Response}">On validation failure</exception>
    protected virtual void ValidateIssuer(
        Response samlResponse,
        ResponseValidationParameters validationParameters)
    {
        if (samlResponse.Issuer != null)
        {
            if (samlResponse.Issuer.Value != validationParameters.ValidIssuer)
            {
                throw new SamlValidationException<Response>(
                    $"Response issuer {samlResponse.Issuer} does not match expected {validationParameters.ValidIssuer}");
            }

            if (samlResponse.Issuer.Format != null && samlResponse.Issuer.Format != Constants.NameIdFormats.Entity)
            {
                throw new SamlValidationException<Response>(
                    $"Issuer format {samlResponse.Issuer.Format} does not match {Constants.NameIdFormats.Entity} and must be null");
            }
        }
    }

    /// <summary>
    /// Validate the version.
    /// </summary>
    /// <param name="samlResponse">Saml response</param>
    /// <exception cref="SamlValidationException{Response}">On validation failure</exception>
    protected virtual void ValidateVersion(Response samlResponse)
    {
        if (samlResponse.Version != "2.0")
        {
            throw new SamlValidationException<Response>($"Saml version \"{samlResponse.Version}\" is incorrect, it must be exactly \"2.0\"");
        }
    }

    /// <summary>
    /// Validate assertions on success and non success status code.
    /// </summary>
    /// <param name="samlResponse">Saml response</param>
    /// <param name="validationParameters">Validation parameters</param>
    /// <exception cref="SamlValidationException{Response}">On validation failure</exception>
    protected virtual void ValidateAssertionContentsAllowedForStatus(Response samlResponse, ResponseValidationParameters validationParameters)
    {
        var statusCode = samlResponse.Status?.StatusCode?.Value;

        if (statusCode == Constants.StatusCodes.Success && samlResponse.Assertions.Count == 0)
        {
            throw new SamlValidationException<Response>("No assertions found in response, assertion is missing.");
        }
        if (statusCode != Constants.StatusCodes.Success && samlResponse.Assertions?.Count >= 1)
        {
            throw new SamlValidationException<Response>("Assertions found in response, but assertions was not expected.");
        }
    }

    /// <summary>
    /// Validate assertions.
    /// </summary>
    /// <param name="assertions">Assertions to validate</param>
    /// <param name="validationParameters">Validation parameters</param>
    protected virtual void ValidateAssertions(
        IEnumerable<Assertion> assertions,
        AssertionValidationParameters validationParameters)
    {
        foreach (var assertion in assertions)
        {
            errors.AddRange(assertionValidator.Validate(assertion, validationParameters));
        }
    }
}