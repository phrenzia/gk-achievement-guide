# GK Quest Helper (Graveyard Keeper mod)

A BepInEx 5 plugin that adds a parchment "ledger" overlay under the day tracker, a full journal, and an in-world trail.

## In game

| Key / action | What it does |
|---|---|
| Click the footsteps on a row | Tracks it: trail, marker and glow. Only one entry is tracked at a time; click again to stop. Greyed-out footsteps = not tracked |
| Click (or right-click) a row | Opens that entry in the journal |
| Click a research row in Do Next, or **Go ›** / **Show in research** in the journal | Closes the journal, opens the game's research screen on the right tab, and puts a pulsing gold frame around the tech to research |
| Hover a row | Text that doesn't fit scrolls slowly to the end, then eases back |
| **J** | Opens / closes the full Keeper's Journal (Esc also closes it) |
| **G** | Shows / hides the trail |
| **F6** | Folds the overlay to one line, then hides it, then shows it again |
| Drag the "Quests & Tasks" title | Moves the panel (position is saved) |

* **Quests & Tasks**: story quests and the NPC tasks from the game's own NPC list, 5 per page. Tabs: All / Quests / Heard.
* **Heard**: when an NPC line mentions a day ("Day of Wrath", "tomorrow", "in 3 days", "next week"…), it becomes a dated task with a countdown. A short note pops up when this happens.
* **Day-locked tasks**: the game writes days in task text as small icons ("Talk with the Merchant on ⟨icon⟩"). The helper spells them out ("Day of Gluttony") and adds where that NPC will be and how many days away it is.
* **Weekly visitors**: Astrologer (Sloth, Lighthouse), Inquisitor (Wrath, Witch Hill), Merchant (Gluttony, Village), Ms Charm (Lust, tavern) and Bishop (Pride, Church), taken from what the game's own dialogue says. The helper also notes where it actually sees each visitor, so this gets more accurate as you play.
* **Do Next**: a ranked list built from your save. Tasks that can only be done today go first, then tomorrow's. Day-locked tasks further out drop down and show their day. After those come research you can afford, other NPC tasks, quests and nearly finished achievements.
* **Journal (J)**: tabs for Quests, Heard, Do Next, Research and Achievements. Each entry has a checklist (with day and place under day-locked steps), what you need (have / need), reward, why it matters, and your own notes. "This Week" shows each day's visitors, NPC tasks and heard events.
* **Trail**: a faint dotted path to the target (it follows the game's pathfinding where it can), a glow ring and marker on the target, and an arrow on the screen edge when it's off-screen.

## Settings

`BepInEx/config/gkquesthelper.ledger.cfg` is created on first launch: panel position and scale, trail opacity, hotkeys, hide-in-menus, and dialogue logging.

Your heard events, notes and pins are saved per save slot in `BepInEx/config/GKQuestHelper/<save>.json`.
Every NPC line is logged to `BepInEx/config/GKQuestHelper/dialogue_log.txt` (turn off with `LogDialogue`). Send that file over if a dated line wasn't caught.

## Building

Needs the .NET SDK (8+). `dotnet build -c Release` builds and copies the DLL into
`<game>/BepInEx/plugins/GKQuestHelper/`. If the game is installed elsewhere, pass `-p:GameDir="D:\path\to\Graveyard Keeper"`.

## Uninstall

Delete `BepInEx/plugins/GKQuestHelper`. To remove BepInEx itself, also delete `BepInEx/`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` and `changelog.txt` from the game folder.

## Known limits (v0.1)

* "Do Next" is a scoring heuristic over your save, not a hand-written walkthrough.
* Heard detection reads English dialogue.
* The trail is a straight line where the game's pathfinding has no route (e.g. indoors to outdoors).
* Achievement names come from internal IDs where the game has no display name.
