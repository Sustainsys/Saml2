// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Saml;
using Sustainsys.Saml2.Xml;
using System.Xml;
using static Sustainsys.Saml2.Constants;

namespace Sustainsys.Saml2.Serialization;

public partial class SamlXmlReader
{
    // Don't know yet if we need this to be public or not, so keep it internal
    // to allow tests to use it.
    internal ReadResult<Assertion> ReadAssertion(XmlElement xmlElement)
    {
        Assertion assertion = default!;
        var source = new XmlTraverser(xmlElement);

        if (source.EnsureName(Elements.Assertion, Namespaces.SamlUri))
        {
            assertion = ReadAssertion(source);
            source.MoveNext(true);
        }

        return ReadResult<Assertion>.Create(assertion, source);
    }

    /// <summary>
    /// Read an <see cref="Assertion"/>
    /// </summary>
    /// <param name="source">Xml Traverser to read from</param>
    protected virtual Assertion ReadAssertion(XmlTraverser source)
    {
        var assertion = Create<Assertion>();

        ReadAttributes(source, assertion);
        ReadElements(source.GetChildren(), assertion);

        return assertion;
    }

    /// <summary>
    /// Read attributes of an assertion
    /// </summary>
    /// <param name="source">Xml Traverser to read from</param>
    /// <param name="assertion"></param>
    protected virtual void ReadAttributes(XmlTraverser source, Assertion assertion)
    {
        assertion.Id = source.GetRequiredAttribute(Attributes.ID);
        assertion.IssueInstant = source.GetRequiredDateTimeAttribute(Attributes.IssueInstant);
        assertion.Version = source.GetRequiredAttribute(Attributes.Version);
    }

    /// <summary>
    /// Read elements of an assertion
    /// </summary>
    /// <param name="source"></param>
    /// <param name="assertion"></param>
    protected virtual void ReadElements(XmlTraverser source, Assertion assertion)
    {
        source.MoveNext(false);

        if (source.EnsureName(Elements.Issuer, Namespaces.SamlUri))
        {
            assertion.Issuer = ReadNameId(source);
            source.MoveNext(false);
        }

        (var trustedSigningKeys, var allowedHashAlgorithms) =
            GetSignatureValidationParametersFromIssuer(source, assertion.Issuer);

        if (source.ReadAndValidateOptionalSignature(trustedSigningKeys, allowedHashAlgorithms))
        {
            source.MoveNext(false);
        }
        // Set this regardles if a signature was read - the TrustLevel could be inherited
        // from a signature on the enclosing Response.
        assertion.TrustLevel = source.TrustLevel;

        if (source.EnsureName(Elements.Subject, Namespaces.SamlUri))
        {
            assertion.Subject = ReadSubject(source);
            source.MoveNext(true);
        }

        if (source.HasName(Elements.Conditions, Namespaces.SamlUri))
        {
            assertion.Conditions = ReadConditions(source);
            source.MoveNext(true);
        }

        if (source.HasName(Elements.Advice, Namespaces.SamlUri))
        {
            // We're not supporting Advice
            source.IgnoreChildren();
            source.MoveNext(true);
        }

        if (source.HasName(Elements.AuthnStatement, Namespaces.SamlUri))
        {
            assertion.AuthnStatement = ReadAuthnStatement(source);
            source.MoveNext(true);
        }

        if (source.HasName(Elements.AuthzDecisionStatement, Namespaces.SamlUri))
        {
            // Not supporting AuthzDecisionStatement, skip it
            source.IgnoreChildren();
            source.MoveNext(true);
        }

        if (source.HasName(Elements.AttributeStatement, Namespaces.SamlUri))
        {
            ReadAttributeStatements(source, assertion);
            source.MoveNext(true);
        }
    }

    /// <summary>
    /// Read the contents of an AttributeStatement
    /// </summary>
    /// <param name="source">Xml Traverser to read from</param>
    /// <param name="assertion">Assertion to add the attributes to</param>
    protected virtual void ReadAttributeStatements(XmlTraverser source, Assertion assertion)
    {
        var attributes = source.GetChildren();

        if (attributes.MoveNext(false))
        {
            do
            {
                if (attributes.EnsureName(Elements.Attribute, Namespaces.SamlUri))
                {
                    assertion.Attributes.Add(ReadAttribute(attributes));
                }
            } while (attributes.MoveNext(true));
        }
    }
}