<h1 align="center">BHL Save Editor</h1>

<p align="center">Change what your characters in <a href="https://store.steampowered.com/app/1122490">Battleheart Legacy</a> have done and can do.</p>

<p align="center">
  <img src="screenshots/quests.png" alt="The quests with their state, and a note by the makers of the game about one of them" width="600">
</p>

<h2>👀・What it does</h2>

In the list of characters, click the gear and then the pencil. While you play, press <kbd>F4</kbd> on the map or in a level.

<p align="center"><img src="screenshots/button.png" alt="The pencil beside a character, with the button of Save Sharing next to it" width="600"></p>

- **Hero:** level, gold, attributes and attribute points, and further down crit, speed, health, dodge and everything else from the character screen
- **Quests:** all 80 steps the game keeps track of, each with the note its makers left about it
- **Places:** hide them, find them, or mark them as visited
- **Skills:** learn or forget every skill and passive. A learned one goes into the first free place, as with a trainer
- **World:** put treasures back, bring dead people back, reopen places, hand out keys, set the arena record and New Game+
- **Copies:** go back to how a save was before, or delete copies you don't need

Nothing counts until you click "Save changes", and before that the mod keeps a copy of the save in `BepInEx/config/BHL save copies`.

| Hero | Places |
| :---: | :---: |
| <img src="screenshots/hero.png" alt="Level, gold and attributes with arrows to change them" width="400"> | <img src="screenshots/places.png" alt="The list of places, each hidden, found or visited" width="400"> |

| Crit, speed and more |
| :---: |
| <img src="screenshots/stats.png" alt="Crit at +25%, movement speed at +50% and attack speed at +10%" width="400"> |

### Good to know

- The game never saves crit, speed and the like. It works them out from your attributes, skills and equipment. What you set here comes on top, stays in the save of this character, and only counts while this mod is installed.
- The list of quests gives away the story.
- The game expects quests in an order. If you skip steps, somebody may have nothing more to say. Then go back with a copy.
- If you save changes in a level, you are back on the map when you close the window.

<h2>⚙️・Settings</h2>

Change them in [BHL Mod Manager](https://github.com/Master3307/BHL-Mod-Manager), or in the file of this mod in `BepInEx/config`.

| Setting | At first | |
| :--- | :---: | :--- |
| Key | F4 | Opens and closes the save editor. |
| Copies to keep | 50 | Before every change, the save editor keeps a copy of the save. When there are more than this, the oldest go. |

<h2>📦・Install</h2>

**The easy way:** `Battleheart-Legacy-Mods.zip` from [the mod manager's releases](https://github.com/Master3307/BHL-Mod-Manager/releases) has an installer for Windows, Linux and Steam Deck, with this mod and all others from the family.

**By hand:** with [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (32-bit, `win_x86`) in the game folder, put `BHLSaveEditor.dll` and `BHLLibrary.dll` from [BHL Library](https://github.com/Master3307/BHL-Library) into `BepInEx/plugins`.

To remove the mod, use the mod manager or delete the file. Your saves keep working.

<h2>🧩・More</h2>

- **[All mods](https://github.com/Master3307/BHL-Mod-List)**: every mod for the game, with pictures of what they do
- **[Mod Manager](https://github.com/Master3307/BHL-Mod-Manager)**: install, update and set up mods inside the game
- **[Library](https://github.com/Master3307/BHL-Library)**: the shared engine behind the mods
- **[Modding guide](https://bhl-modding-guide.master3307.org)**: play with mods or make your own, step by step

<h2>🔨・Build</h2>

With the [.NET SDK](https://dotnet.microsoft.com/download) installed, and the folder of [BHL Library](https://github.com/Master3307/BHL-Library) next to this one:

```sh
dotnet build -c Release
```

You find the mod in `bin/Release/net35`.

<h2>❕・Credits</h2>

Battleheart Legacy is made by Mika Mobile. This is a fan mod, not made or supported by them, and it contains no game files. The mod is vibecoded with [Claude AI](https://claude.com/claude-code) and released under the [MIT License](LICENSE).
