// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

namespace Sustainsys.Saml2.Xml;

/// <summary>
/// Exception type thrown for Xml-related errors from the Saml2 library.
/// </summary>
/// <remarks>
/// Ctor
/// </remarks>
/// <param name="errors">Error list</param>
public class SamlXmlException(IEnumerable<ReadError> errors) :
    Exception(string.Join(" ", errors.Where(e => !e.Ignore).Select(e => e.Message)))
{
    /// <summary>
    /// Errors encountered.
    /// </summary>
    public IEnumerable<ReadError> Errors { get; } = errors;
}