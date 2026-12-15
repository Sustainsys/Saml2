// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

using Sustainsys.Saml2.Common;
using Sustainsys.Saml2.Saml;
using System.Diagnostics;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;

namespace Sustainsys.Saml2.Xml;

/// <summary>
/// Traverser to navigate an Xml document. This is essentially a replacement for the XmlNodeReader
/// with the difference that this keeps access to the underlying XmlDocument available. When handling
/// data that contains XmlSignatures it is necessary to be able to read parts of the documents and look up
/// references to the signed elements. That is not possible with a simple forward-only XmlReader. The
/// EnvelopedSignatureReader of the Microsoft.IdentityModel.Xml library is just too complex and error
/// prone in my opinion, I prefer using the SignedXml implementation for signature handling.
/// </summary>
[DebuggerDisplay("{RootNode.Name,nq}/{CurrentNode?.Name,nq}")]
public class XmlTraverser
{
    /// <summary>
    /// Errors encountered so far during the traversal.
    /// </summary>
    public List<Error> Errors { get; }

    /// <summary>
    /// Trust level of the currently read data. Is set/updated when a signature
    /// is read/validated.
    /// </summary>
    public TrustLevel TrustLevel { get; private set; }

    /// <summary>
    /// First Node to move to if current is null because it is before start.
    /// </summary>
    private XmlNode? firstNode;

    /// <summary>
    /// Keep parent node around to enable error reporting.
    /// </summary>
    private readonly XmlTraverser? parent;

    /// <summary>
    /// Are the children of the current node handled?
    /// </summary>
    private bool childrenHandled;

    internal XmlNode? RootNode { get; set; }

    /// <summary>
    /// The current node being processed.
    /// </summary>
    public XmlNode? CurrentNode { get; private set; }

    /// <summary>
    /// Ctor
    /// </summary>
    /// <param name="rootNode">Root node for this traverser</param>
    /// <param name="trustLevel">Inherited trust level, e.g. if transport is validated</param>
    public XmlTraverser(XmlNode rootNode, TrustLevel trustLevel = TrustLevel.None)
    {
        RootNode = rootNode;
        CurrentNode = rootNode;
        childrenHandled = !rootNode.HasChildNodes;
        Errors = [];

        TrustLevel = trustLevel & ~TrustLevel.HasSignature;
    }

    /// <summary>
    /// Ctor used when processing child nodes.
    /// </summary>
    /// <param name="parent">Parent node to process children for.</param>
    /// <param name="errors">Errors collection</param>
    private XmlTraverser(XmlTraverser parent, List<Error> errors)
    {
        this.parent = parent;
        firstNode = parent.CurrentNode!.FirstChild;
        Errors = errors;
        TrustLevel = parent.TrustLevel & ~TrustLevel.HasSignature;

        // Initial position is *before* first node, so there
        // are no children to handle on this position.
        childrenHandled = true;
    }

    private void AddError(ErrorReason reason, string message, string? localName = null, string? stringValue = null)
    {
        Errors.Add(new(reason, localName ?? CurrentNode!.LocalName, CurrentNode, message)
        {
            StringValue = stringValue
        });
    }

    /// <summary>
    /// Ensures that it's done and safe to create a result.
    /// </summary>
    public void EnsureDone()
    {
        if (parent != null)
        {
            throw new InvalidOperationException("Createresult can only be called from the root traverser.");
        }

        if (CurrentNode != null)
        {
            throw new InvalidOperationException("Before completing the traversal, call MoveNext to move past the root element. The root element must also be marked as completely processed for the child processing detection to work.");
        }

        if (RootNode == null)
        {
            throw new NullReferenceException("RootNode shouldn't be null here");
        }
    }

    /// <summary>
    /// Creates an XML traverser for the child elements of the current node, keeping
    /// the same error list as the current traverser.
    /// </summary>
    /// <returns>XmlTraverser</returns>
    public XmlTraverser GetChildren() => new(this, Errors);

