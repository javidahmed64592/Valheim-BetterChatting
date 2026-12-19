using System.Collections.Generic;

using TMPro;

using UnityEngine;

namespace BetterChatting.Typing;

/// <summary>
/// Shows who is typing: an animated "Typing..." bubble above each typing player nearby, made from the game's own chat bubble
/// so it looks like their messages, and a "&lt;name&gt; is typing..." line just above the chat window for anyone
/// typing, however far away. A player's bubble steps aside while their last message is still showing.
/// </summary>
internal static class TypingDisplay
{
    /// <summary>The game shows chat above heads within this distance (its map ping range); bubbles match it.</summary>
    private const float BubbleRange = 50f;

    private static readonly Dictionary<long, Bubble> Bubbles = [];
    private static TextMeshProUGUI _line;

    private sealed class Bubble(GameObject gui, TMP_Text text)
    {
        public readonly GameObject Gui = gui;
        public readonly TMP_Text Text = text;
    }

    /// <summary>When the chat starts: the old chat's bubbles and line went with it.</summary>
    public static void Reset()
    {
        Bubbles.Clear();
        _line = null;
    }

    public static void Update(Chat chat)
    {
        if (chat == null)
        {
            return;
        }

        HashSet<long> typing = [.. TypingIndicator.Typing];
        UpdateBubbles(chat, typing);
        UpdateLine(chat, typing);
    }

    private static void UpdateBubbles(Chat chat, HashSet<long> typing)
    {
        Camera camera = Utils.GetMainCamera();
        Player local = Player.m_localPlayer;
        string bubbleText = BubbleText(Localization.instance.Localize("$betterchatting_typing_bubble"), (int)(Time.time * 3f));
        foreach (long peer in typing)
        {
            Player player = Chatting.ChatSender.PlayerOf(peer);
            bool show = TypingIndicator.ShowBubbles && camera != null && local != null && player != null
                && Vector3.Distance(local.transform.position, player.transform.position) <= BubbleRange
                && chat.FindExistingWorldText(peer) == null;
            if (!show)
            {
                Hide(peer);
                continue;
            }

            Bubble bubble = BubbleFor(chat, peer);
            if (bubble == null)
            {
                continue;
            }

            // Placed as the game places chat above a head; hidden instead of pinned to the screen edge.
            Vector3 screen = camera.WorldToScreenPointScaled(player.GetHeadPoint() + (Vector3.up * 0.3f));
            bool onScreen = screen.z > 0f && screen.x >= 0f && screen.x <= Screen.width && screen.y >= 0f && screen.y <= Screen.height;
            bubble.Gui.SetActive(onScreen);
            if (onScreen)
            {
                screen.z = Mathf.Min(screen.z, 100f);
                bubble.Gui.transform.position = screen;
                bubble.Text.text = bubbleText;
            }
        }

        List<long> stale = null;
        foreach (long peer in Bubbles.Keys)
        {
            if (!typing.Contains(peer))
            {
                (stale ??= []).Add(peer);
            }
        }

        foreach (long peer in stale ?? [])
        {
            Hide(peer);
        }
    }

    private static Bubble BubbleFor(Chat chat, long peer)
    {
        if (Bubbles.TryGetValue(peer, out Bubble bubble) && bubble.Gui != null)
        {
            return bubble;
        }

        if (chat.m_worldTextBase == null)
        {
            return null;
        }

        GameObject gui = Object.Instantiate(chat.m_worldTextBase, chat.transform);
        gui.name = "BetterChatting_TypingBubble";
        TMP_Text text = gui.transform.Find("Text")?.GetComponent<TMP_Text>();
        if (text == null)
        {
            Object.Destroy(gui);
            return null;
        }

        text.color = new Color(1f, 1f, 1f, 0.85f);
        text.richText = true;
        bubble = new Bubble(gui, text);
        Bubbles[peer] = bubble;
        return bubble;
    }

    /// <summary>
    /// Returns the bubble's text at a step of its animation: the word with one, two or three dots, three steps a second.
    /// The dots not yet shown are there but invisible, so that the centred word stays where it is while they count.
    /// </summary>
    /// <param name="word">The word before the dots, in the player's language.</param>
    /// <param name="step">How many steps the animation has taken.</param>
    public static string BubbleText(string word, int step)
    {
        int shown = 1 + (step % 3);
        string hidden = shown < 3 ? $"<alpha=#00>{new string('.', 3 - shown)}" : "";
        return word + new string('.', shown) + hidden;
    }

    private static void Hide(long peer)
    {
        if (Bubbles.TryGetValue(peer, out Bubble bubble))
        {
            if (bubble.Gui != null)
            {
                Object.Destroy(bubble.Gui);
            }

            _ = Bubbles.Remove(peer);
        }
    }

    /// <summary>
    /// The "is typing" line, sitting on top of the chat's text. Not of its window: the game's chat window object covers
    /// the whole screen.
    /// </summary>
    private static void UpdateLine(Chat chat, HashSet<long> typing)
    {
        string text = TypingIndicator.ShowLine ? LineText(typing) : null;
        if (string.IsNullOrEmpty(text))
        {
            if (_line != null)
            {
                _line.gameObject.SetActive(false);
            }

            return;
        }

        if (_line == null && !CreateLine(chat))
        {
            return;
        }

        Vector3[] corners = new Vector3[4];
        chat.m_output.rectTransform.GetWorldCorners(corners);
        Vector3 position = corners[1];
        if (chat.IsChatDialogWindowVisible() && chat.m_output.textInfo.characterCount > 0)
        {
            // A long chat grows out of the top of its box.
            position.y = Mathf.Max(position.y, chat.m_output.transform.TransformPoint(chat.m_output.textBounds.max).y);
        }

        _line.rectTransform.position = position;
        _line.text = text;
        _line.gameObject.SetActive(true);
    }

    private static bool CreateLine(Chat chat)
    {
        if (chat.m_output == null)
        {
            return false;
        }

        GameObject go = new("BetterChatting_TypingLine", typeof(RectTransform));
        go.transform.SetParent(chat.transform, worldPositionStays: false);
        _line = go.AddComponent<TextMeshProUGUI>();
        _line.font = chat.m_output.font;
        _line.fontSize = chat.m_output.fontSize;
        _line.fontStyle = FontStyles.Italic;
        _line.color = new Color(1f, 1f, 1f, 0.7f);
        _line.raycastTarget = false;
        _line.textWrappingMode = TextWrappingModes.NoWrap;
        _line.overflowMode = TextOverflowModes.Overflow;
        RectTransform rect = _line.rectTransform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.sizeDelta = new Vector2(600f, chat.m_output.fontSize * 1.5f);
        return true;
    }

    private static string LineText(HashSet<long> typing)
    {
        if (typing.Count == 0 || ZNet.instance == null)
        {
            return null;
        }

        List<string> names = [];
        foreach (ZNet.PlayerInfo player in ZNet.instance.GetPlayerList())
        {
            if (typing.Contains(player.m_characterID.UserID))
            {
                names.Add(Chatting.ChatText.Safe(player.m_name));
            }
        }

        return names.Count switch
        {
            0 => null,
            1 => Localization.instance.Localize("$betterchatting_typing_one", names[0]),
            2 => Localization.instance.Localize("$betterchatting_typing_two", names[0], names[1]),
            _ => Localization.instance.Localize("$betterchatting_typing_many"),
        };
    }
}
