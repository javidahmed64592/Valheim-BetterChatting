"""Chatting between players, in the real game with Valheim-DevHarness.

Harness and Second have the mod. Third and the dedicated server don't. In Valheim-DevHarness/runner, run
`uv run devharness --profile Dev check ../../Valheim-BetterChatting/game-checks/chat.py`, with
`--use ../../Valheim-BetterChatting/bin/Release/BetterChatting.dll` to check a build instead of the profile's version.
"""

import time

MODS = ["BetterChatting"]
PLAYERS = 3
SERVER = True
MODS_OF = {"Third": [], "Server": []}

YELLOW = "#FFEB04FF"
WHITE = "#FFFFFFFF"
WHISPER = "#D9B3FF"
MARK = "​"  # After each "<", so it can't start a formatting code.

start = {}


def before_each(game, second, third):
    """Stand together with the chat closed."""
    if not start:
        start.update(game.state())
        game.console("tod 0.5")
        for player in (game, second, third):
            player.cheat("god", True)
            player.cheat("ghost", True)
    for player, east in ((game, 0), (second, 3), (third, -3)):
        if not player.state()["takesInput"]:
            player.press("Escape")
        player.wait_until(lambda player=player: player.state()["takesInput"], f"{player.name} to take input")
        go(player, east)


def go(player, east):
    """Put a player some metres east of where the first one arrived, and wait until they're there."""
    x, y, z = start["position"]
    if abs(player.state()["position"][0] - x) > 100 or abs(east) > 100:
        player.console(f"goto {x + east:.0f} {z:.0f}")
        player.wait_until(lambda: abs(player.state()["position"][0] - x - east) < 5, f"{player.name} to get there", 30)
        player.wait_until(lambda: player.state()["takesInput"], f"{player.name} to arrive", 30)
        time.sleep(2)
    else:
        player.move([x + east, y, z])
        time.sleep(0.5)


def open_chat(player):
    """Open the chat box."""
    player.press("Enter")
    player.wait_until(lambda: not player.state()["takesInput"], f"{player.name}'s chat to open")


def say(player, text):
    """Type a message and send it."""
    open_chat(player)
    player.controls.type(text)
    player.press("Enter")
    player.wait_until(lambda: player.state()["takesInput"], f"{player.name}'s chat to close")


def texts(player):
    """Return everything on a player's screen."""
    return player.windows()["texts"]


def lines(player):
    """Return the lines in a player's chat window, while it shows."""
    return [line for text in texts(player) if "<color=orange>" in text["text"] for line in text["text"].splitlines()]


def line_with(player, words, timeout=5):
    """Wait for a line in a player's chat with some words, whatever their case, and return it."""

    def find():
        return next((line for line in reversed(lines(player)) if words.lower() in line.lower()), None)

    return player.wait_until(find, f"{player.name} to see {words!r}", timeout)


def expect_unseen(player, words):
    """Fail if a player gets a message within a few seconds."""
    time.sleep(2)
    player.expect(not any(words.lower() in line.lower() for line in lines(player)), f"{player.name} shouldn't see {words!r}")


def typing_line(player):
    """Return the line that says who's typing, if it shows."""
    return next((text for text in texts(player) if text["text"].endswith("typing...")), None)


def bubbles(player):
    """Return the "Typing..." bubbles above heads."""
    return [text for text in texts(player) if text["text"].startswith("Typing.")]


def check_typing_nearby(game, second):
    """While someone near types, "Typing..." is above their head and a line above the chat."""
    game.look_at(next(thing for thing in game.find("Player") if thing.get("name") == "Second"))
    open_chat(second)
    line = game.wait_until(lambda: typing_line(game), "the typing line")
    game.expect(line["text"] == "Second is typing...", f"it says {line['text']!r}")
    game.wait_until(lambda: bubbles(game), "a bubble above Second's head")

    second.press("Escape")
    game.wait_until(lambda: not typing_line(game) and not bubbles(game), "both to go away")


def check_typing_line_is_above_the_chat(game, second):
    """The line doesn't cover the chat's own text, however long that gets."""
    for number in range(12):
        game.console(f"say filler {number}")
    open_chat(second)
    open_chat(game)
    line = game.wait_until(lambda: typing_line(game), "the typing line")
    chat = next(text for text in texts(game) if "<color=orange>" in text["text"])
    _, _, _, bottom = line["box"]
    _, top, _, _ = chat["box"]
    game.expect(top - 30 < bottom <= top + 3, f"the line ends at {bottom} and the chat starts at {top}")
    game.expect(line["box"][1] > 0, f"the line should be on the screen: {line['box']}")
    second.press("Escape")


