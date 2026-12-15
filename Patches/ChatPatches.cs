using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

using BetterChatting.Chatting;
using BetterChatting.Core;
using BetterChatting.Typing;

using HarmonyLib;

using UnityEngine;

namespace BetterChatting.Patches;

/// <summary>Feature names, for <c>DisabledFeatures</c>.</summary>
internal static class Features
{
    public const string Modes = "Chat modes";
    public const string Characters = "Any character";
    public const string Case = "Letter case";
    public const string HideDelay = "Chat stays open";
    public const string Typing = "Typing indicator";
}

/// <summary>Replaces calls in a chat method, and fails loudly (turning its feature off) if a game update moved them.</summary>
internal static class ChatTranspile
{
    public static IEnumerable<CodeInstruction> Replace(IEnumerable<CodeInstruction> instructions, string method,
        Type[] parameters, MethodInfo replacement, int expected, string patch)
    {
        MethodInfo target = AccessTools.Method(typeof(string), method, parameters);
        int count = 0;
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.Calls(target))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = replacement;
                count++;
            }

            yield return instruction;
        }

        if (count != expected)
        {
            throw new InvalidOperationException($"{patch}: expected {expected} calls to string.{method}, found {count}");
        }
    }
}

/// <summary>When the chat starts: the new commands, its mode hint, and listening for typing.</summary>
[HarmonyPatch(typeof(Chat), nameof(Chat.Awake))]
[Feature(Features.Modes)]
internal static class Chat_Awake_ModesPatch
{
    private static void Postfix(Chat __instance)
    {
        ChatSender.RegisterCommands();
        ChatModes.UpdateHint(__instance);
    }
}

[HarmonyPatch(typeof(Chat), nameof(Chat.Awake))]
[Feature(Features.HideDelay)]
internal static class Chat_Awake_HideDelayPatch
{
    private static void Postfix(Chat __instance)
    {
        __instance.m_hideDelay = ChatText.HideDelay;
    }
}

[HarmonyPatch(typeof(Chat), nameof(Chat.Awake))]
[Feature(Features.Typing)]
internal static class Chat_Awake_TypingPatch
{
    private static void Postfix()
    {
        TypingIndicator.Register();
        TypingDisplay.Reset();
    }
}

/// <summary>A typed message without a /command goes by the chat mode.</summary>
[HarmonyPatch(typeof(Chat), nameof(Chat.InputText))]
[Feature(Features.Modes)]
internal static class Chat_InputText_Patch
{
    private static bool Prefix(Chat __instance)
    {
        return !ChatSender.SendTyped(__instance.m_input?.text);
    }
}

[HarmonyPatch(typeof(Chat), nameof(Chat.Update))]
[Feature(Features.Modes)]
internal static class Chat_Update_ModesPatch
{
    private static void Postfix(Chat __instance)
    {
        ChatModes.Update(__instance);
    }
}

[HarmonyPatch(typeof(Chat), nameof(Chat.Update))]
[Feature(Features.Typing)]
internal static class Chat_Update_TypingPatch
{
    private static void Postfix(Chat __instance)
    {
        TypingIndicator.Update(__instance);
        TypingDisplay.Update(__instance);
    }
}

/// <summary>
/// Messages to everyone show in a shout's yellow, so they're easy to tell from nearby chat. They're sent as normal
/// chat through the game's routed "ChatMessage", with no speaker attached, which vanilla only does for shouts and
/// pings; so a normal message arriving that way is one to everyone, and is shown as a shout, marked to keep its case.
/// Players without the mod see it as normal chat.
/// </summary>
[HarmonyPatch(typeof(Chat), nameof(Chat.OnNewChatMessage))]
[Feature(Features.Modes)]
internal static class Chat_OnNewChatMessage_EveryonePatch
{
    private static void Prefix(GameObject go, ref Talker.Type type, ref string text)
    {
        if (go == null && type == Talker.Type.Normal)
        {
            type = Talker.Type.Shout;
            text = ChatText.EveryoneMark + text;
        }
    }
}

