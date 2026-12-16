// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Microsoft.Extensions.Options;
using Sustainsys.Saml2.Metadata;
using Sustainsys.Saml2.Saml;
using Sustainsys.Saml2.Serialization;
using Sustainsys.Saml2.Xml;
using System.Xml;

namespace Sustainsys.Saml2.Services;

/// <summary>
/// Loader service for Metadata
/// </summary>
public interface IMetadadataLoader
{
    /// <summary>
    /// Gets the metadata from a specific location, validated
    /// by a specific signing key. Item might be cached respecting
    /// the cacheDuration and validUntil values.
    /// </summary>
    /// <param name="location">Location: URL or path</param>
    /// <param name="trustedSigningKeys">Signing key used to validate metadata</param>
    /// <param name="MaxXmlDepth">Maximum XML depth</param>
    /// <param name="allowedAlgorithms">Allowed algorithms for signing/hashing</param>
    /// <returns>Metadata</returns>
    Task<MetadataBase?> GetMetadataAsync(
        string location,
        int MaxXmlDepth,
        IEnumerable<SigningKey>? trustedSigningKeys,
        IEnumerable<string>? allowedAlgorithms);
}

/// <summary>
/// Loader service for Metadata
/// </summary>
public class MetadataLoader(ISamlXmlReader samlXmlReader) : IMetadadataLoader
{
    private readonly HttpClient metadataClient = new();

    /// <inheritdoc/>
    public async Task<MetadataBase?> GetMetadataAsync(
        string location,
        int maxXmlDepth,
        IEnumerable<SigningKey>? trustedSigningKeys,
        IEnumerable<string>? allowedAlgorithms
        )
    {
        XmlDocument xmlDoc = new();
        TrustLevel trustLevel;
        if (Uri.TryCreate(location, UriKind.Absolute, out var uri))
        {
            trustLevel = uri.Scheme switch
            {
                "https" => TrustLevel.TLS,
                "http" => TrustLevel.Http,
                _ => throw new InvalidOperationException("Unrecoqnized scheme " + uri.Scheme)
            };

            var result = await metadataClient.GetAsync(uri);

            if (!result.IsSuccessStatusCode)
            {
                return null;
            }

            var content = await result.Content.ReadAsStringAsync();
            xmlDoc = XmlHelpers.LoadXml(content, maxXmlDepth);
        }
        else
        {
            throw new NotImplementedException("File metadata not implemented");
        }

        if (xmlDoc.DocumentElement == null)
        {
            return null;
        }

        samlXmlReader.TrustedSigningKeys = trustedSigningKeys;
        samlXmlReader.AllowedAlgorithms = allowedAlgorithms;

        return samlXmlReader.ReadEntityDescriptor(xmlDoc.DocumentElement, trustLevel) switch
        {
            ReadError<EntityDescriptor> e => throw new SamlXmlException(e.Errors),
            ReadSuccess<EntityDescriptor> ed => ed.Data
        };
    }
}