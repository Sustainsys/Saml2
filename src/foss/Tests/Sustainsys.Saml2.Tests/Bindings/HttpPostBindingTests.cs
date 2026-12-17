// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using NSubstitute;
using Sustainsys.Saml2.Bindings;
using Sustainsys.Saml2.Xml;
using System.IO.Pipelines;
using System.Text;
using System.Xml;
using static Sustainsys.Saml2.Tests.Xml.NestedXml;

namespace Sustainsys.Saml2.Tests.Bindings;

public class HttpPostBindingTests
{
    [Fact]
    public void Uri()
    {
        new HttpPostBinding().Identifier.Should().Be("urn:oasis:names:tc:SAML:2.0:bindings:HTTP-POST");
    }

    [Fact]
    public void CanUnbind_RejectsGet()
    {
        var request = Substitute.For<HttpRequest>();
        request.Method = "GET";

        // Shouldn't happen on GET, but it's a test so let's be weird.
        request.Form = new FormCollection(new()
        {
            { "SAMLRequest", "foo" }
        });

        var subject = new HttpPostBinding();
        subject.CanUnBind(request).Should().BeFalse();
    }

    [Theory]
    [InlineData("SAMLRequest", true)]
    [InlineData("SAMLResponse", true)]
    [InlineData("id_token", false)] // Naahh... that would be OIDC
    public void CanUnbind_Accepts(string formKey, bool expected)
    {
        var request = Substitute.For<HttpRequest>();
        request.Method = "POST";
        request.Form = new FormCollection(new()
        {
            { formKey, "foo" }
        });

        var subject = new HttpPostBinding();
        subject.CanUnBind(request).Should().Be(expected);
    }

    [Theory]
    [InlineData("SAMLRequest")]
    [InlineData("SAMLResponse")]
    public async Task Unbind(string messageName)
    {
        var request = Substitute.For<HttpRequest>();
        request.PathBase = "/subdir";
        request.Path = "/Saml2/Acs";
        request.Method = "POST";
        request.Form = new FormCollection(new()
        {
            { messageName, "PHhtbD48YS8+PC94bWw+" },
            { "RelayState", "ABC123" }
        });

        var subject = new HttpPostBinding();

        Func<string, Task<Saml2Entity>> getEntity = str =>
            Task.FromResult<Saml2Entity>(new IdentityProvider());

        var actual = await subject.UnBindAsync(request, new BindingOptions(), getEntity);

        var xd = new XmlDocument();
        xd.LoadXml("<xml><a/></xml>");

        InboundSaml2Message expected = new()
        {
            Destination = "/subdir/Saml2/Acs",
            Name = messageName,
            RelayState = "ABC123",
            Xml = xd.DocumentElement!,
            Binding = Constants.BindingUris.HttpPOST
        };

        actual.Should().BeEquivalentTo(expected);
    }


    [Fact]
    public async Task Unbind_Checks_ResponseMaxLength()
    {
        var request = Substitute.For<HttpRequest>();
        request.PathBase = "/subdir";
        request.Path = "/Saml2/Acs";
        request.Method = "POST";
        request.Form = new FormCollection(new()
        {
            { "SAMLResponse", "PHhtbD48YS8+PGI+PGFhYWFhYWFhYWFhYWEvPjwvYj48L3htbD4=" },
        });

        var subject = new HttpPostBinding();

        Func<string, Task<Saml2Entity>> getEntity = str =>
            Task.FromResult<Saml2Entity>(new IdentityProvider());

        BindingOptions bd = new()
        {
            MaxMessageSize = 10
        };

        await subject.Invoking(b => b.UnBindAsync(request, bd, getEntity))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("Encoded*");
    }

    [Fact]
    public async Task Unbind_Checks_RelayStateMaxLength()
    {
        var request = Substitute.For<HttpRequest>();
        request.PathBase = "/subdir";
        request.Path = "/Saml2/Acs";
        request.Method = "POST";
        request.Form = new FormCollection(new()
        {
            { "SAMLResponse", "PHhtbD48YS8+PC94bWw+" },
            { "RelayState", "ABC123" }
        });

        var subject = new HttpPostBinding();

        Func<string, Task<Saml2Entity>> getEntity = str =>
            Task.FromResult<Saml2Entity>(new IdentityProvider());

        BindingOptions bd = new()
        {
            MaxRelayStateSize = 5
        };

        await subject.Invoking(b => b.UnBindAsync(request, bd, getEntity))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("RelayState length*");
    }

    [Fact]
    public async Task Unbind_BothResponseAndRequest()
    {
        var request = Substitute.For<HttpRequest>();
        request.Path = "/Saml2/Acs";
        request.Method = "POST";
        request.Form = new FormCollection(new()
        {
            { "SAMLResponse", "PHhtbD48Yi8+PC94bWw+" },
            { "SAMLRequest", "PHhtbD48YS8+PC94bWw+" },
            { "RelayState", "ABC123" }
        });

        var subject = new HttpPostBinding();

        Func<string, Task<Saml2Entity>> getEntity = str =>
            Task.FromResult<Saml2Entity>(new IdentityProvider());

        await subject.Invoking(s => s.UnBindAsync(request, new BindingOptions(), getEntity))
            .Should().ThrowAsync<ArgumentException>().WithMessage("*both*");
    }

    [Fact]
    public async Task Bind()
    {
        var subject = new HttpPostBinding();

        HttpContext httpContext = new DefaultHttpContext();
        httpContext.Response.Body = new MemoryStream();

        OutboundSaml2Message msg = new()
        {
            Xml = XmlHelpers.LoadXml("<x />", 32).DocumentElement!,
            Binding = "uri:ignored",
            Destination = "https://destination.example.com",
            Name = "WHATEVERNAME",
            RelayState = "Foo&\"Bar\""
        };

        await subject.BindAsync(httpContext.Response, msg);

        httpContext.Response.Body.Position = 0;
        using var reader = new StreamReader(httpContext.Response.Body);

        var html = reader.ReadToEnd();

        html.Should().Contain("name=\"WHATEVERNAME\" value=\"PHggLz4=\"");
        html.Should().Contain("name=\"RelayState\" value=\"Foo&amp;&quot;Bar&quot;\"");
    }

    private static HttpRequest PostRequest(string xml)
    {
        var request = Substitute.For<HttpRequest>();
        request.Method = "POST";
        request.ContentType = "application/x-www-form-urlencoded";
        request.Form = new FormCollection(new Dictionary<string, StringValues>
        {
            ["SAMLResponse"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(xml))
        });

        return request;
    }

    [Fact]
    public async Task UnBind_DefaultMaxXmlDepth_ThrowsWhenExceeded()
    {
        Func<Task> a = () => new HttpPostBinding().UnBindAsync(
            PostRequest(Create(33)),
            new BindingOptions(),
            _ => throw new NotImplementedException());

        await a.Should().ThrowAsync<XmlException>()
            .WithMessage("*maximum of 32*");
    }

    [Fact]
    public async Task UnBind_MaxXmlDepth_UsesConfigured()
    {
        Func<Task> a = () => new HttpPostBinding().UnBindAsync(
            PostRequest(Create(33)),
            new BindingOptions { MaxXmlDepth = 64 },
            _ => throw new NotImplementedException());

        await a.Should().NotThrowAsync();
    }
}