/// <summary>A chat message from a player means they've stopped typing.</summary>
[HarmonyPatch(typeof(Chat), nameof(Chat.OnNewChatMessage))]
[Feature(Features.Typing)]
internal static class Chat_OnNewChatMessage_TypingPatch
{
    private static void Prefix(long senderID, Talker.Type type)
    {
        if (type != Talker.Type.Ping)
        {
            TypingIndicator.MessageFrom(senderID);
        }
    }
}

/// <summary>
/// Received messages keep their <c>&lt;</c> and <c>&gt;</c>. The game strips them in the callback inside
/// OnNewChatMessage that runs once the sender's chat permission is checked.
/// </summary>
[HarmonyPatch]
[Feature(Features.Characters)]
internal static class Chat_OnNewChatMessage_CharactersPatch
{
    private static MethodInfo TargetMethod()
    {
        return typeof(Chat).GetNestedTypes(AccessTools.all)
            .SelectMany(type => type.GetMethods(AccessTools.all))
            .Concat(typeof(Chat).GetMethods(AccessTools.all))
            .FirstOrDefault(method => method.Name.Contains("OnNewChatMessage") && method.Name.Contains("OnCheckPermissionAsyncCompleted"));
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return ChatTranspile.Replace(instructions, nameof(string.Replace), [typeof(char), typeof(char)],
            AccessTools.Method(typeof(ChatText), nameof(ChatText.Escape)), 2, nameof(Chat_OnNewChatMessage_CharactersPatch));
    }
}

/// <summary>Messages to everyone keep their case in the chat window, and private whispers keep theirs and are marked.</summary>
[HarmonyPatch]
[Feature(Features.Case)]
internal static class Terminal_AddString_CasePatch
{
    private static MethodInfo TargetMethod()
    {
        return AccessTools.GetDeclaredMethods(typeof(Terminal)).FirstOrDefault(method => method.Name == nameof(Terminal.AddString)
            && method.GetParameters().Length == 4 && method.GetParameters()[0].ParameterType.Name == "PlatformUserID");
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return CaseTranspile.Apply(instructions, nameof(Terminal_AddString_CasePatch));
    }
}

/// <summary>The same for the text above a speaker's head.</summary>
[HarmonyPatch(typeof(Chat), nameof(Chat.AddInworldText))]
[Feature(Features.Case)]
internal static class Chat_AddInworldText_CasePatch
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return CaseTranspile.Apply(instructions, nameof(Chat_AddInworldText_CasePatch));
    }
}

internal static class CaseTranspile
{
    public static IEnumerable<CodeInstruction> Apply(IEnumerable<CodeInstruction> instructions, string patch)
    {
        IEnumerable<CodeInstruction> upper = ChatTranspile.Replace(instructions, nameof(string.ToUpper), Type.EmptyTypes,
            AccessTools.Method(typeof(ChatText), nameof(ChatText.ShoutCase)), 1, patch);
        return ChatTranspile.Replace(upper, nameof(string.ToLowerInvariant), Type.EmptyTypes,
            AccessTools.Method(typeof(ChatText), nameof(ChatText.WhisperCase)), 1, patch);
    }
}

/// <summary>
/// An Everyone message's text floats above the sender's head when they're nearby, as normal chat does; the game would
/// leave it where they stood. A private whisper has no floating text.
/// </summary>
[HarmonyPatch(typeof(Chat), nameof(Chat.AddInworldText))]
[Feature(Features.Modes)]
internal static class Chat_AddInworldText_SpeakerPatch
{
    private static bool Prefix(ref GameObject go, long senderID, Talker.Type type, string text)
    {
        if (ChatText.IsPrivate(text))
        {
            return false;
        }

        if (go == null && type != Talker.Type.Ping)
        {
            go = ChatSender.SpeakerOf(senderID);
        }

        return true;
    }
}
