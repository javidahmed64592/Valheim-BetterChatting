# Better Chatting: Design

What the mod is meant to be, how its parts fit together, and what was decided on the way. How each part works in detail is in the comments of its class.

## Aim

A chat that does what players expect: what you type reaches everyone, whispers are private, text shows as you typed it, and you can see who is typing.

Players with and without the mod can always chat with each other, so it isn't required (`NotEnforced`).

## How It Works

1. **Sending** (`ChatSender`): a message goes by the current mode, or by its prefix: `/a` to everyone, `/n` to players nearby, `/w <player>` to one player.
2. **Everyone and private whispers** use the game's own `ChatMessage`, the message behind shouts, as it's shown whatever the distance. Players without the mod see an Everyone message as normal chat and a whisper as a vanilla whisper. An invisible character in the text tells the mod which kind it is.
3. **Showing** (`ChatText`): the game replaces every `<` and `>` with a space, so nobody can send formatting tags. Here an invisible space goes after each `<` instead: the text shows as typed, and still can't become a tag.
4. **Typing** (`Typing/`): the RPC `BetterChatting_Typing` goes out when you start or stop, and every 2 seconds in between. Without news for 5 seconds, a player no longer counts as typing. Players without the mod ignore it.

## Saved Data

None, apart from the settings.

## Decisions

- **Two modes, Everyone and Nearby**, and Everyone is the default. `Tab` switches while the chat box is empty. A Shout mode was dropped; `/s` still shouts.
- **Whispers are private.** The game's whisper goes to everyone within 5 metres.
- **Letter case stays as typed.** Everyone messages are yellow like shouts, and only real shouts are in capitals.
- **The chat stays open for 10 seconds by default** after the last message.
- **Who is typing** shows as a "Typing..." bubble above players within 50 metres, and as a line above the chat for anyone, however far away. Typing a command doesn't count.
  - The bubble is a word because three dots alone are a few pixels wide and easy to miss. Its dots count from one to three; the ones not yet shown are there but invisible, so the centred word doesn't move.

## Good to Know

- `Chat.m_chatWindow` covers the whole screen. Place things by `m_output` instead.
