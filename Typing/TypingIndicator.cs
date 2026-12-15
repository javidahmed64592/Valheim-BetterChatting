using System.Collections.Generic;

using BepInEx.Configuration;

namespace BetterChatting.Typing;

/// <summary>
/// <para>
/// Lets players see who is typing. While your chat box is open (and you aren't typing a /command), you tell every
/// player you're typing, and again every couple of seconds so players who join later find out. When you send or close
/// the chat, you tell them you've stopped.
/// </para>
/// <para>
/// The game doesn't share this, so it's a message of the mod's own, which players without the mod ignore. A player
/// counts as typing until they say they've stopped, a chat message from them arrives, or nothing has been heard for
/// a few seconds (e.g. they disconnected).
/// </para>
/// </summary>
internal static class TypingIndicator
{
    private const string Rpc = "BetterChatting_Typing";
    private const float Refresh = 2f;
    private const float Timeout = 5f;

    private static ConfigEntry<bool> _share;
    private static ConfigEntry<bool> _showBubbles;
    private static ConfigEntry<bool> _showLine;

    public static bool ShowBubbles => _showBubbles.Value;
    public static bool ShowLine => _showLine.Value;

    private static bool _typing;
    private static float _lastSent;

    /// <summary>Players typing, by peer id, with when they were last heard from.</summary>
    private static readonly Dictionary<long, float> Typists = [];

    public static void BindConfig(ConfigFile config)
    {
        _share = config.Bind("Typing", "ShareTyping", true,
            "Tells other players with the mod when you're typing, so they see your typing bubble.");
        _showBubbles = config.Bind("Typing", "ShowBubbles", true,
            "Shows an animated \"...\" bubble above a nearby player's head while they type.");
        _showLine = config.Bind("Typing", "ShowTypingLine", true,
            "Shows \"<name> is typing...\" above the chat window while someone types, wherever they are.");
    }

    /// <summary>When the chat starts: listens for the typing message (each session has its own message system).</summary>
    public static void Register()
    {
        ZRoutedRpc rpc = ZRoutedRpc.instance;
        if (rpc != null && !rpc.m_functions.ContainsKey(Rpc.GetStableHashCode()))
        {
            rpc.Register<bool>(Rpc, OnTyping);
        }

        Typists.Clear();
        _typing = false;
    }

    /// <summary>Each frame: shares whether you're typing, and forgets players not heard from for a while.</summary>
    public static void Update(Chat chat)
    {
        bool typing = _share.Value && chat != null && chat.m_input != null && chat.m_input.isFocused
            && (chat.m_input.text.Length == 0 || chat.m_input.text[0] != '/');
        float now = UnityEngine.Time.time;
        if (typing != _typing || (typing && now - _lastSent > Refresh))
        {
            Send(typing);
            _typing = typing;
            _lastSent = now;
        }

        if (Typists.Count == 0)
        {
            return;
        }

        List<long> expired = null;
        foreach (KeyValuePair<long, float> typist in Typists)
        {
            if (now - typist.Value > Timeout)
            {
                (expired ??= []).Add(typist.Key);
            }
        }

        foreach (long peer in expired ?? [])
        {
            _ = Typists.Remove(peer);
        }
    }

    /// <summary>A chat message from a player: they've finished typing.</summary>
    public static void MessageFrom(long peer)
    {
        _ = Typists.Remove(peer);
    }

    /// <summary>The peers of the players typing now.</summary>
    public static IEnumerable<long> Typing => Typists.Keys;

    private static void Send(bool typing)
    {
        if (ZRoutedRpc.instance != null && Player.m_localPlayer != null)
        {
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, Rpc, typing);
        }
    }

    private static void OnTyping(long sender, bool typing)
    {
        if (ZNet.instance == null || sender == ZNet.GetUID())
        {
            return;
        }

        if (typing)
        {
            Typists[sender] = UnityEngine.Time.time;
        }
        else
        {
            _ = Typists.Remove(sender);
        }
    }
}
