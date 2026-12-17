// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Sustainsys.Saml2.Xml;
using System.Buffers;
using System.IO.Compression;
using System.Xml;

namespace Sustainsys.Saml2.Bindings;

/// <summary>
/// Redirect binding implementation
/// </summary>
public interface IHttpRedirectBinding : IFrontChannelBinding
{
    /// <summary>
    /// Unbind from a URL.
    /// </summary>
    /// <param name="url">Url to unbind from</param>
    /// <param name="bindingOptions">Binding options to use</param>
    /// <param name="getSaml2Entity">Func that returns Identity provider from an entity id</param>
    /// <returns>Unbound message</returns>
    Task<InboundSaml2Message> UnBindAsync(
        string url,
        BindingOptions bindingOptions,
        Func<string, Task<Saml2Entity>> getSaml2Entity);
}

/// <summary>
/// Saml2 Http Redirect Binding
/// </summary>
public class HttpRedirectBinding : FrontChannelBinding, IHttpRedirectBinding
{
    /// <summary>
    /// Constructor
    /// </summary>
    public HttpRedirectBinding() : base(Constants.BindingUris.HttpRedirect) { }

    private static readonly string[] messageNames = [Constants.SamlRequest, Constants.SamlResponse];

    /// <inheritdoc/>
    public override bool CanUnBind(HttpRequest httpRequest)
        => httpRequest.Method == "GET"
        && messageNames.Any(httpRequest.Query.ContainsKey);

    /// <inheritdoc/>
    public virtual Task<InboundSaml2Message> UnBindAsync(
        string url,
        BindingOptions bindingOptions,
        Func<string, Task<Saml2Entity>> getSaml2Entity)
    {
        var uri = new Uri(url);
        var query = new QueryStringEnumerable(uri.Query);

        string? messageName = null;
        string? message = null;
        string? relayState = null;

        foreach (var param in query)
        {
            // Simplicity is more important than performance here.
            var encodedName = param.EncodedName.ToString();

            // The standard is specific about the naming and they should never be
            // encoded. So let's find encoded only.
            if (encodedName == Constants.SamlResponse
                || encodedName == Constants.SamlRequest)
            {
                if (messageName != null)
                {
                    throw new InvalidOperationException($"Duplicate message parameters found: {messageName}, {encodedName}");
                }

                messageName = encodedName;
                message = param.DecodeValue().ToString();
            }

            if (encodedName == Constants.RelayState)
            {
                if (relayState != null)
                {
                    throw new InvalidOperationException("Duplicate RelayState parameters found");
                }

                relayState = param.DecodeValue().ToString();

                if (relayState.Length > bindingOptions.MaxRelayStateSize)
                {
                    throw new InvalidOperationException($"RelayState length {relayState.Length} exceeds maximum permitted length of {bindingOptions.MaxRelayStateSize} " +
                        $"Change BindingOptions to allow larger RelayState.");
                }
            }
        }

        if (messageName == null || message == null)
        {
            throw new InvalidOperationException("SAMLResponse or SAMLRequest parameter not found");
        }

        var xd = XmlHelpers.LoadXml(Inflate(message, bindingOptions), bindingOptions.MaxXmlDepth);

        return Task.FromResult(new InboundSaml2Message()
        {
            // We're not supporting destinations containing a query string.
            Destination = uri.Scheme + "://" + uri.Host + uri.AbsolutePath,
            Name = messageName,
            RelayState = relayState,
            Xml = xd.DocumentElement!,
            Binding = Identifier
        });
    }

    /// <inheritdoc/>    
    protected override Task<InboundSaml2Message> DoUnBindAsync(
        HttpRequest httpRequest,
        BindingOptions bindingOptions,
        Func<string, Task<Saml2Entity>> getSaml2Entity) =>
        UnBindAsync(
            $"{httpRequest.Scheme}://{httpRequest.Host}{httpRequest.PathBase}{httpRequest.Path}{httpRequest.QueryString.Value}",
            bindingOptions,
            getSaml2Entity);

    /// <inheritdoc/>
    protected override Task DoBindAsync(HttpResponse httpResponse, OutboundSaml2Message message)
    {
        var queryString = GetQueryString(message);

        var location = $"{message.Destination}{queryString}";

        httpResponse.Redirect(location);

        return Task.CompletedTask;
    }

    /// <summary>
    /// Gets the query string with the message.
    /// </summary>
    /// <param name="message">Saml2 message</param>
    /// <returns>Query string contents as string</returns>
    /// <remarks>This method is convenient to use from tests, but should probably not be used in produciton code</remarks>
    public static string GetQueryString(Saml2Message message)
    {
        var xmlString = message.Xml.OuterXml;
        var encoded = Deflate(xmlString);

        return $"?{message.Name}={encoded}&RelayState={message.RelayState}";
    }

    private static string Deflate(string source)
    {
        using var compressed = new MemoryStream();
        using (var deflateStream = new DeflateStream(compressed, CompressionLevel.Optimal))
        {
            using var writer = new StreamWriter(deflateStream);
            writer.Write(source);
        }

        return Uri.EscapeDataString(Convert.ToBase64String(compressed.ToArray()));
    }

    private static string Inflate(string source, BindingOptions bindingOptions)
    {
        var compressedBytes = Convert.FromBase64String(Uri.UnescapeDataString(source));

        using var compressed = new MemoryStream(compressedBytes);
        using var deflateStream = new ReadLimitedDeflateStream(
            compressed, CompressionMode.Decompress, bindingOptions.MaxMessageSize);
        var reader = new StreamReader(deflateStream);

        return reader.ReadToEnd();
    }
}