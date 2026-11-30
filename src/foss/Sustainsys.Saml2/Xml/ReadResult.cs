// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using System.Xml;

namespace Sustainsys.Saml2.Xml;

/// <summary>
/// Context for an error inspector.
/// </summary>
/// <typeparam name="TData">Type of the data read</typeparam>
/// <param name="Data">The data read</param>
/// <param name="Errors">The errors found</param>
/// <param name="XmlSource">The XML source</param>
public record ReadError<TData>(TData Data, IList<Error> Errors, XmlNode XmlSource)
{
    /// <summary>
    /// Reruns validation, if all Errors are supressed, the result
    /// is returned.
    /// </summary>
    /// <returns>ReadResult</returns>
    public ReadResult<TData> ReValidate() =>
        Errors.All(e => e.Ignore) ? Data : this;
}

#warning Fix this
//public class ReadSuccess<TData>
//{
//    private ReadSuccess
//    public static implicit ReadSuccess<TData>
//}

/// <summary>
/// Result of a read operation.
/// </summary>
public readonly union ReadResult<TData>(TData, ReadError<TData>);