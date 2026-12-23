# GK Achievement Guide (Graveyard Keeper mod)

A BepInEx 5 plugin that walks you through every achievement step by step, with a parchment "ledger" overlay under the day tracker, a full journal, and an arrow beside your character pointing where to go.

## In game

| Key / action | What it does |
|---|---|
| Click the footsteps on a row | Tracks it: direction arrow, marker and glow. Only one entry is tracked at a time; click again to stop. Greyed-out footsteps = not tracked |
| Click (or right-click) a row | Opens that entry in the journal |
| Click a research row in Ongoing, or **Go ›** / **Show in research** in the journal | Closes the journal, opens the game's research screen on the right tab, and puts a pulsing gold frame around the tech to research |
| Hover a row | Text that doesn't fit scrolls slowly to the end, then eases back |
| **J** | Opens / closes the full Keeper's Journal (Esc also closes it) |
| **G** | Shows / hides the direction arrow and glow |
| **F6** | Folds the overlay to one line, then hides it, then shows it again |
| Drag the "Achievement Guide" title | Moves the panel (position is saved). Drop it back under the day circle to pin it there again |

* **Achievement Guide** (the overlay panel): walks you through every achievement (base game, Stranger Sins, Game of Crone, Better Save Soul) one concrete step at a time, like a quest addon. It shows the goal you're on, the one thing to do now, where to go and on which day, and a pip per step. The trail and glow point at that step's place automatically. When an NPC is away or indoors, the trail goes to where they turn up or the building's entrance.
* **Steps tick themselves off** from your save: NPC tasks, achievements, buildings, research and items. Gerry's 17 artifacts each have their own steps, with where to dig or who to ask, what's missing for the next tavern event, and whether Gerry will take the artifact yet. Other long chains show the game's own current task for that NPC. If a step can't be detected (buying something, for instance), press **Step done**; **<** undoes that.
* **Only what you can do right now**: a step reaches the tracker only once the game has actually given you its task and its day has come (a weekly visitor's day, for instance). Story tasks that open later goals are queued too. Everything else waits in the journal (Route tab), with the reason. The list scrolls with the mouse wheel or its scrollbar when there is more than fits. Click any line under "You can also do now" (or **Guide me through this** in the journal) to switch goals.
* **How to do it, worked out from the game's own recipes**: a step like "make 3 gold-star carved marble" expands into the research you still need (with its point cost; click it to open the tech tree), the workbench to build or upgrade, each ingredient with how many you carry, and the final craft. The trail follows the first unfinished line.
* **Missable and choice warnings**: goals with a missable achievement or a story choice say so up front (Exterminate!'s golems, Lady Beatrice's offer, betraying Gerry, Research Obsidian, the portal ending).
* **Safety copies**: while a goal with a one-way choice is open, your last save from before the choice is kept as an extra slot in the load menu ("Before: ..."), and your last 10 saves are kept in `BepInEx/config/GKQuestHelper/backups` (`SafetyCopies`, on by default).
* **Pallet fix**: "Put beer on the pallets" now also completes with the pallet that comes with the tavern, and with crates.
* **Ongoing**: the counted achievements that run alongside everything (bodies, slices, research orbs, dishes, alchemy, fish, health potions, deaths), with a live list of what you haven't cooked, mixed or caught yet and where each fish bites best, plus up to 3 research items you can do now.* **Heard**: when an NPC line mentions a day ("Day of Wrath", "tomorrow", "in 3 days", "next week"…), it becomes a dated reminder, shown on the route step for that NPC and in the This Week calendar.
* **Day-locked tasks**: the game writes days in task text as small icons. The helper spells them out ("Day of Gluttony") and adds where that NPC will be and how many days away it is.
* **Weekly visitors**: Astrologer (Sloth, Lighthouse), Inquisitor (Wrath, Witch Hill), Merchant (Gluttony, Village), Ms Charm (Lust, tavern) and Bishop (Pride, Church).
* **Journal (J)**: tabs for Guide (open goals), Route (every goal, locked ones too), Ongoing and Achievements. Each goal has its full step list, the achievements it earns, warnings and your own notes. "This Week" shows day-locked guide steps, visitors, NPC tasks and heard events; click any of them to see what it is and which goals need it.* **Trail**: a faint dotted path to the target (it follows the game's pathfinding where it can), a glow ring and marker on the target, and an arrow on the screen edge when it's off-screen.

## Settings

`BepInEx/config/gkquesthelper.ledger.cfg` is created on first launch: panel position and scale, arrow opacity, hotkeys, and dialogue logging. The panel stays up while game windows are open; the arrow hides until you close them. The panel and arrow sit underneath the game's own speech bubbles, windows and hints (`BehindGameUi`, on by default). Point icons over graves and decorations are hidden while they are behind the panel.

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
* The arrow points in a straight line, so it can point at a wall when the way round is longer (indoors to outdoors aims at the building entrance instead).
* Achievement names come from internal IDs where the game has no display name.