    /// <summary>
    /// If the current node is a signature node, read and validate it 
    /// </summary>
    /// <param name="trustedSigningKeys">Signing keys trusted when validating the signature. If null, nothing is done.</param>
    /// <param name="allowedAlgorithms">Allowed hash algorithms.</param>
    /// <returns>True if there was a signature node.</returns>
    public bool ReadAndValidateOptionalSignature(
        IEnumerable<SigningKey>? trustedSigningKeys = null,
        IEnumerable<string>? allowedAlgorithms = null)
    {
        if (CurrentNode != null
            && CurrentNode.LocalName == "Signature"
            && CurrentNode.NamespaceURI == SignedXml.XmlDsigNamespaceUrl)
        {
            childrenHandled = true;

            if (trustedSigningKeys != null
                && trustedSigningKeys.Any())
            {
                ArgumentNullException.ThrowIfNull(allowedAlgorithms);
                ReadAndValidateSignature(trustedSigningKeys, allowedAlgorithms);
            }

            return true;
        }

        return false;
    }

    // Private worker method, assumes we've already validated current node is a signature.
    private void ReadAndValidateSignature(
        IEnumerable<SigningKey> trustedSigningKeys,
        IEnumerable<string> allowedHashAlgorithms)
    {
        var (error, workingKey) = ((XmlElement)CurrentNode!)
            .VerifySignature(trustedSigningKeys, allowedHashAlgorithms);

        if (!string.IsNullOrEmpty(error))
        {
            AddError(ErrorReason.SignatureFailure, error);
        }

        if (workingKey != null && workingKey.TrustLevel >= TrustLevel)
        {
            TrustLevel = workingKey.TrustLevel | TrustLevel.HasSignature;
        }
    }

    /// <summary>
    /// Moves to the next child node in the current collection, if one is available.
    /// </summary>
    /// <param name="expectEnd">Is it correct if this MoveNext call hits the end of the 
    /// child list? If not an error is recorded if we do not find any more nodes.</param>
    /// <returns>true if the move was successful</returns>
    public bool MoveNext(bool expectEnd)
    {
        while (true)
        {
            if (!childrenHandled && CurrentNode!.HasChildNodes)
            {
                Errors.Add(new(
                    ErrorReason.ExtraElements,
                    CurrentNode.LocalName,
                    CurrentNode,
                    $"All child nodes under {CurrentNode.LocalName} have not been processed."));
            }

            // First check if we are fresh into child level, then use firstChild to seed. Otherwise
            // just traverse forward one step (if possible)
            CurrentNode = firstNode ?? CurrentNode?.NextSibling;
            firstNode = null;

            if (CurrentNode == null)
            {
                if (!expectEnd)
                {
                    Errors.Add(new(
                        ErrorReason.MissingElement,
                        parent!.CurrentNode!.LocalName,
                        parent!.CurrentNode,
                        $"There should be a child element here under {parent.CurrentNode.LocalName}, but found none."));
                }

                // No more children.
                if (parent != null)
                {
                    parent!.childrenHandled = true;
                }

                return false;
            }

            if (CurrentNode.NodeType == XmlNodeType.Element)
            {
                childrenHandled = !CurrentNode.HasChildNodes;

                // We're happy, we found an element. 
                return true;
            }

            // We are ok to skip over white space and comments , but anything else is an error.
            if (CurrentNode.NodeType != XmlNodeType.Whitespace && CurrentNode.NodeType != XmlNodeType.Comment)
            {
                AddError(ErrorReason.UnsupportedNodeType, $"Unsupported node type {CurrentNode.NodeType}.");
            }
        }
    }

    /// <summary>
    /// Ignore any children of this element. This suppresses the error that there are unprocessed child nodes.
    /// </summary>
    public void IgnoreChildren()
    {
        childrenHandled = true;
    }

    /// <summary>
    /// Skip over the rest of the elements on this level. This suppresses any errors if the parent calls MoveNext
    /// </summary>
    public void Skip()
    {
        parent!.childrenHandled = true;
    }

