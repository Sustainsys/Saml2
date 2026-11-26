// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using System.Xml;

namespace Sustainsys.Saml2.Xml;

/// <summary>
/// Context for an error inspector.
/// </summary>
/// <typeparam name="TData">Type of the data read</typeparam>
public class ReadError<TData>
{
    /// <summary>
    /// The data read
    /// </summary>
    public required TData Data { get; set; }

    /// <summary>
    /// The XML source, if this was a parsing event.
    /// </summary>
    public required XmlNode XmlSource { get; set; }

    /// <summary>
    /// The errors found
    /// </summary>
    public required IList<Error> Errors { get; set; }

    /// <summary>
    /// Reruns validation, if all Errors are supressed, the result
    /// is returned.
    /// </summary>
    /// <returns>ReadResult</returns>
    public ReadResult<TData> ReValidate() =>
        Errors.All(e => e.Ignore) ? Data : this;
}

/// <summary>
/// Result of a read operation.
/// </summary>
public union ReadResult<TData>(TData, ReadError<TData>);