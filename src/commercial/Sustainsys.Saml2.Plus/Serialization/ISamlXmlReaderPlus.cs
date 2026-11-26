// Copyright (c) Sustainsys AB. All rights reserved.
// Any usage requires a valid license agreement with Sustainsys AB.

using Sustainsys.Saml2.Saml;
using Sustainsys.Saml2.Samlp;
using Sustainsys.Saml2.Xml;
using System.Xml;

namespace Sustainsys.Saml2.Serialization;

/// <summary>
/// Reader for SAML classes from XML
/// </summary>
/// <remarks>
/// Commercial extensions to the base <see cref="ISamlXmlReader"/>.
/// </remarks>
public interface ISamlXmlReaderPlus : ISamlXmlReader
{
    /// <summary>
    /// Read an <see cref="AuthnRequest"/>
    /// </summary>
    /// <param name="source">Xml Element to read</param>
    /// <param name="trustLevel">TrustLevel from binding</param>
    /// <returns><see cref="AuthnRequest"/></returns>
    ReadResult<AuthnRequest> ReadAuthnRequest(XmlElement source, TrustLevel trustLevel);
}