def check_typing_far_away(game, second):
    """From far away there's only the line."""
    go(second, 300)
    open_chat(second)
    game.wait_until(lambda: typing_line(game), "the typing line")
    game.expect(not bubbles(game), "there shouldn't be a bubble")
    second.press("Escape")


def check_commands_are_not_typing(game, second):
    """Nobody is told about a command being typed."""
    open_chat(second)
    second.controls.type("/w")
    game.wait_until(lambda: not typing_line(game), "the line to go away")
    time.sleep(2.5)
    game.expect(not typing_line(game), "it should stay away")
    second.controls.type(" ")
    second.press("Escape")


def check_everyone(game, second, third):
    """A message reaches everyone however far away, in yellow and as it was typed; without the mod it's normal chat."""
    go(second, 300)
    say(second, "Hello Everyone <b>1</b>")
    line = line_with(game, "Hello Everyone")
    game.expect(YELLOW in line, f"it should be yellow: {line}")
    game.expect(f"Hello Everyone <{MARK}b>1<{MARK}/b>" in line, f"it should be as it was typed: {line}")
    game.expect("Second" in line, f"it should say who sent it: {line}")
    line = line_with(third, "Hello Everyone")
    third.expect(WHITE in line and "<b>" not in line, f"it should be as in the plain game: {line}")


def check_nearby(game, second, third):
    """Nearby reaches 25 metres. Tab changes to it and back, and /n is for one message."""
    open_chat(second)
    second.press("Tab")
    second.wait_until(lambda: any("players nearby" in text["text"] for text in texts(second)), "the chat to say so")
    second.controls.type("near two")
    second.press("Enter")
    for player in (game, third):
        line = line_with(player, "near two")
        player.expect(WHITE in line, f"it should be white: {line}")
    go(second, 45)
    say(second, "near three")
    expect_unseen(game, "near three")
    open_chat(second)
    second.press("Tab")
    second.press("Escape")
    say(second, "/n near four")
    expect_unseen(game, "near four")
    say(second, "far five")
    line_with(game, "far five")


def check_whisper(game, second, third):
    """A whisper reaches only the player it's for, as it was typed."""
    say(second, "/w harness My Secret 6")
    line = line_with(game, "My Secret 6")
    game.expect(WHISPER in line and "My Secret 6" in line, f"it should be a whisper as it was typed: {line}")
    game.expect("Harness" in line_with(second, "My Secret 6"), "Second should see who it went to")
    expect_unseen(third, "My Secret 6")


def check_whisper_without_the_mod(game, second, third):
    """A player without the mod gets whispers too."""
    go(second, 300)
    say(second, "/w Third psst 7")
    line_with(third, "psst 7")
    expect_unseen(game, "psst 7")


def check_whisper_to_nobody(second):
    """A name nobody has is answered, and nothing is sent."""
    say(second, "/w Nobody hello 8")
    second.wait_until(lambda: any("Nobody" in text["text"] for text in texts(second)), "an answer")


def check_shout(game, second, third):
    """A shout is in capitals, so it can be told from a message to everyone."""
    go(second, 300)
    say(second, "/s Over Here 9")
    for player in (game, third):
        line = line_with(player, "over here 9")
        player.expect("OVER HERE 9" in line and YELLOW in line, f"it should be a shout: {line}")


def check_chat_from_a_player_without_the_mod(game, third):
    """Their messages show as in the plain game."""
    say(third, "plain 10")
    line = line_with(game, "plain 10")
    game.expect(WHITE in line and "Third" in line, f"it should be white and say who sent it: {line}")


def check_the_chat_stays_open(game, second, third):
    """The chat stays open for 10 seconds after a message, and 3 without the mod."""
    time.sleep(11)
    game.expect(not lines(game), "it should be closed before")
    say(second, "still here 11")
    line_with(game, "still here 11")
    line_with(third, "still here 11")
    time.sleep(6)
    game.expect(lines(game), "it should still be open after 6 seconds")
    third.expect(not lines(third), "it should be closed without the mod")
    time.sleep(6)
    game.expect(not lines(game), "it should be closed after 12 seconds")
