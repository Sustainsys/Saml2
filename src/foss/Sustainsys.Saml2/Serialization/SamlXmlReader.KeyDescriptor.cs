// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Metadata;
using Sustainsys.Saml2.Xml;
using System.Security.Cryptography.Xml;
using System.Xml;
using static Sustainsys.Saml2.Constants;

namespace Sustainsys.Saml2.Serialization;

partial class SamlXmlReader
{
    /// <summary>
    /// Read KeyDescriptor
    /// </summary>
    /// <param name="source"></param>
    /// <returns></returns>
    protected KeyDescriptor ReadKeyDescriptor(XmlTraverser source)
    {
        var result = Create<KeyDescriptor>();

        ReadAttributes(source, result);
        ReadElements(source.GetChildren(), result);

        return result;
    }

    /// <summary>
    /// Reads attributes of KeyDescriptor.
    /// </summary>
    /// <param name="source">Source data</param>
    /// <param name="result">KeyDescriptor to populate</param>
    protected virtual void ReadAttributes(XmlTraverser source, KeyDescriptor result)
    {
        result.Use = source.GetEnumAttribute<KeyUse>(Attributes.use, true) ?? KeyUse.Both;
    }

    /// <summary>
    /// Reads the child elements of KeyDescriptor. A KeyInfo element is required.
    /// </summary>
    /// <param name="source">Source data</param>
    /// <param name="result">KeyDescriptor to populate</param>
    protected virtual void ReadElements(XmlTraverser source, KeyDescriptor result)
    {
        if (source.MoveNext(false)
            && source.EnsureName(Elements.KeyInfo, SignedXml.XmlDsigNamespaceUrl))
        {
            source.IgnoreChildren();

            var keyInfo = new KeyInfo();
            keyInfo.LoadXml((XmlElement)source.CurrentNode!);

            result.KeyInfo = keyInfo;

            source.MoveNext(true);
        }
    }
}