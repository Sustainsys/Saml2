// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Saml;
using Sustainsys.Saml2.Xml;
using static Sustainsys.Saml2.Constants;

namespace Sustainsys.Saml2.Serialization;

public partial class SamlXmlReader
{
    /// <summary>
    /// Read an Attribute
    /// </summary>
    /// <param name="source">Xml Traverser to read from</param>
    /// <returns>Attribute</returns>
    protected SamlAttribute ReadAttribute(XmlTraverser source)
    {
        var attribute = Create<SamlAttribute>();

        ReadAttributes(source, attribute);
        ReadElements(source.GetChildren(), attribute);

        return attribute;
    }

    /// <summary>
    /// Read attributes of a SamlAttribute
    /// </summary>
    /// <param name="source">Source data</param>
    /// <param name="attribute">Attribute to populate</param>
    protected virtual void ReadAttributes(XmlTraverser source, SamlAttribute attribute)
    {
        attribute.Name = source.GetRequiredAttribute(Attributes.Name);
    }

    /// <summary>
    /// Read elements of a Saml attribute.
    /// </summary>
    /// <param name="source">Source data</param>
    /// <param name="attribute">Attribute to populate</param>
    protected virtual void ReadElements(XmlTraverser source, SamlAttribute attribute)
    {
        while (source.MoveNext(true))
        {
            if (source.EnsureName(Elements.AttributeValue, Namespaces.SamlUri))
            {
                attribute.Values.Add(ReadAttributeValue(source));
            }
        }
    }

    /// <summary>
    /// Reads the contents of an AttributeValue
    /// </summary>
    /// <param name="source">XML traverser positioned at the AttributeValue</param>
    /// <returns>The value, or null if xsi:nil is true</returns>
    protected virtual string? ReadAttributeValue(XmlTraverser source)
    {
        var isNull = source.GetBoolAttribute(Attributes.nil, Namespaces.XsiUri);

        if (isNull.HasValue && isNull.Value)
        {
            return null;
        }

        return source.GetTextContents();
    }
}