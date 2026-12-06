// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Microsoft.Extensions.Validation;
using System.ComponentModel;

namespace Sustainsys.Saml2.Validation;

/// <summary>
/// Validation exception
/// </summary>
/// <typeparam name="T">Type of data that is validated</typeparam>
/// <param name="message">Error message</param>
[Obsolete("Add error instead")]
public class ValidationException<T>(string message) : Exception(message)
{ }

/// <summary>
/// Common interface for validators
/// </summary>
/// <typeparam name="TData">Type of data to validate</typeparam>
/// <typeparam name="TValidatorParams">Type of validation parameters</typeparam>
public interface IValidator<TData, TValidatorParams>
{
    /// <summary>
    /// Validate
    /// </summary>
    /// <param name="data">Data to validate</param>
    /// <param name="validatorParams">Validation parameters</param>
    /// <returns>Collection of errors (empty if no errors)</returns>
    IEnumerable<ValidationError> Validate(TData data, TValidatorParams validatorParams);
}

/// <summary>
/// Extension method helper
/// </summary>
public static class ValidationExtensions
{
    /// <summary>
    /// Performs validation and returns <see cref="Valid{TData}"/>
    /// </summary>
    /// <typeparam name="TData">Type of the validated data</typeparam>
    /// <typeparam name="TValidationParams">Validation parameters</typeparam>
    /// <param name="data">The data</param>
    /// <param name="validationParams">Validation params to use</param>
    /// <param name="validators">Validators to run</param>
    /// <returns>Validated wrapper around data</returns>
    public static ValidationResult<TData> Validate<TData, TValidationParams>(
        this TData data,
        IEnumerable<IValidator<TData, TValidationParams>> validators,
        TValidationParams validationParams)
        => Valid<TData>.TryCreate(data, validationParams, validators);
}

/// <summary>
/// Wrapper around a value, indicating that it is valid.
/// </summary>
/// <remarks>
/// The purpose of this class is to let security sensitive methods
/// mark that they require the passed argument to be validated before being used.
/// </remarks>
/// <typeparam name="TData">The type of the data</typeparam>
public readonly struct Valid<TData>
{
    private Valid(TData data) => Value = data;

    internal Valid(InValid<TData> invalid)
    {
        if (invalid.Errors.Any(e => !e.Ignore))
        {
            throw new InvalidOperationException("Can't create valid if there are non-ignored errors");
        }

        Value = invalid.Data;
    }

    /// <summary>
    /// The validated value
    /// </summary>
    public readonly TData Value { get; }

    /// <summary>
    /// Implicit operator returning the validated value.
    /// </summary>
    /// <param name="valid">The Validated wrapper of the value</param>
    public static implicit operator TData(Valid<TData> valid)
        => valid.Value;

    /// <summary>
    /// Gets a property of the validated data, wrapped in another Validated instance.
    /// </summary>
    /// <typeparam name="TProperty">Type of the property</typeparam>
    /// <param name="selector">Property selector function</param>
    /// <returns>Validated property</returns>
    public readonly Valid<TProperty> GetValid<TProperty>(Func<TData, TProperty> selector) =>
        new(selector(Value));

    /// <summary>
    /// Factory method
    /// </summary>
    /// <param name="data">Data to validate</param>
    /// <param name="validatorParams">Validation parameters, passed to validators</param>
    /// <param name="validators">Validators to run</param>
    /// <exception cref="ArgumentException"></exception>
    public static ValidationResult<TData> TryCreate<TValidatorParams>(
        TData data,
        TValidatorParams validatorParams,
        IEnumerable<IValidator<TData, TValidatorParams>> validators)
    {
        if (!validators.Any())
        {
            throw new ArgumentException("At least one validator must be supplied", nameof(validators));
        }

        List<ValidationError> errors = [];

        foreach (var v in validators)
        {
            errors.AddRange(v.Validate(data, validatorParams));
        }

        if (errors.Count == 0)
        {
            return new Valid<TData>(data);
        }

        return new InValid<TData>()
        {
            Data = data,
            Errors = errors
        };
    }
}

/// <summary>
/// Information about a validation error.
/// </summary>
public class ValidationError
{
    /// <summary>
    /// The data that was validated. This is the exact property/object that failed
    /// this specific validation rule.
    /// </summary>
    public required object Data { get; init; }

    /// <summary>
    /// What the validation error was
    /// </summary>
    public required ValidationErrorCode Error { get; init; }

    /// <summary>
    /// Human readable (but not end user suitable) error message.
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    /// Supression flag to ignore this error.
    /// </summary>
    public bool Ignore { get; set; }
}

/// <summary>
/// Invalid data - the result of validation that failed.
/// </summary>
/// <typeparam name="TData">The type of data that was validated</typeparam>
public class InValid<TData>
{
    /// <summary>
    /// The data that was validated
    /// </summary>
    public required TData Data { get; init; }

    /// <summary>
    /// List of validation errors
    /// </summary>
    public required IReadOnlyList<ValidationError> Errors { get; init; }

    /// <summary>
    /// Resturns 
    /// </summary>
    /// <returns></returns>
    public ValidationResult<TData> TryGetValid() =>
        Errors.All(e => e.Ignore) ? new Valid<TData>(this) : this;

    /// <summary>
    /// Error message
    /// </summary>
    public string Message => "Validation failed: " +
        string.Join(", ", Errors.Select(e => $"{e.Error}: {e.Message}"));
}

/// <summary>
/// The result of validation.
/// </summary>
public readonly union ValidationResult<TData>(Valid<TData>, InValid<TData>);