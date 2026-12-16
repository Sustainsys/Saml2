// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Bindings;
using Sustainsys.Saml2.Xml;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace Sustainsys.Saml2.Tests.Xml;

public class XmlHelperTests
{
    [Fact]
    public void CreateIdGivesNcName()
    {
        // For every possible initial encoding point (6 bits), the result
        // should be a valid NCName.
        for (int i = 0; i < 0xff; i += 0x4)
        {
            var bytes = new[] { (byte)(i << 8) };

            var actual = XmlHelpers.FormatId(bytes);

            // Returns input on success, throws on failure.
            XmlConvert.VerifyNCName(actual).Should().Be(actual);
        }

        // For every possible later encoding point (6 bits), the result
        // should be a valid NCName.
        for (byte i = 0; i < 0x40; i++)
        {
            var bytes = new[] { (byte)1, (byte)1, i };

            var actual = XmlHelpers.FormatId(bytes);

            // Returns input on success, throws on failure.
            XmlConvert.VerifyNCName(actual).Should().Be(actual);
        }
    }

    [Theory]
    [InlineData("<!DOCTYPE xxe [<!ENTITY metadata SYSTEM \"https://stubidp.sustainsys.com/Metadata\">]><x>&metadata;</x>")]
    [InlineData("<!DOCTYPE lolz [<!ENTITY lol1 \"lol\"><!ENTITY lol2 \"&lol1;&lol1;\">]><x>&lol2;</x>")]
    public void LoadXmlIgnoresXXE(string xml)
    {
        Action a = () => XmlHelpers.LoadXml(xml, 32);

        a.Should().Throw<XmlException>().WithMessage("DTD is prohibited*");
    }

    private static string Nested(int levels) =>
        String.Concat(Enumerable.Repeat("<a>", levels)) +
        String.Concat(Enumerable.Repeat("</a>", levels));

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(32)]
    public void LoadXml_DepthAtLimit_Loads(int maxDepth)
    {
        Action a = () => XmlHelpers.LoadXml(Nested(maxDepth), maxDepth);

        a.Should().NotThrow();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(32)]
    public void LoadXml_DepthOverLimit_Throws(int maxDepth)
    {
        Action a = () => XmlHelpers.LoadXml(Nested(maxDepth + 1), maxDepth);

        a.Should().Throw<XmlException>()
            .WithMessage("*exceeded*maximum*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void LoadXml_MaxDepthLessThanOne_Throws(int maxDepth)
    {
        Action a = () => XmlHelpers.LoadXml("<a/>", maxDepth);

        a.Should().Throw<ArgumentOutOfRangeException>()
            .WithMessage("maxDepth*zero*");
    }

    private static string RedirectUrl(string xml)
    {
        using var ms = new MemoryStream();
        using (var deflate = new DeflateStream(ms, CompressionMode.Compress))
        {
            deflate.Write(Encoding.UTF8.GetBytes(xml));
        }

        return "https://sp.example.com/acs?SAMLResponse="
        + Uri.EscapeDataString(Convert.ToBase64String(ms.ToArray()));
    }

    [Fact]
    public async Task UnBind_DefaultMaxXmlDepth_ThrowsWhenExceeded()
    {
        Func<Task> a = () => new HttpRedirectBinding().UnBindAsync(
            RedirectUrl(Nested(33)),
            new BindingOptions(),
            _ => throw new NotImplementedException());

        await a.Should().ThrowAsync<XmlException>()
            .WithMessage("*maximum of 32*");
    }

    [Fact]
    public async Task UnBind_MaxXmlDepth_UsesConfigured()
    {
        Func<Task> a = () => new HttpRedirectBinding().UnBindAsync(
            RedirectUrl(Nested(33)),
            new BindingOptions { MaxXmlDepth = 64 },
            _ => throw new NotImplementedException());

        await a.Should().NotThrowAsync();
    }
}