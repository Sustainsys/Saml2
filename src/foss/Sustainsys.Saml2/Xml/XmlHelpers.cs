// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Microsoft.AspNetCore.WebUtilities;
using Sustainsys.Saml2.Common;
using System.Security.Cryptography;
using System.Xml;

namespace Sustainsys.Saml2.Xml;

/// <summary>
/// Xml utilities
/// </summary>
public static class XmlHelpers
{
    /// <summary>
    /// Create a valid xs:ID
    /// </summary>
    /// <returns>Id as string</returns>
    public static string CreateId()
    {
        var bytes = RandomNumberGenerator.GetBytes(20);
        return FormatId(bytes);
    }

    // Split to separate function to enable testing of formatting.
    internal static string FormatId(byte[] bytes)
    {
        // Ensure starting char will be a letter.
        bytes[0] = (byte)(bytes[0] & 0x7F);

        return Base64UrlTextEncoder.Encode(bytes);
    }

    /// <summary>
    /// Get an Xml traverser for an XmlDocument
    /// </summary>
    /// <param name="xmlElement">Source XmlElement. Typically the document element</param>
    /// <returns>XmlTraverser located at DocumentElement</returns>
    public static XmlTraverser GetXmlTraverser(this XmlElement xmlElement)
        => new(xmlElement ?? throw new ArgumentException("DocumentElement cannot be null"));

    /// <summary>
    /// Sets an attribute if the value is not null.
    /// </summary>
    /// <param name="element">Element to set attribute on.</param>
    /// <param name="name">Name of attribute</param>
    /// <param name="value">String value. If null, no attribute is set/created</param>
    public static void SetAttributeIfValue(this XmlElement element, string name, string? value)
    {
        if (value != null)
        {
            element.SetAttribute(name, value);
        }
    }

    /// <summary>
    /// Sets a DateTimeUtc attribute in the correct format.
    /// </summary>
    /// <param name="element">Element to set attribute on.</param>
    /// <param name="name">Name of attribute</param>
    /// <param name="value">DateTimeUtc value.</param>
    public static void SetAttribute(this XmlElement element, string name, DateTimeUtc value)
    {
        element.SetAttribute(name, value.ToString());
    }

    /// <summary>
    /// Sets a DateTimeUtc attribute in the correct format, if the value is not null (HasValue)
    /// </summary>
    /// <param name="element">Element to set attribute on.</param>
    /// <param name="name">Name of attribute</param>
    /// <param name="value">DateTimeUtc value.</param>
    public static void SetAttributeIfValue(this XmlElement element, string name, DateTimeUtc? value)
    {
        if (value.HasValue)
        {
            element.SetAttribute(name, value.Value);
        }
    }

    /// <summary>
    /// Sets a TimeSpan attribute in the correct format.
    /// </summary>
    /// <param name="element">Element to set attribute on.</param>
    /// <param name="name">Name of attribute</param>
    /// <param name="value">TimeSpan value.</param>
    public static void SetAttribute(this XmlElement element, string name, TimeSpan value)
    {
        element.SetAttribute(name, XmlConvert.ToString(value));
    }

    /// <summary>
    /// Sets a TimeSpan attribute in the correct format, if the value is not null (HasValue)
    /// </summary>
    /// <param name="element">Element to set attribute on.</param>
    /// <param name="name">Name of attribute</param>
    /// <param name="value">TimeSpan value.</param>
    public static void SetAttributeIfValue(this XmlElement element, string name, TimeSpan? value)
    {
        if (value.HasValue)
        {
            element.SetAttribute(name, value.Value);
        }
    }

    /// <summary>
    /// Default max number of node levels (elements and text) the reader accepts.
    /// </summary>
    public const int MaxXmlDepth = 32;

    /// <summary>
    /// Creates an Xml document with good settings and load the supplied string into it.
    /// </summary>
    /// <param name="xml">Encoded xml string to load</param>
    /// <returns>XmlDocument</returns>
    public static XmlDocument LoadXml(string xml)
        => LoadXml(xml, MaxXmlDepth);

    /// <summary>
    /// Creates an Xml document with good settings and load the supplied string into it.
    /// </summary>
    /// <param name="xml">Encoded xml string to load</param>
    /// <param name="maxDepth">Maximum depth for the XML reader</param>
    /// <returns>XmlDocument</returns>
    public static XmlDocument LoadXml(string xml, int maxDepth)
    {
        using var xr = new DepthLimitingXmlTextReader(new StringReader(xml), maxDepth)
        {
            // Prohibit DTDs and disable external resolution, preventing XXE.
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };

        // We do preserve white space though, to not break signatures.
        var xd = new XmlDocument()
        {
            PreserveWhitespace = true,
            // XmlResolver is null by default, preventing XXE.
        };

        xd.Load(xr);

        return xd;
    }

    private sealed class DepthLimitingXmlTextReader : XmlTextReader
    {
        private readonly int maxDepth;

        public DepthLimitingXmlTextReader(StringReader reader, int maxDepth) : base(reader)
        {
            if (maxDepth < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDepth), "maxDepth must be greater than zero");
            }
            this.maxDepth = maxDepth;
        }

        public override bool Read()
        {
            var result = base.Read();

            if (base.Depth >= maxDepth)
            {
                throw new XmlException($"XML depth exceeded maximum of {maxDepth}", null, LineNumber, LinePosition);
            }

            return result;
        }
    }
}