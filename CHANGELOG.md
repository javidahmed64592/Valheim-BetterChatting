# Changelog

## 0.1.0

- **Typing indicator:** an animated "Typing..." bubble above the head of a nearby player who is typing, and "Name is typing..." above the chat window for anyone typing. Settings: `ShareTyping`, `ShowBubbles` and `ShowTypingLine` under `[Typing]`.
- **Chat modes:** messages go to everyone on the server by default, shown in a shout's yellow so they stand out from nearby chat (players without the mod see normal chat). Tab in an empty chat box switches between Everyone and Nearby (vanilla's 25 metres). `/a` and `/n` pick one for a single message, and `/s` still shouts. Setting: `DefaultMode`.
- **Private whispers:** `/w <player> <message>` reaches only that player, with Tab completing the name. Vanilla's whisper went to anyone within 5 metres.
- **`<` and `>`** show in messages instead of being removed, without allowing formatting codes.
- **Letter case:** messages to everyone keep your case, while `/s` shouts stay in capitals, so the two are easy to tell apart. Private whispers aren't lower-cased.
- **The chat window** stays open 10 seconds after a message instead of 3. Setting: `HideDelay`.
- **Settings apply live:** saving the config file applies the changes straight away, without a restart. The log lists the settings that changed.
