// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Saml;
using Sustainsys.Saml2.Samlp;
using Sustainsys.Saml2.Serialization;
using Sustainsys.Saml2.Tests.Helpers;
using Sustainsys.Saml2.Xml;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace Sustainsys.Saml2.Tests.Serialization;

partial class SamlXmlReaderTests
{
    [Fact]
    public void ReadResponse_MinimalErrorRequester()
    {
        var source = GetXmlElement();

        var subject = new SamlXmlReader();

        var actual = subject.ReadResponse(source, TrustLevel.None)
            .EnsureSuccess();

        var expected = new Response()
        {
            Id = "x123",
            IssueInstant = new(2023, 10, 14, 13, 46, 32),
            Status = new()
            {
                StatusCode = new()
                {
                    Value = Constants.StatusCodes.Requester
                },
            }
        };

        actual.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public void ReadResponse_NestedStatusCode_SubStatusCode()
    {
        var source = GetXmlElement();

        var subject = new SamlXmlReader();

        var actual = subject.ReadResponse(source, TrustLevel.None)
            .EnsureSuccess();

        var expected = new Response()
        {
            Id = "x123",
            IssueInstant = new(2023, 10, 14, 13, 46, 32),
            Status = new()
            {
                StatusCode = new()
                {
                    Value = Constants.StatusCodes.Requester,
                    SubStatusCode = new()
                    {
                        Value = Constants.StatusCodes.AuthnFailed,
                        SubStatusCode = new()
                        {
                            Value = "urn:oasis:names:tc:SAML:2.0:status:SecondaryStatus"
                        }
                    }
                },
            }
        };

        actual.Should().BeEquivalentTo(expected);
    }

    [Theory]
    [InlineData("./@ID", ErrorReason.MissingAttribute)]
    [InlineData("./@Version", ErrorReason.MissingAttribute)]
    [InlineData("./@IssueInstant", ErrorReason.MissingAttribute)]
    [InlineData("./samlp:Status", ErrorReason.MissingElement)]
    [InlineData("./samlp:Status/samlp:StatusCode", ErrorReason.MissingElement)]
    [InlineData("./samlp:Status/samlp:StatusCode/@Value", ErrorReason.MissingAttribute)]
    public void ReadResponse_MissingMandatory(string removeXPath, ErrorReason expectedError)
    {
        var source = GetXmlElement(nameof(ReadResponse_MinimalErrorRequester));

        var deleteNode = source.SelectSingleNode(removeXPath, source.GetNsMgr());

        if (deleteNode is XmlAttribute attribute)
        {
            attribute.OwnerElement!.RemoveAttributeNode(attribute);
        }
        else
        {
            deleteNode!.ParentNode!.RemoveChild(deleteNode);
        }

        var subject = new SamlXmlReader();

        subject.ReadResponse(source, TrustLevel.None)
            .EnsureFailure()
            .WithErrors(expectedError);
    }

    // Test that a response with all optional content present in the Response can be read. This doesn't
    // mean that we actually read everything, a lot of rarely used stuff is just ignored (for now)
    [Fact]
    public void ReadResponse_CanReadCompleteResponse()
    {
        var source = GetXmlElement();
        source.Sign(
            TestData.Certificate, source[Constants.Elements.Issuer, Constants.Namespaces.SamlUri]!);

        var subject = new SamlXmlReader();

        var actual = subject.ReadResponse(source, TrustLevel.None);

        var expected = new Response
        {
            Id = "x123",
            InResponseTo = "x789",
            Version = "2.0",
            IssueInstant = new(2023, 10, 14, 13, 46, 32),
            Destination = "https://sp.example.com/Saml2/Acs",
            Issuer = new()
            {
                Value = "https://idp.example.com/Metadata",
                Format = "urn:oasis:names:tc:SAML:1.1:nameid-format:entity",
            },
            Status = new()
            {
                StatusCode = new()
                {
                    Value = Constants.StatusCodes.Success
                }
            },
            Extensions = new(),
            Assertions =
            {
                new()
                {
                    Version = "2.42",
                    Id = "_0f9174fb-a286-43cf-93c8-197dfc6c58d2",
                    IssueInstant = new(2024,02,12,13,00,53),
                    Issuer = "https://idp.example.com/Metadata",
                    Subject = new()
                    {
                        NameId = new() {
                            Value ="x123456",
                            Format = "urn:oasis:names:tc:SAML:1.1:nameid-format:unspecified"
                        },
                        SubjectConfirmation = new()
                        {
                            Method = "urn:oasis:names:tc:SAML:2.0:cm:bearer",
                            SubjectConfirmationData = new()
                            {
                                NotOnOrAfter = new(2024,02,12,13,02,53),
                                Recipient = "https://sp.example.com/Saml2/Acs"
                            }
                        }
                    },
                    Conditions = new()
                    {
                        AudienceRestrictions =
                        {
                            new()
                            {
                                Audiences = { "https://sp.example.com/Saml2" }
                            }
                        }
                    },
                    AuthnStatement = new()
                    {
                        AuthnInstant = new(2024,2,12,13,0,53),
                        SessionIndex = "42",
                        AuthnContext = new()
                        {
                            AuthnContextClassRef = "urn:oasis:names:tc:SAML:2.0:ac:classes:unspecified"
                        }
                    },
                    Attributes = { { "organisation", "Sustainsys AB"} }
                }
            }
        };

        actual.EnsureSuccess().Should().BeEquivalentTo(expected);
    }

    [Fact]
    public void ReadResponse_SignedWithoutIssuerFails()
    {
        // Profiles 4.1.4.2: If the <Response> message is signed or if an enclosed assertion is
        // encrypted, then the <Issuer> element MUST be present.

        var source = GetXmlElement(nameof(ReadResponse_MinimalErrorRequester));

        source.Sign(TestData.Certificate);

        // We don't have any helper method to insert the signature first, just move the node.
        var signatureNode = source["Signature", SignedXml.XmlDsigNamespaceUrl]!;
        source.RemoveChild(signatureNode);
        source.InsertBefore(signatureNode, source.FirstChild!);

        var subject = new SamlXmlReader();

        subject.ReadResponse(source, TrustLevel.None)
            .EnsureFailure()
            .WithErrors(ErrorReason.MissingElement);
    }

    [Theory]
    [InlineData("")]
    [InlineData("status/Responder")]
    public void ReadResponse_StatusCodeEmptyOrNotAbsolute(string value)
    {
        var source = GetXmlElement(nameof(ReadResponse_MinimalErrorRequester));
        var statusCode = (XmlElement)source.SelectSingleNode("//samlp:StatusCode", source.GetNsMgr())!;
        statusCode.SetAttribute("Value", value);

        var subject = new SamlXmlReader();

        subject.ReadResponse(source, TrustLevel.None)
            .EnsureFailure()
            .WithErrors(ErrorReason.NotAbsoluteUri);
    }

    [Fact]
    public void ReadResponse_NestedStatusCode_TwoLevels()
    {
        var source = GetXmlElement(nameof(ReadResponse_NestedStatusCode_SubStatusCode));
        var subSatusCode = source.SelectSingleNode("./samlp:Status/samlp:StatusCode/samlp:StatusCode/samlp:StatusCode", source.GetNsMgr());
        subSatusCode!.ParentNode!.RemoveChild(subSatusCode);

        var subject = new SamlXmlReader();

        var actual = subject.ReadResponse(source, TrustLevel.None)
            .EnsureSuccess();

        var expected = new StatusCode
        {
            Value = Constants.StatusCodes.Requester,
            SubStatusCode = new()
            {
                Value = Constants.StatusCodes.AuthnFailed
            }
        };

        actual.Status.StatusCode.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public void ReadResponse_NestedStatusCode_ThreeLevels()
    {
        var source = GetXmlElement(nameof(ReadResponse_NestedStatusCode_SubStatusCode));
        var subject = new SamlXmlReader();

        var actual = subject.ReadResponse(source, TrustLevel.None)
            .EnsureSuccess();

        var expected = new StatusCode
        {
            Value = Constants.StatusCodes.Requester,
            SubStatusCode = new()
            {
                Value = Constants.StatusCodes.AuthnFailed,
                SubStatusCode = new()
                {
                    Value = "urn:oasis:names:tc:SAML:2.0:status:SecondaryStatus"
                }
            }
        };

        actual.Status.StatusCode.Should().BeEquivalentTo(expected);
    }
}