// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.IO;
using System.Text;
using System.Xml;
using System.Xml.XPath;
using Xunit;

namespace XPathTests;

public class FollowingKindTests
{
    [Fact]
    public void MoveToFollowingHonorsExclusiveEndAcrossPages()
    {
        var xml = new StringBuilder("<r><start/>");
        for (int i = 0; i < 1400; i++)
            xml.Append("<n a='v'/>");
        xml.Append("<boundary/><!--found--><last/></r>");

        XPathNavigator navigator = new XPathDocument(new StringReader(xml.ToString())).CreateNavigator();
        Assert.True(navigator.MoveToFollowing("start", ""));

        XPathNavigator end = navigator.Clone();
        Assert.True(end.MoveToFollowing("boundary", ""));
        Assert.False(navigator.MoveToFollowing(XPathNodeType.Comment, end));
        Assert.Equal("start", navigator.Name);

        Assert.True(end.MoveToFollowing("last", ""));
        Assert.True(navigator.MoveToFollowing(XPathNodeType.Comment, end));
        Assert.Equal("found", navigator.Value);
        Assert.False(navigator.MoveToFollowing(XPathNodeType.Element, end));
    }

    [Fact]
    public void MoveToFollowingFindsCollapsedAndPhysicalText()
    {
        var xml = new StringBuilder("<r><start/>");
        for (int i = 0; i < 1700; i++)
            xml.Append("<!--gap-->");
        xml.Append("<collapsed>hello</collapsed><physical>left<!--split-->right</physical></r>");

        XPathNavigator navigator = new XPathDocument(new StringReader(xml.ToString())).CreateNavigator();
        Assert.True(navigator.MoveToFollowing("start", ""));

        XPathNavigator end = navigator.Clone();
        Assert.True(end.MoveToFollowing(XPathNodeType.Element));
        Assert.Equal("collapsed", end.Name);
        Assert.False(navigator.MoveToFollowing(XPathNodeType.Text, end));
        Assert.True(navigator.MoveToFollowing(XPathNodeType.Text));
        Assert.Equal("hello", navigator.Value);
        Assert.True(navigator.MoveToFollowing(XPathNodeType.Text));
        Assert.Equal("left", navigator.Value);
        Assert.True(navigator.MoveToFollowing(XPathNodeType.Text));
        Assert.Equal("right", navigator.Value);
        Assert.False(navigator.MoveToFollowing(XPathNodeType.Text));
    }

    [Fact]
    public void MoveToFollowingAllSkipsAttributesAcrossPages()
    {
        var xml = new StringBuilder("<r");
        for (int i = 0; i < 2200; i++)
            xml.Append(" a").Append(i).Append("='v'");
        xml.Append("><marker/></r>");

        XPathNavigator navigator = new XPathDocument(new StringReader(xml.ToString())).CreateNavigator();
        Assert.True(navigator.MoveToChild(XPathNodeType.Element));
        Assert.True(navigator.MoveToFollowing(XPathNodeType.All));
        Assert.Equal("marker", navigator.Name);
        Assert.False(navigator.MoveToFollowing(XPathNodeType.All));
    }
}
