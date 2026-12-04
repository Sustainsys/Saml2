// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Samlp;
using Sustainsys.Saml2.Xml;
using static Sustainsys.Saml2.Constants;

namespace Sustainsys.Saml2.Serialization;

partial class SamlXmlReader

{
    /// <summary>
    /// Reads Status
    /// </summary>
    /// <param name="source">Xml Traverser</param>
    /// <returns>Status</returns>
    protected virtual SamlStatus ReadStatus(XmlTraverser source)
    {
        var result = Create<SamlStatus>();

        ReadElements(source.GetChildren(), result);

        return result;
    }

    /// <summary>
    /// Reads elements of SamlStatus
    /// </summary>
    /// <param name="source">Xml Traverser</param>
    /// <param name="status">Status to populate</param>
    protected virtual void ReadElements(XmlTraverser source, SamlStatus status)
    {
        source.MoveNext(false);

        if (source.EnsureName(Elements.StatusCode, Namespaces.SamlpUri))
        {
            status.StatusCode = ReadStatusCode(source, 0);
            source.MoveNext(true);
        }
    }

    private const int MaxStatusCodeDepth = 10;

    /// <summary>
    /// Reads a status code
    /// </summary>
    /// <param name="source">Xml Traverser</param>
    protected virtual StatusCode ReadStatusCode(XmlTraverser source)
    => ReadStatusCode(source, depth: 0);

    /// <summary>
    /// Reads a status code
    /// </summary>
    /// <param name="source">Xml Traverser</param>
    /// <param name="depth">Current nested element</param>
    protected virtual StatusCode ReadStatusCode(XmlTraverser source, int depth)
    {
        var result = Create<StatusCode>();
        ReadAttributes(source, result);

        var children = source.GetChildren();

        if (children.MoveNext(true) && children.EnsureName(Elements.StatusCode, Namespaces.SamlpUri))
        {
            if (depth >= MaxStatusCodeDepth)
            {
                throw new InvalidOperationException($"Maximum status code depth of {MaxStatusCodeDepth} exceeded.");
            }

            result.SubStatusCode = ReadStatusCode(children, depth + 1);
            children.MoveNext(true);
        }

        return result;
    }

    /// <summary>
    /// Reads attributes of StatusCode
    /// </summary>
    /// <param name="source"></param>
    /// <param name="statusCode"></param>
    protected virtual void ReadAttributes(XmlTraverser source, StatusCode statusCode)
    {
        statusCode.Value = source.GetRequiredAbsoluteUriAttribute(Attributes.Value)!;
    }
}