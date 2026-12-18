// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Saml;
using Sustainsys.Saml2.Xml;
using static Sustainsys.Saml2.Constants;

namespace Sustainsys.Saml2.Serialization;

public partial class SamlXmlReader
{
    /// <summary>
    /// Read a NameId
    /// </summary>
    /// <param name="source">Xml Traverser to read from</param>
    /// <returns>NameId</returns>
    protected virtual NameId ReadNameId(XmlTraverser source)
    {
        var result = Create<NameId>();

        ReadAttributes(source, result);
        ReadElements(source, result);

        return result;
    }

    /// <summary>
    /// Read the Format attribute of the NameId element.
    /// </summary>
    /// <param name="source">Xml Traverser to read from</param>
    /// <param name="nameId">NameId to populate</param>
    protected virtual void ReadAttributes(XmlTraverser source, NameId nameId)
    {
        nameId.Format = source.GetAbsoluteUriAttribute(Attributes.Format);
    }

    /// <summary>
    /// Read the text value of the NameId element.
    /// </summary>
    /// <param name="source">Xml Traverser to read from</param>
    /// <param name="nameId">NameId to populate</param>
    protected virtual void ReadElements(XmlTraverser source, NameId nameId)
    {
        nameId.Value = source.GetTextContents();
    }
}