    /// <summary>
    /// Ensures that the node has the specific namespace.
    /// </summary>
    /// <param name="namespaceUri">Expected Namespace uri.</param>
    /// <returns>True if ok</returns>
    public bool EnsureNamespace(string namespaceUri)
    {
        if (CurrentNode == null)
        {
            return false;
        }

        if (CurrentNode.NamespaceURI != namespaceUri)
        {
            AddError(
                ErrorReason.UnexpectedNamespace,
                $"Unexpected namespace \"{CurrentNode.NamespaceURI}\" for local name \"{CurrentNode.Name}\", expected \"{namespaceUri}\".");

            return false;
        }

        return true;
    }

    /// <summary>
    /// Ensure that the current node has a specific localName and namespace.
    /// </summary>
    /// <param name="localName">Expected local name</param>
    /// <param name="namespaceUri">Expected Namespace uri</param>
    /// <returns>True if both are ok</returns>
    public bool EnsureName(string localName, string namespaceUri)
    {
        var namespaceOk = EnsureNamespace(namespaceUri);

        if (CurrentNode != null && CurrentNode.LocalName != localName)
        {
            AddError(
                ErrorReason.UnexpectedLocalName,
                $"Unexpected node name \"{CurrentNode.LocalName}\", expected \"{localName}\".");

            return false;
        }

        return namespaceOk;
    }

    /// <summary>
    /// Ensures that the contents of the current node is only text and returns the text.
    /// Adds an error if the contents is empty or only whitespace.
    /// </summary>
    public string GetStringContents() => GetStringContents(allowWhitespaceOnly: false);

    /// <summary>
    /// Ensures that the contents of the current node is only text and returns the text.
    /// </summary>
    /// <param name="allowWhitespaceOnly">If <c>true</c>, empty or whitespace-only content is accepted.</param>
    public string GetStringContents(bool allowWhitespaceOnly)
    {
        var node = CurrentNode!;
        IgnoreChildren();

        var text = new StringBuilder();
        var hasNonWhitespace = false;

        foreach (XmlNode child in node.ChildNodes)
        {
            switch (child.NodeType)
            {
                case XmlNodeType.Text:
                case XmlNodeType.CDATA:
                    var value = child.Value ?? string.Empty;
                    text.Append(value);
                    // Set the flag if this node contains at least one non-whitespace character.
                    // The flag is never reset, and the check is skipped once it is true,
                    // since one non-whitespace character anywhere in the element is enough.
                    if (!hasNonWhitespace && value.Any(c => c is not (' ' or '\t' or '\r' or '\n')))
                    {
                        hasNonWhitespace = true;
                    }
                    break;
                case XmlNodeType.Whitespace:
                case XmlNodeType.SignificantWhitespace:
                    text.Append(child.Value);
                    break;
                case XmlNodeType.Comment:
                case XmlNodeType.ProcessingInstruction:
                    break;
                default:
                    AddError(
                        ErrorReason.UnsupportedNodeType,
                        $"Unexpected node type {child.NodeType} in element {node.LocalName}. Only text and CDATA nodes are allowed.");
                    break;
            }
        }
        var result = text.ToString();

        if (!allowWhitespaceOnly)
        {
            if (result.Length == 0)
            {
                AddError(
                    ErrorReason.EmptyElement,
                    $"Contents of element \"{node.LocalName}\" must contain at least one non-whitespace character, but the element is empty.");
            }
            else if (!hasNonWhitespace)
            {
                AddError(
                    ErrorReason.WhitespaceOnlyString,
                    $"Contents of element \"{node.LocalName}\" must contain at least one non-whitespace character, but it contains only whitespace.");
            }
        }

        return result;
    }

