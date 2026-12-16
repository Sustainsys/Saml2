// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using NSubstitute;
using Sustainsys.Saml2.Bindings;
using System.IO.Compression;
using System.Text;
using System.Xml;

namespace Sustainsys.Saml2.Tests.Bindings;

public class HttpRedirectBindingTests
{
    private const string Xml = "<xml><Foo><Bar>Gazonk</Bar></Foo></xml>";

    [Fact]
    public async Task Bind()
    {
        var xd = new XmlDocument();
        xd.LoadXml(Xml);

        var message = new OutboundSaml2Message
        {
            Name = "SamlRequest",
            Xml = xd.DocumentElement!,
            Destination = "https://example.com/destination",
            RelayState = "someRelayState",
            Binding = Constants.BindingUris.HttpRedirect
        };

        var subject = new HttpRedirectBinding();

        var httpResponse = Substitute.For<HttpResponse>();

        bool validated = false;

        httpResponse.Redirect(Arg.Do<string>(validateUrl));

        await subject.BindAsync(httpResponse, message);

        void validateUrl(string url)
        {
            url.Should().StartWith(message.Destination);

            Uri uri = new Uri(url);

            var query = uri.Query.TrimStart('?').Split("&");

            var expectedParam = $"{message!.Name}=";

            query[0].Should().StartWith(expectedParam);

            var value = query[0][expectedParam.Length..];

            using var inflated = new MemoryStream(Convert.FromBase64String(Uri.UnescapeDataString(value)));
            using var deflateStream = new DeflateStream(inflated, CompressionMode.Decompress);
            using var reader = new StreamReader(deflateStream);

            reader.ReadToEnd().Should().Be(Xml);

            query[1].Should().Be("RelayState=someRelayState");

            validated = true;
        }

        httpResponse.Received().Redirect(Arg.Any<string>());

        validated.Should().BeTrue();
    }
    private static string GetEncodedXml()
    {
        using var compressed = new MemoryStream();
        using (var deflateStream = new DeflateStream(compressed, CompressionLevel.Optimal))
        {
            using var writer = new StreamWriter(deflateStream);
            writer.Write(Xml);
        }

        return Uri.EscapeDataString(Convert.ToBase64String(compressed.ToArray()));
    }

    [Theory]
    [InlineData("POST", "?SamlRequest=xyz", false)]
    [InlineData("GET", "?SamlRequest=xyz", true)]
    [InlineData("GET", "?SamlResponse=xyz", true)]
    [InlineData("GET", "?Other=xyz", false)]
    public void CanUnbind(string method, string queryString, bool expected)
    {
        var subject = new HttpRedirectBinding();

        var httpRequest = Substitute.For<HttpRequest>();

        httpRequest.Method = method;
        httpRequest.Query = new QueryCollection(QueryHelpers.ParseQuery(queryString));

        subject.CanUnBind(httpRequest).Should().Be(expected);
    }

    [Theory]
    [InlineData(Constants.SamlRequest, null)]
    [InlineData(Constants.SamlResponse, null)]
    [InlineData("Invalid", "SAMLResponse or SAMLRequest parameter not found")]
    [InlineData("SAMLRequest=x&SAMLResponse", "Duplicate message parameters*")]
    [InlineData("SAMLRequest=x&SAMLRequest", "Duplicate message parameters found*")]
    [InlineData("SAMLResponse=x&SAMLRequest", "Duplicate message parameters found: SAMLResponse, SAMLRequest")]
    [InlineData("RelayState=x&SAMLRequest", "Duplicate RelayState parameters found")]
    public async Task UnBind_String(string messageName, string? expectedException)
    {
        var encoded = GetEncodedXml();

        var url = $"https://idp.example.com/sso?{messageName}={encoded}&RelayState=xyz123";

        var subject = new HttpRedirectBinding();

        var xd = new XmlDocument();
        xd.LoadXml(Xml);

        InboundSaml2Message expected = new()
        {
            Destination = "https://idp.example.com/sso",
            Name = messageName,
            RelayState = "xyz123",
            Xml = xd.DocumentElement!,
            Binding = Constants.BindingUris.HttpRedirect
        };

        bool caughtException = false;
        Saml2Message actual = default!;
        try
        {
            actual = await subject.UnBindAsync(url, new BindingOptions(), x => Task.FromResult(new Saml2Entity()));
        }
        catch (Exception ex)
        {
            caughtException = true;
            ex.Message.Should().Match(expectedException);
        }

        if (!caughtException)
        {
            expectedException.Should().BeNull();
            actual.Should().BeEquivalentTo(expected);
        }
    }

    [Fact]
    public async Task Unbind_String_MessageMaxLength()
    {
        var encoded = GetEncodedXml();

        var url = $"https://idp.example.com/sso?SAMLRequest={encoded}";

        var subject = new HttpRedirectBinding();

        var xd = new XmlDocument();
        xd.LoadXml(Xml);

        BindingOptions bindingOptions = new()
        {
            MaxMessageSize = 10
        };

        await subject.Invoking(
            s => s.UnBindAsync(url, bindingOptions, x => Task.FromResult(new Saml2Entity())))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Maximum*decompressed*");
    }

    [Fact]
    public async Task Unbind_String_RelayStateMaxLength()
    {
        var encoded = GetEncodedXml();

        var url = $"https://idp.example.com/sso?SAMLRequest={encoded}&RelayState=ABC123";

        var subject = new HttpRedirectBinding();

        var xd = new XmlDocument();
        xd.LoadXml(Xml);

        BindingOptions bindingOptions = new()
        {
            MaxRelayStateSize = 2
        };

        await subject.Invoking(
            s => s.UnBindAsync(url, bindingOptions, x => Task.FromResult(new Saml2Entity())))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("RelayState*length*exceeds*");
    }

    private static string Nested(int levels) =>
       String.Concat(Enumerable.Repeat("<a>", levels)) +
       String.Concat(Enumerable.Repeat("</a>", levels));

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