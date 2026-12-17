// Copyright (c) Sustainsys AB. All rights reserved.
// Licensed under the MIT license. See LICENSE in the project root for license information.

namespace Sustainsys.Saml2.Tests.Xml;

internal static class NestedXml
{
    /// <summary>
    /// Creates Xml with given number of nested elements.
    /// </summary>
    /// <param name="levels">The number of nested elements.</param>
    /// <returns>A string containing the nested XML elements.</returns>
    public static string Create(int levels) =>
    String.Concat(Enumerable.Repeat("<a>", levels)) +
    String.Concat(Enumerable.Repeat("</a>", levels));
}