// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

namespace Sustainsys.Saml2.Validation;

/// <summary>
/// Validation exception
/// </summary>
/// <typeparam name="T">Type of data that is validated</typeparam>
/// <param name="message">Error message</param>
public class SamlValidationException<T>(string message) : Exception(message)
{ }
