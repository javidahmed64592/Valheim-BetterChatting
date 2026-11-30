using System;
using System.Collections.Generic;

using UnityEngine;

namespace BetterChatting.Chatting;

/// <summary>
/// <para>
/// Sends messages by mode, and adds the chat commands <c>/a</c> (everyone), <c>/n</c> (players nearby) and a private
/// <c>/w &lt;player&gt;</c> in place of vanilla's whisper, which went to everyone within 5 metres.
/// </para>
/// <para>
/// Everyone and private whispers use the game's own "ChatMessage" message, the one shouts use, which the receiver
/// shows whatever the distance. So they reach players without the mod too: they see an Everyone message as normal
/// chat, and a private whisper as a vanilla whisper.
/// </para>
/// </summary>
internal static class ChatSender
{
    private const string ChatMessageRpc = "ChatMessage";

    /// <summary>After the game sets up its commands: adds /a and /n, and replaces /w with a private whisper.</summary>
    public static void RegisterCommands()
    {
        _ = new Terminal.ConsoleCommand("a", "message to every player", args => SendEveryone(args.ArgsAll));
        _ = new Terminal.ConsoleCommand("n", "message to players within 25 metres", args => SendNearby(args.ArgsAll));
        _ = new Terminal.ConsoleCommand("w", "[player] [message] whispers to one player", args => Whisper(args.ArgsAll),
            optionsFetcher: PlayerNames);
    }

    /// <summary>
    /// In place of the game's handling of a typed line: a message without a /command goes by the chat mode. Returns
    /// false to let the game handle it (commands, and the Nearby mode, which is vanilla chat).
    /// </summary>
    public static bool SendTyped(string text)
    {
        if (string.IsNullOrEmpty(text) || text[0] == '/')
        {
            return false;
        }

        switch (ChatModes.Current)
        {
            case ChatMode.Everyone:
                SendEveryone(text);
                return true;
            case ChatMode.Shout:
                Chat.instance?.SendText(Talker.Type.Shout, text);
                return true;
            default:
                return false;
        }
    }

    /// <summary>A normal message to every player, wherever they are.</summary>
    public static void SendEveryone(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || Player.m_localPlayer == null)
        {
            return;
        }

        Chat.CheckPermissionsAndSendChatMessageRPCsAsync((user, filterText) =>
        {
            Chat.GetChatMessageData(text, filterText, out UserInfo userInfo, out string textToSend);
            ZRoutedRpc.instance.InvokeRoutedRPC(user, ChatMessageRpc, Player.m_localPlayer.GetHeadPoint(),
                (int)Talker.Type.Normal, userInfo, textToSend);
        });
    }

    private static void SendNearby(string text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            Chat.instance?.SendText(Talker.Type.Normal, text);
        }
    }

    /// <summary><c>/w &lt;player&gt; &lt;message&gt;</c>: a whisper only that player receives.</summary>
    private static void Whisper(string line)
    {
        Chat chat = Chat.instance;
        if (chat == null || Player.m_localPlayer == null || ZNet.instance == null)
        {
            return;
        }

        if (!TryFindPlayer(line, out ZNet.PlayerInfo target, out string message))
        {
            string name = line.Trim().Split(' ')[0];
            chat.AddString(ChatText.Safe(string.IsNullOrEmpty(name)
                ? Localization.instance.Localize("$betterchatting_whisper_usage")
                : Localization.instance.Localize("$betterchatting_whisper_unknown", name)));
            return;
        }

        if (target.m_characterID == ZNet.instance.LocalPlayerCharacterID)
        {
            chat.AddString(Localization.instance.Localize("$betterchatting_whisper_self"));
            return;
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            chat.AddString(ChatText.Safe(Localization.instance.Localize("$betterchatting_whisper_usage")));
            return;
        }

        Chat.GetChatMessageData(ChatText.PrivateMark + message, filterText: false, out UserInfo userInfo, out string textToSend);
        ZRoutedRpc.instance.InvokeRoutedRPC(target.m_characterID.UserID, ChatMessageRpc, Player.m_localPlayer.GetHeadPoint(),
            (int)Talker.Type.Whisper, userInfo, textToSend);
        chat.AddString(ChatText.WhisperLine(Localization.instance.Localize("$betterchatting_whisper_to", target.m_name), message));
        chat.m_hideTimer = 0f;
    }

    /// <summary>
    /// The player whose name the line starts with (ignoring case; the longest match, as names can share a start), and
    /// the rest of the line as the message.
    /// </summary>
    private static bool TryFindPlayer(string line, out ZNet.PlayerInfo target, out string message)
    {
        target = default;
        message = null;
        line = line?.TrimStart() ?? "";
        int best = -1;
        foreach (ZNet.PlayerInfo player in ZNet.instance.GetPlayerList())
        {
            string name = player.m_name;
            if (string.IsNullOrEmpty(name) || name.Length <= best || !line.StartsWith(name, StringComparison.OrdinalIgnoreCase)
                || (line.Length > name.Length && line[name.Length] != ' '))
            {
                continue;
            }

            target = player;
            best = name.Length;
            message = line.Substring(name.Length).Trim();
        }

        return best >= 0;
    }

    private static List<string> PlayerNames()
    {
        List<string> names = [];
        if (ZNet.instance != null)
        {
            foreach (ZNet.PlayerInfo player in ZNet.instance.GetPlayerList())
            {
                if (player.m_characterID != ZNet.instance.LocalPlayerCharacterID)
                {
                    names.Add(player.m_name);
                }
            }
        }

        return names;
    }

    /// <summary>The loaded player character a message's sender peer controls, or null when it isn't nearby.</summary>
    public static Player PlayerOf(long peer)
    {
        foreach (Player player in Player.GetAllPlayers())
        {
            if (player != null && player.GetZDOID().UserID == peer)
            {
                return player;
            }
        }

        return null;
    }

    /// <summary>Where an Everyone message's floating text goes: above the sender's head when they're nearby.</summary>
    public static GameObject SpeakerOf(long peer)
    {
        Player player = PlayerOf(peer);
        return player != null ? player.gameObject : null;
    }
}
