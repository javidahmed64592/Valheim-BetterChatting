# Changelog

## 0.1.0

- **Typing indicator:** an animated "..." bubble above the head of a nearby player who is typing, and "Name is typing..." above the chat window for anyone typing. Settings: `ShareTyping`, `ShowBubbles` and `ShowTypingLine` under `[Typing]`.
- **Chat modes:** messages go to everyone on the server by default, shown in a shout's yellow so they stand out from nearby chat (players without the mod see normal chat). Tab in an empty chat box switches between Everyone and Nearby (vanilla's 25 metres). `/a` and `/n` pick one for a single message, and `/s` still shouts. Setting: `DefaultMode`.
- **Private whispers:** `/w <player> <message>` reaches only that player, with Tab completing the name. Vanilla's whisper went to anyone within 5 metres.
- **`<` and `>`** show in messages instead of being removed, without allowing formatting codes.
- **Letter case:** shouts keep their case (still yellow), and private whispers aren't lower-cased. Setting: `ShoutKeepsCase`.
- **The chat window** stays open 10 seconds after a message instead of 3. Setting: `HideDelay`.
