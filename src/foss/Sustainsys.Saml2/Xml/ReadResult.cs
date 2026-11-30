// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using System.Xml;
using static System.Runtime.InteropServices.JavaScript.JSType;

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
    public TData Data { get; }

    /// <summary>
    /// The errors found when reading.
    /// </summary>
    public IList<Error> Errors { get; }

    /// <summary>
    /// Ctor
    /// </summary>
    /// <param name="data">The data read</param>
    /// <param name="source">The XML traverser used to read</param>
    public ReadError(TData data, XmlTraverser source)
    {
        source.EnsureDone();
        if (source.Errors.Count == 0)
        {
            throw new InvalidOperationException("Cannot create an error if there are no errors");
        }

        Data = data;
        Errors = source.Errors;
    }

    /// <summary>
    /// Reruns validation, if all Errors are supressed, the result
    /// is returned.
    /// </summary>
    /// <returns>ReadResult</returns>
    public ReadResult<TData> ReValidate() =>
        Errors.All(e => e.Ignore) ? new ReadSuccess<TData>(this) : this;
}

/// <summary>
/// Data that has been succesfully read
/// </summary>
/// <typeparam name="TData">Type of data</typeparam>
public class ReadSuccess<TData>
{
    /// <summary>
    /// The successfully read data.
    /// </summary>
    public TData Data { get; }

    /// <summary>
    /// Ctor
    /// </summary>
    /// <param name="data">Data to wrap</param>
    /// <param name="source">Source traverser</param>
    /// <exception cref="InvalidOperationException"></exception>
    public ReadSuccess(TData data, XmlTraverser source)
    {
        source.EnsureDone();
        if (source.Errors.Count != 0)
        {
            throw new InvalidOperationException("Can't create a success if there are errors");
        }

        Data = data;
    }

    internal ReadSuccess(ReadError<TData> readError)
    {
        if (readError.Errors.Any(e => !e.Ignore))
        {
            throw new InvalidOperationException("Can't create a success if there are non-suppressed errors");
        }

        Data = readError.Data;
    }
}

/// <summary>
/// Result of a read operation.
/// </summary>
public readonly union ReadResult<TData>(ReadSuccess<TData>, ReadError<TData>)
{
    /// <summary>
    /// Factory helper
    /// </summary>
    /// <param name="data">The data read</param>
    /// <param name="source">Source read from</param>
    /// <returns>Success or error depending on source status</returns>
    public static ReadResult<TData> Create(TData data, XmlTraverser source)
        => source.Errors.Count == 0
        ? new ReadSuccess<TData>(data, source)
        : new ReadError<TData>(data, source);
}