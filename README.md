[![CI](https://img.shields.io/github/actions/workflow/status/javidahmed64592/valheim-betterchatting/ci.yml?branch=main&style=flat-square&label=CI&logo=github)](https://github.com/javidahmed64592/valheim-betterchatting/actions/workflows/ci.yml)
[![Package](https://img.shields.io/github/actions/workflow/status/javidahmed64592/valheim-betterchatting/package.yml?branch=main&style=flat-square&label=Package&logo=github)](https://github.com/javidahmed64592/valheim-betterchatting/actions/workflows/package.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)

# BetterChatting

Chat that reaches your friends: see when someone is typing, talk to everyone at any distance, whisper privately, and type any character.

In vanilla Valheim, normal chat only reaches players within 25 metres and the chat window closes after 3 seconds, so it's easy to miss a message. Shouting reaches everyone but writes it in capitals. BetterChatting fixes that and shows you who's in the middle of typing.

## Typing

While someone with the mod has their chat box open, an animated "Typing..." bubble floats above their head, and "Name is typing..." shows above your chat window wherever they are.

![Typing](https://github.com/javidahmed64592/Valheim-BetterChatting/raw/main/images/typing.png)

## Who You Talk To

Messages go to **everyone** on the server by default, in yellow so you can tell them from nearby chat. Press **Tab** in an empty chat box to switch for the session:

| Mode | Reaches | Looks like |
| ---- | ------- | ---------- |
| Everyone | Every player on the server | Yellow, in your own letter case |
| Nearby | Players within 25 metres (vanilla chat) | White |

![Chat Modes](https://github.com/javidahmed64592/Valheim-BetterChatting/raw/main/images/chat_modes.png)

The chat box says who your message will go to. To pick for a single message, start it with:

- `/a` for everyone, `/n` for players nearby, or `/s` to shout to everyone in yellow.
- `/w <player> <message>` to **whisper** to one player only. Tab completes their name. Vanilla's whisper went to anyone within 5 metres instead.

## Characters and Case

- `<` and `>` show up as typed. Vanilla removes them so nobody can send formatting codes; here they can't form one either.
- Messages to everyone keep your letter case, while `/s` shouts are in capitals as in vanilla, so you can tell them apart. Whispers aren't forced into lower case.
- The chat window stays open for 10 seconds after a new message, instead of 3.

## Configuration

Settings are in `BepInEx/config/javidahmed64592.betterchatting.cfg`: the default mode, the mode key, how long the chat stays open and the typing indicator.
Changes saved to the file apply straight away.

## Compatibility

- Players without the mod can still chat with you. They see your Everyone messages as normal white chat and your whispers as vanilla whispers, but don't see typing bubbles and still lose `<` and `>`.
- The server doesn't need the mod.
- Other mods that change the chat window or chat messages may conflict with this mod.
- If a game update breaks part of the mod, that part turns off on its own and the log says which one; the rest keeps working.
- This mod has not been tested with a gamepad, only with keyboard and mouse.

## Uninstalling

Nothing is saved to your world or character, so the mod can be removed at any time.

## License

This project is licensed under the MIT License - see the [LICENSE](https://github.com/javidahmed64592/Valheim-BetterChatting/blob/main/LICENSE) file for details.
