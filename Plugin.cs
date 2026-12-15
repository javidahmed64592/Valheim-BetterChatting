using BepInEx;
using BepInEx.Logging;

using BetterChatting.Chatting;
using BetterChatting.Core;
using BetterChatting.Typing;

using HarmonyLib;

using Jotunn.Utils;

namespace BetterChatting;

/// <summary>
/// Client-side chat improvements. Everything goes through messages the game already understands, plus one typing
/// message that players without the mod ignore, so players with and without it can still chat with each other.
/// </summary>
[BepInPlugin(PluginGUID, PluginName, PluginVersion)]
[BepInDependency(Jotunn.Main.ModGuid)]
[NetworkCompatibility(CompatibilityLevel.NotEnforced, VersionStrictness.None)]
public class BetterChattingPlugin : BaseUnityPlugin
{
    public const string PluginGUID = "javidahmed64592.betterchatting";
    public const string PluginName = "Better Chatting";
    public const string PluginVersion = "0.1.0";

    internal static ManualLogSource _log;

    private Harmony _harmony;

    private void Awake()
    {
        _log = Logger;
        ChatModes.BindConfig(Config);
        ChatText.BindConfig(Config);
        TypingIndicator.BindConfig(Config);
        Translations.Load();

        _harmony = new Harmony(PluginGUID);
        _ = SafePatcher.PatchAll(_harmony, Config, Logger);

        ConfigReload.Watch(this, Logger);
    }

    private void OnDestroy()
    {
        ConfigReload.Stop();
        _harmony?.UnpatchSelf();
    }
}