    /// <summary>
    /// Ensures that the contents of the current node is an absolute URI and returns the URI.
    /// </summary>
    /// <returns>URI as string</returns>
    public string GetAbsoluteUriContents()
    {
        var value = GetStringContents(allowWhitespaceOnly: true);

        if (string.IsNullOrEmpty(value))
        {
            Errors.Add(new(
                ErrorReason.EmptyElement,
                CurrentNode!.LocalName,
                CurrentNode!,
                $"Contents of element \"{CurrentNode!.LocalName}\" should be an absolute URI, but element is empty."));
        }
        else
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var _))
            {
                Errors.Add(new(
                    ErrorReason.NotAbsoluteUri,
                    CurrentNode!.LocalName,
                    CurrentNode!,
                    $"Contents of element \"{CurrentNode!.LocalName}\" should be an absolute URI, but \"{value}\" isn't."));
            }
        }

        return value;
    }

    /// <summary>
    /// Checks if the current node has the qualified name.
    /// </summary>
    /// <param name="localName">Expected local name</param>
    /// <param name="namespaceUri">Expected namespace</param>
    /// <returns>True if expected</returns>
    public bool HasName(string localName, string namespaceUri)
        => CurrentNode != null && CurrentNode.LocalName == localName && CurrentNode.NamespaceURI == namespaceUri;

    /// <summary>
    /// Get attribute value with specified <paramref name="localName"/> and where there is no namespace
    /// qualifier on the attribute.
    /// </summary>
    /// <param name="localName">Local name of attribute</param>
    /// <returns>Attribute value, null if none.</returns>
    public string? GetAttribute(string localName)
        => CurrentNode!.Attributes?.GetNamedItem(localName)?.Value;

    /// <summary>
    /// Get attribute value with specified <paramref name="localName"/> and namespace Uri.
    /// </summary>
    /// <param name="localName">Local name of attribute</param>
    /// <param name="namespaceUri">Namespace Uri of attribute</param>
    /// <returns>Attribute value, null if none.</returns>
    public string? GetAttribute(string localName, string? namespaceUri)
        => CurrentNode?.Attributes?.GetNamedItem(localName, namespaceUri)?.Value;

    /// <summary>
    /// Get required attribute value with specified <paramref name="localName"/> and where there is no namespace
    /// qualifier on the attribute.
    /// </summary>
    /// <param name="localName">Local name of attribute</param>
    /// <returns>Attribute value</returns>
    public string GetRequiredAttribute(string localName)
    {
        if (CurrentNode == null)
        {
            throw new InvalidOperationException("Shouldn't read attributes if we're not on a node.");
        }

        var value = GetAttribute(localName);

        if (value == null)
        {
            AddError(
                ErrorReason.MissingAttribute,
                $"Required attribute {localName} not found on {CurrentNode.Name}.",
                localName);
        }

        return value!;
    }

    private string ValidateAttributeIsAbsoluteUri(string localName, string? value)
    {
        if (value != null && !Uri.TryCreate(value, UriKind.Absolute, out var _))
        {
            AddError(
                ErrorReason.NotAbsoluteUri,
                $"Attribute \"{localName}\" should be an absolute Uri, but \"{value}\" isn't.",
                localName,
                value);
        }

        return value!;
    }

    /// <summary>
    /// Gets a required string attribute and validates that the value is an absolute URI.
    /// Note that even if the validation fails, the value is still returned to
    /// make it possible for consumers to supress the errors.
    /// </summary>
    /// <param name="localName"></param>
    /// <returns></returns>
    public string GetRequiredAbsoluteUriAttribute(string localName)
    {
        var value = GetRequiredAttribute(localName);

        return ValidateAttributeIsAbsoluteUri(localName, value);
    }

    /// <summary>
    /// Gets a string attribute and validates that the value is an absolute URI.
    /// Note that even if the validation fails, the value is still returned to
    /// make it possible for consumers to supress the errors.
    /// </summary>
    /// <param name="localName"></param>
    /// <returns></returns>
    public string? GetAbsoluteUriAttribute(string localName)
    {
        var value = GetAttribute(localName);

        return ValidateAttributeIsAbsoluteUri(localName, value);
    }

    /// <summary>
    /// Gets an attribute as timespan. On parse errors the Error
    /// is reported to the errors collection.
    /// </summary>
    /// <param name="localName">Local name of attribute</param>
    /// <returns>Parsed Timespan or null if parse fails</returns>
    public TimeSpan? GetTimeSpanAttribute(string localName)
        => TryGetAttribute(localName, XmlConvert.ToTimeSpan);

    /// <summary>
    /// Gets an optional attribute as DateTime. On parse errors the Error
    /// is reported to the errors collection.
    /// </summary>
    /// <param name="localName">Local name of attribute</param>
    /// <returns>Parsed DateTime or null if parse fails</returns>
    public DateTimeUtc? GetDateTimeAttribute(string localName)
        => TryGetAttribute(localName, s => XmlConvert.ToDateTime(s, XmlDateTimeSerializationMode.Utc));

    /// <summary>
    /// Gets a required attribute as DateTime. On missing attribute or parse errors the Error
    /// is reported to the errors collection.
    /// </summary>
    /// <param name="localName">Local name of attribute</param>
    /// <returns>Parsed DateTime or null if parse fails</returns>
    public DateTimeUtc GetRequiredDateTimeAttribute(string localName)
        => GetRequiredAttribute(localName, s => XmlConvert.ToDateTime(s, XmlDateTimeSerializationMode.Utc));

    /// <summary>
    /// Gets an optional bool attribute. On parse errors the Error
    /// is reported to the errors collection.
    /// </summary>
    /// <param name="localName">Local name of attribute</param>
    /// <returns>Parsed bool or null if parse fails.</returns>
    public bool? GetBoolAttribute(string localName)
        => TryGetAttribute(localName, XmlConvert.ToBoolean);

    /// <summary>
    /// Gets an optional bool attribute. On parse errors the Error
    /// is reported to the errors collection.
    /// </summary>
    /// <param name="localName">Local name of attribute</param>
    /// <param name="namespaceUri">Namespace Uri</param>
    /// <returns>Parsed bool or null if parse fails.</returns>
    public bool? GetBoolAttribute(string localName, string namespaceUri)
        => TryGetAttribute(localName, XmlConvert.ToBoolean, namespaceUri);

    /// <summary>
    /// Gets an optional enum attribute. On parse errors the Error
    /// is reported to the errors collection.
    /// </summary>
    /// <typeparam name="TEnum">Enum type to parse</typeparam>
    /// <param name="localName">Local name of attribute</param>
    /// <param name="ignoreCase">Ignore case when parsing?</param>
    /// <returns>Parsed enum or null if parse fails</returns>
    public TEnum? GetEnumAttribute<TEnum>(string localName, bool ignoreCase)
        where TEnum : struct
        => TryGetAttribute(localName, s => Enum.Parse<TEnum>(s, ignoreCase));

    /// <summary>
    /// Get a required int attribute. On missing attribute or parse errors the error
    /// is reported to the errors collection.
    /// </summary>
    /// <param name="localName">Local name of the attribute</param>
    /// <returns>Parsed int or null if parse fails</returns>
    public int GetRequiredIntAttribute(string localName)
        => GetRequiredAttribute(localName, int.Parse);

    /// <summary>
    /// Get an optional int attribute. On parse errors the error is reported to the
    /// errors collection
    /// </summary>
    /// <param name="localName">the local name of the attribute</param>
    /// <returns>Int, if available</returns>
    public int? GetIntAttribute(string localName)
        => TryGetAttribute(localName, int.Parse);

    private TTarget GetRequiredAttribute<TTarget>(string localName, Func<string, TTarget> converter)
        where TTarget : struct
    {
        var stringValue = GetRequiredAttribute(localName);

        if (stringValue == null)
        {
            return default!;
        }

        return TryConvertAttribute(localName, converter, stringValue) ?? default;
    }

    private TTarget? TryGetAttribute<TTarget>(
        string localName, Func<string, TTarget> converter,
        string? namespaceUri = null)
        where TTarget : struct
    {
        var stringValue = namespaceUri == null
            ? GetAttribute(localName)
            : GetAttribute(localName, namespaceUri);

        if (stringValue == null)
        {
            return default;
        }

        return TryConvertAttribute(localName, converter, stringValue);
    }

    private TTarget? TryConvertAttribute<TTarget>(string localName, Func<string, TTarget> converter, string stringValue)
        where TTarget : struct
    {
        try
        {
            return converter(stringValue);
        }
        catch (Exception ex) when (
            ex is FormatException // Thrown by XmlConvert
            || ex is ArgumentException) // Thrown by Enum.Parse
        {
            AddError(
                ErrorReason.ConversionFailed,
                $"Conversion to {typeof(TTarget).Name} failed for {stringValue}.",
                localName,
                stringValue);
        }

        return default;
    }
}