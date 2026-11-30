using BepInEx.Configuration;

using BetterChatting.Core;

using TMPro;

using UnityEngine;

namespace BetterChatting.Chatting;

/// <summary>Who a message without a prefix goes to.</summary>
internal enum ChatMode
{
    /// <summary>Every player on the server, shown in a shout's yellow.</summary>
    Everyone = 0,

    /// <summary>Players within 25 metres, as vanilla chat.</summary>
    Nearby = 1,
}

/// <summary>
/// The chat mode: which players a message without a prefix reaches. It starts as the configured default each session
/// and the mode key switches it while the chat is open. The chat box's placeholder text says the current mode.
/// </summary>
internal static class ChatModes
{
    private static ConfigEntry<ChatMode> _default;
    private static KeyBinding _cycleKey;
    private static ChatMode? _current;

    public static ChatMode Current => _current ?? _default.Value;

    public static void BindConfig(ConfigFile config)
    {
        _default = config.Bind("Chat", "DefaultMode", ChatMode.Everyone,
            "Who a message without a prefix goes to: Everyone (every player) or Nearby (players within 25 metres, as vanilla). "
            + "/a and /n pick one for a single message, /s shouts and /w whispers to one player.");
        _cycleKey = KeyBinding.Bind(config, "Chat", "Change Mode", KeyCode.Tab, KeyModifier.None,
            "While the chat box is open and you haven't started a command, changes who your messages go to for this session.");
    }

    /// <summary>Each frame the chat box is open: the mode key changes the mode, unless a /command is being typed.</summary>
    public static void Update(Chat chat)
    {
        if (chat == null || chat.m_input == null || !chat.m_input.isFocused)
        {
            return;
        }

        string text = chat.m_input.text;
        if (_cycleKey.IsDown() && (string.IsNullOrEmpty(text) || text[0] != '/'))
        {
            _current = Current == ChatMode.Everyone ? ChatMode.Nearby : ChatMode.Everyone;
            chat.AddString(Localization.instance.Localize("$betterchatting_mode", Name(Current)));
        }

        UpdateHint(chat);
    }

    /// <summary>The chat box's placeholder text, showing who a message will go to.</summary>
    public static void UpdateHint(Chat chat)
    {
        if (chat?.m_input?.placeholder is not TMP_Text placeholder)
        {
            return;
        }

        string token = Current == ChatMode.Nearby ? "$betterchatting_hint_nearby" : "$betterchatting_hint_everyone";
        string hint = Localization.instance.Localize(token, _cycleKey.ToString());
        if (placeholder.text != hint)
        {
            placeholder.text = hint;
        }
    }

    private static string Name(ChatMode mode)
    {
        return Localization.instance.Localize(mode == ChatMode.Nearby ? "$betterchatting_mode_nearby" : "$betterchatting_mode_everyone");
    }
}
