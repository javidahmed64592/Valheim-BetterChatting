"""The README's pictures, taken in the real game with Valheim-DevHarness.

Each check sets a scene up with what chat.py does and saves a picture to images/. Look at every picture before using
it, and start a new session for them, so that the chat has nothing from earlier in it. In Valheim-BetterChatting, run
`devharness --profile Dev check game-checks/screenshots.py --use bin/Release/BetterChatting.dll --size 1600x900`.

To show the bubble and the chat larger, the README's typing picture is cut down to them with
`magick images/typing.png -crop 1300x500+300+390 +repage images/typing.png`.
"""

import sys
import time
from pathlib import Path

# DevHarness loads this file by its path, so chat.py next to it can only be imported like this.
sys.path.insert(0, str(Path(__file__).parent))

import chat

MODS = chat.MODS
PLAYERS = chat.PLAYERS
SERVER = chat.SERVER
MODS_OF = chat.MODS_OF

IMAGES = Path(__file__).parent.parent / "images"
PLACE = (-283, 283)  # Flat and open, away from the start stones.


def before_each(game, second, third):
    """Stand together in the open and unhurt, alone, at midday in clear weather, with the chat closed."""
    if not chat.start:
        chat.start.update(game.state())
        chat.start["position"] = [PLACE[0], chat.start["position"][1], PLACE[1]]
        for player in (game, second, third):
            player.cheat("god", True)
            player.cheat("ghost", True)
    chat.before_each(game, second, third)
    for player in (game, second, third):
        player.console("heal")
    game.console("killall")  # Greylings watching from the trees, say.
    game.console("tod 0.5")
    game.console("env Clear")


def picture(game, name):
    """Save what the first player sees, with a moment for the screen to settle."""
    time.sleep(1)
    game.screenshot(IMAGES / f"{name}.png")


def find_player(game, name):
    """Return a player that a game sees."""
    return next(thing for thing in game.find("Player") if thing.get("name") == name)


def zoom(game, out):
    """Bring the camera as close to the player as it goes, then some steps back, so that it's the same every time."""
    game.controls.point((800, 450))
    for wheel, steps in (("wheelup", 15), ("wheeldown", out)):
        for _ in range(steps):
            game.controls.click(wheel)
            time.sleep(0.2)


def check_typing(game, second, third):
    """"Typing..." above the head of someone typing nearby, and who is typing above the chat."""
    chat.go(third, -40)
    chat.go(second, 4)
    second.look_at(find_player(second, "Harness"))
    hx, hy, hz = game.state()["position"]
    sx, _, sz = second.state()["position"]
    game.look_at([hx + (sx - hx) * 8, hy + 3, hz + (sz - hz) * 8])  # Level, past Second, rather than down at them
    zoom(game, 2)
    chat.say(game, "Anyone up for the swamp?")
    time.sleep(6)  # Words above a head go after 5 seconds, and the chat window after 10.
    chat.open_chat(second)
    second.controls.type("Wait for me at the")
    game.wait_until(lambda: chat.typing_line(game) and chat.bubbles(game), "the bubble and the typing line")
    time.sleep(1)
    # The dots count from one to three, a third of a second each: take the picture on three.
    game.wait_until(lambda: any(text["text"] == "Typing..." for text in chat.bubbles(game)), "three dots", timeout=2)
    game.screenshot(IMAGES / "typing.png")
    second.press("Escape")


def check_chat_modes(game, second, third):
    """A message to everyone, nearby chat, a whisper and a shout, with the chat box saying who the next one goes to."""
    chat.go(second, 300)
    x, y, z = chat.start["position"]
    third.move([x + 12, y, z - 4])
    zoom(game, 4)
    game.look_at([x + 30, y + 2, z])
    chat.say(second, "Found a crypt in the swamp, come and see!")
    chat.line_with(game, "Found a crypt")
    chat.say(third, "On my way")
    chat.line_with(game, "On my way")
    chat.say(second, "/w Harness Bring the <good> axe")
    chat.line_with(game, "good")
    chat.say(second, "/s Troll!")
    chat.line_with(game, "Troll!")
    chat.open_chat(game)
    picture(game, "chat_modes")
    game.press("Escape")
