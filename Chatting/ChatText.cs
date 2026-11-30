using BepInEx.Configuration;

namespace BetterChatting.Chatting;

/// <summary>
/// <para>
/// How chat text is shown. The game replaces every <c>&lt;</c> and <c>&gt;</c> in a message with a space, so nobody can
/// send formatting tags such as <c>&lt;size=500&gt;</c>. Instead, a zero-width space goes after each <c>&lt;</c>: the
/// text shows as typed, but can no longer form a tag. <c>&gt;</c> can't start one, so it's left as it is.
/// </para>
/// <para>
/// The game also writes shouts in capitals and whispers in lower case; here shouts keep their case (they're still
/// yellow), and private whispers keep theirs and show who sent them.
/// </para>
/// </summary>
internal static class ChatText
{
    /// <summary>
    /// Marks a private whisper. Vanilla whispers go to everyone within 5 metres; a private one is sent to a single
    /// player, starting with this invisible character, so the receiver can tell them apart.
    /// </summary>
    public const char PrivateMark = '⁣';

    private const string ZeroWidthSpace = "​";
    private const string WhisperColour = "#D9B3FF";

    private static ConfigEntry<bool> _shoutKeepsCase;
    private static ConfigEntry<float> _hideDelay;

    public static void BindConfig(ConfigFile config)
    {
        _shoutKeepsCase = config.Bind("Chat", "ShoutKeepsCase", true,
            "Shouts keep the letter case they were typed in (still yellow). Off, they're in capitals, as in vanilla.");
        _hideDelay = config.Bind("Chat", "HideDelay", 10f,
            new ConfigDescription("Seconds the chat window stays open after a new message (3 in vanilla).",
                new AcceptableValueRange<float>(1f, 60f)));
    }

    public static float HideDelay => _hideDelay.Value;

    /// <summary>
    /// In place of the game's <c>text.Replace(old, ' ')</c> on a received message: keeps <c>&lt;</c> and
    /// <c>&gt;</c>, with a zero-width space after each <c>&lt;</c> so it can't start a formatting tag.
    /// </summary>
    public static string Escape(string text, char old, char replacement)
    {
        return old switch
        {
            _ when text == null => null,
            '<' => text.Replace("<", "<" + ZeroWidthSpace),
            '>' => text,
            _ => text.Replace(old, replacement),
        };
    }

    /// <summary>Makes text safe to put in the chat window: the same zero-width space after each <c>&lt;</c>.</summary>
    public static string Safe(string text)
    {
        return text?.Replace("<", "<" + ZeroWidthSpace);
    }

    /// <summary>In place of the game's <c>ToUpper()</c> on a shout.</summary>
    public static string ShoutCase(string text)
    {
        return _shoutKeepsCase.Value ? text : text.ToUpper(System.Globalization.CultureInfo.CurrentCulture);
    }

    /// <summary>
    /// In place of the game's <c>ToLowerInvariant()</c> on a whisper: a private whisper keeps its case and says who sent
    /// it's a whisper, in its own colour; a vanilla whisper is lower case as before.
    /// </summary>
    public static string WhisperCase(string text)
    {
        return IsPrivate(text)
            ? $"<color={WhisperColour}><i>{Localization.instance.Localize("$betterchatting_whisper_tag")}</i> {text.Substring(1)}</color>"
            : text.ToLowerInvariant();
    }

    public static bool IsPrivate(string text)
    {
        return !string.IsNullOrEmpty(text) && text[0] == PrivateMark;
    }

    /// <summary>A line for the chat window: the name in orange, then the message in the whisper colour.</summary>
    public static string WhisperLine(string label, string message)
    {
        return $"<color=orange>{Safe(label)}</color>: <color={WhisperColour}>{Safe(message)}</color>";
    }
}
