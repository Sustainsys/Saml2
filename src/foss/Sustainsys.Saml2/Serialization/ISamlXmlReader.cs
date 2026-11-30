// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Metadata;
using Sustainsys.Saml2.Saml;
using Sustainsys.Saml2.Samlp;
using Sustainsys.Saml2.Xml;
using System.Xml;

namespace Sustainsys.Saml2.Serialization;

/// <summary>
/// Reader for Saml classes from Xml
/// </summary>
public interface ISamlXmlReader
{
    /// <summary>
    /// Allowed full URI identifiers of hash algorithms if validating signatures.
    /// </summary>
    IEnumerable<string>? AllowedAlgorithms { get; set; }

    /// <summary>
    /// Signing keys to trust when validating signatures of the metadata. In addition
    /// to these, the signing keys configured for a known issuer are considered. This
    /// property is mostly useful for validation of signed metadata.
    /// </summary>
    IEnumerable<SigningKey>? TrustedSigningKeys { get; set; }

    /// <summary>
    /// Called when information about a Saml entity is needed, e.g. to get the signing
    /// keys configured for an entity.
    /// </summary>
    Func<string, Saml2Entity>? EntityResolver { get; set; }

    /// <summary>
    /// Read an Entity Descriptor
    /// </summary>
    /// <param name="xmlElement">Xml Element to read</param>
    /// <param name="trustLevel">TrustLevel from binding</param>
    /// <returns>EntityDescriptor</returns>
    ReadResult<EntityDescriptor> ReadEntityDescriptor(XmlElement xmlElement, TrustLevel trustLevel);

    /// <summary>
    /// Read a Saml response
    /// </summary>
    /// <param name="xmlElement">Xml Element to read</param>
    /// <param name="trustLevel">TrustLevel from transport</param>
    /// <returns>SamlResponse</returns>
    ReadResult<Response> ReadResponse(XmlElement xmlElement, TrustLevel trustLevel);
}