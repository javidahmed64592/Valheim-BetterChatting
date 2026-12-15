using System;

using BetterChatting.Chatting;

using Xunit;

namespace BetterChatting.Tests;

/// <summary>Messages show as typed, without letting anyone send formatting tags, and keep their case where they should.</summary>
public class ChatTextTests
{
    private const string ZeroWidthSpace = "​";

    [Fact]
    public void ATagShowsAsTypedButCanNotFormat()
    {
        Assert.Equal($"<{ZeroWidthSpace}size=500>hi<{ZeroWidthSpace}/size>", Receive("<size=500>hi</size>"));
    }

    [Fact]
    public void ComparisonsAreKept()
    {
        Assert.Equal($"a <{ZeroWidthSpace} b > c", Receive("a < b > c"));
    }

    [Fact]
    public void OtherCharactersAreReplacedAsTheGameAsks()
    {
        Assert.Equal("a b", ChatText.Escape("a\nb", '\n', ' '));
    }

    [Fact]
    public void NoTextStaysNoText()
    {
        Assert.Null(ChatText.Escape(null, '<', ' '));
        Assert.Null(ChatText.Safe(null));
    }

    [Fact]
    public void AShoutIsInCapitalsAndAMessageToEveryoneKeepsItsCase()
    {
        Assert.Equal("MIXED CASE", ChatText.ShoutCase("Mixed Case"));
        Assert.Equal("Mixed Case", ChatText.ShoutCase(ChatText.EveryoneMark + "Mixed Case"));
    }

    [Fact]
    public void AVanillaWhisperIsInLowerCase()
    {
        Assert.Equal("mixed case", ChatText.WhisperCase("Mixed Case"));
    }

    [Fact]
    public void OnlyAMarkedWhisperIsPrivate()
    {
        Assert.True(ChatText.IsPrivate(ChatText.PrivateMark + "hi"));
        Assert.False(ChatText.IsPrivate("hi"));
        Assert.False(ChatText.IsPrivate(ChatText.EveryoneMark + "hi"));
        Assert.False(ChatText.IsPrivate(""));
        Assert.False(ChatText.IsPrivate(null));
    }

    [Fact]
    public void NeitherANameNorAMessageCanFormatAWhisperLine()
    {
        string line = ChatText.WhisperLine("To <b>Bjorn", "<i>hi");

        // Compared exactly: by culture, the zero-width space that breaks up the tags would be ignored.
        Assert.DoesNotContain("<b>", line, StringComparison.Ordinal);
        Assert.DoesNotContain("<i>", line, StringComparison.Ordinal);
        Assert.StartsWith("<color=orange>", line, StringComparison.Ordinal);
    }

    /// <summary>The game replaces each bracket of a received message in turn.</summary>
    private static string Receive(string text)
    {
        return ChatText.Escape(ChatText.Escape(text, '<', ' '), '>', ' ');
    }
}
