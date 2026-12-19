using BetterChatting.Typing;

using Xunit;

namespace BetterChatting.Tests;

/// <summary>The bubble above a typing player says a word with dots that count from one to three.</summary>
public class TypingTests
{
    [Theory]
    [InlineData(0, "Typing.<alpha=#00>..")]
    [InlineData(1, "Typing..<alpha=#00>.")]
    [InlineData(2, "Typing...")]
    [InlineData(3, "Typing.<alpha=#00>..")]
    public void TheDotsCountFromOneToThreeAndStartAgain(int step, string expected)
    {
        Assert.Equal(expected, TypingDisplay.BubbleText("Typing", step));
    }

    /// <summary>Centred, the word would move every third of a second if the text got longer with each dot.</summary>
    [Fact]
    public void TheTextIsAsLongAtEveryStep()
    {
        int dots = TypingDisplay.BubbleText("Typing", 0).Replace("<alpha=#00>", "").Length;

        Assert.Equal(dots, TypingDisplay.BubbleText("Typing", 1).Replace("<alpha=#00>", "").Length);
        Assert.Equal(dots, TypingDisplay.BubbleText("Typing", 2).Length);
    }
}
