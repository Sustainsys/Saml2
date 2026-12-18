// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Metadata;
using Sustainsys.Saml2.Saml;
using Sustainsys.Saml2.Xml;
using System.Xml;
using static Sustainsys.Saml2.Constants;

namespace Sustainsys.Saml2.Serialization;

partial class SamlXmlReader
{
    /// <inheritdoc/>
    public ReadResult<EntityDescriptor> ReadEntityDescriptor(XmlElement xmlElement, TrustLevel trustLevel)
    {
        var source = new XmlTraverser(xmlElement, trustLevel);

        EntityDescriptor entityDescriptor = default!;

        if (source.EnsureName(Elements.EntityDescriptor, Namespaces.MetadataUri))
        {
            entityDescriptor = ReadEntityDescriptor(source);
        }

        source.MoveNext(true);

        return ReadResult<EntityDescriptor>.Create(entityDescriptor, source);
    }

    /// <summary>
    /// Read an EntityDescriptor
    /// </summary>
    /// <param name="source">Source data</param>
    /// <returns>EntityDescriptor</returns>
    protected EntityDescriptor ReadEntityDescriptor(XmlTraverser source)
    {
        var entityDescriptor = Create<EntityDescriptor>();

        ReadAttributes(source, entityDescriptor);
        ReadElements(source.GetChildren(), entityDescriptor);

        return entityDescriptor;
    }

    /// <summary>
    /// Read the current element if it is a RoleDescriptor.
    /// </summary>
    /// <param name="source">Source data</param>
    /// <param name="entityDescriptor">EntityDescriptor to populate</param>
    /// <returns>True if the current element was a RoleDescriptor</returns>
    protected virtual bool TryReadRoleDescriptor(XmlTraverser source, EntityDescriptor entityDescriptor)
    {
        switch (source.CurrentNode?.LocalName)
        {
            case Elements.RoleDescriptor:
                entityDescriptor.RoleDescriptors.Add(ReadRoleDescriptor(source));
                return true;
            case Elements.IDPSSODescriptor:
                entityDescriptor.RoleDescriptors.Add(ReadIDPSSODescriptor(source));
                return true;
            case Elements.SPSSODescriptor:
            case Elements.AuthnAuthorityDescriptor:
            case Elements.AttributeAuthorityDescriptor:
            case Elements.PDPDescriptor:
                source.IgnoreChildren();
                return true;
            default:
                return false; // Nope, something else.
        }
    }

    /// <summary>
    /// Read attributes of EntityDescriptor
    /// </summary>
    /// <param name="source">Source data</param>
    /// <param name="entityDescriptor">EntityDescriptor</param>
    protected virtual void ReadAttributes(XmlTraverser source, EntityDescriptor entityDescriptor)
    {
        entityDescriptor.EntityId = source.GetRequiredAbsoluteUriAttribute(Attributes.entityID) ?? "";
        entityDescriptor.Id = source.GetAttribute(Attributes.ID);
        entityDescriptor.CacheDuration = source.GetTimeSpanAttribute(Attributes.cacheDuration);
        entityDescriptor.ValidUntil = source.GetDateTimeAttribute(Attributes.validUntil);
    }

    /// <summary>
    /// Read the child elements of the EntityDescriptor.
    /// </summary>
    /// <param name="source">Source data</param>
    /// <param name="entityDescriptor">Entity Descriptor to populate</param>
    protected virtual void ReadElements(XmlTraverser source, EntityDescriptor entityDescriptor)
    {
        source.MoveNext(false);

        if (source.ReadAndValidateOptionalSignature(
            TrustedSigningKeys, AllowedAlgorithms))
        {
            entityDescriptor.TrustLevel = source.TrustLevel;
            source.MoveNext(false);
        }

        if (source.HasName(Elements.Extensions, Namespaces.MetadataUri))
        {
            entityDescriptor.Extensions = ReadExtensions(source);
            source.MoveNext(false);
        }

        // Now we're at the actual role descriptors - or possibly an AffiliationDescriptor.
        bool wasRoleDescriptor = true; // Assume the best.
        do
        {
            if (source.EnsureNamespace(Namespaces.MetadataUri))
            {
                wasRoleDescriptor = TryReadRoleDescriptor(source, entityDescriptor);
            }
        } while (wasRoleDescriptor && source.MoveNext(true));

        // There can be more data after the role descriptors that we currently do not support, skip them.
        source.Skip();
    }
}