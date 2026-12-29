# New Stairs

New Stairs is a Timberborn mod with ten stairs and a railing. The stairs stack: every piece ends where the next one starts, so you need no platforms in between. Each has its own Folktails and Iron Teeth model.

[Steam Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3862696113) · [mod.io page](https://mod.io/g/timberborn/m/new-stairs) · [All my Timberborn mods](https://github.com/IsaacMujica/timberborn-mods)

![All ten stairs and the railing, Folktails](pictures/01-all-folktails.jpg)

![All ten stairs and the railing, Iron Teeth](pictures/02-all-iron-teeth.jpg)

## What it does for players

| Stairs | Size | Science | What it is for |
|---|---|---|---|
| Turning Stairs | 2x2x1 | 200 | Up, around and back to the front |
| Alley Stairs | 1x2x1 | 250 | A gap one tile wide |
| Corner Stairs | 2x2x1 | 250 | Around a corner; turn every second one half round |
| Tower Stairs | 1x1x1 | 450 | The smallest way up |
| Gallery Stairs | 2x3x1 | 300 | A straight flight with a walkway beside it, three open sides |
| Grand Stairs | 3x3x1 | 400 | One wide flight that splits left and right |
| Stair House | 2x2x1 | 350 | Stairs inside walls, roof on the top piece only |
| Trunk Stairs / Drum Stairs | 2x2x3 | 600 | Three levels in one piece, a way out on each |
| Small Trunk Stairs / Small Drum Stairs | 2x2x1 | 250 | One level with leaves or a lid, no stairs on top |
| Plain Small Trunk Stairs / Plain Small Drum Stairs | 2x2x1 | 250 | The same without leaves or a lid |
| Railing | 1x1x1 | 100 | Closes the open edges of a platform or roof; beavers can still walk there |

- Beavers walk on the steps, and can get off on every level.
- Railings adapt: they open where a path joins or the next flight starts, and close where the floor ends.
- Only the top Stair House wears the roof.
- The coloured path line of a district follows the steps from floor to floor.
- Any 1x1 decoration fits in the middle of the Trunk and Drum Stairs, tall and small.
- Text in English and Spanish.

![Stairs stacked three high](pictures/03-stacks.jpg)

## Requirements

- Timberborn 1.1.2.9 or newer
- No other mods
- Optional: [Better Toolbar](https://github.com/IsaacMujica/timberborn-better-toolbar) 0.6.8 or newer, which sorts the stairs with its filters

## How it works

This describes version 0.1.3.2.

- **Ways:** each building lists its ways in its building file, like the game's own stairs. The game closes the ways of a building when another one stands on it, so every piece repeats the ways of its floor on its top floor. That is why stacks stay connected.
- **Walking line:** the mod adds a path transformer that replaces the straight line between two levels with the line over the steps. A beaver that gets a new route in the middle of a climb goes on from the step it stands on.
- **Cost:** the route cost of a flight is the length of the line over its steps, so beavers compare it fairly with other ways.
- **Railings and roofs:** each side of a floor has its own railing models. The mod shows the ones where no path joins. The roof is a separate model that is switched off while stairs stand on top.
- **Path line:** the game draws a straight line for each district. On the stairs the mod draws it again over the steps, only while the line is shown and only when the game marks it as changed.
- **First step:** a trodden path leads to the foot of the stairs, made from the game's own path models.
- **Railings at paths:** the mod adds a marker to the game's path, so that a path at the top of the stairs opens their railing.
- **No patches:** the mod does not use Harmony, and does no work per tick.
- **Decorations:** a trunk stands where four tiles meet, and the game places only on tiles. The mod moves the decoration to the middle and shows it at three quarters of its size.
- **What may stand on top:** stairs, paths and that one decoration, not houses. It is checked for new buildings only and never removes anything from a save.
- **Toolbar:** the stairs have a group of their own. When your mods add more groups than fit on the screen, the main bar gets a second row. With Better Toolbar they stay in the Paths group, under a filter.

![Gallery and Grand Stairs](pictures/04-gallery-grand.jpg)

![Trunk and Drum Stairs, with leaves, a lid or your own decoration](pictures/05-trunk-drum.jpg)

![The railing opens where stairs join](pictures/06-railing.jpg)

![The toolbar buttons](pictures/07-toolbar.jpg)

## Removing the mod

Save once with the mod, then remove it. The save still loads. Single stairs become platforms with the game's own stairs, so beavers can get down. Stacks and the tall Trunk and Drum Stairs become platforms without steps, so bring your beavers down first, or build stairs for the ones left up there. Put the mod back before you save again and your stairs return. Construction sites are not replaced, but what stands on an unfinished stairs stays in your town. How it works is in [removal/](removal).

## Known limits

- The Stair House has one door, at its front. On top of other stairs, turn it until the door is where the steps below come out.
- Press F to mirror a piece. Turn every second Corner Stairs one half round when you stack them.
- The effect on FPS was not measured.

## Build it yourself

You need bash (Git Bash works), the .NET SDK and your own copy of Timberborn. The game's files are not included here.

```bash
./build.sh "<Timberborn>/Timberborn_Data/Managed"
```

It writes the mod to `out/`, never to the Mods folder. `mod/` holds the finished models, icons, building files and texts. The models name the game's own materials, and the game draws them. The Python scripts that made the models are not included.

## Report a problem

Post in the Discussions tab of the [Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3862696113) and attach your full log:

1. Close the game right after the problem happens, because the log is replaced each time the game starts.
2. Press Win+R, paste `%USERPROFILE%\AppData\LocalLow\Mechanistry\Timberborn` and press Enter.
3. Take `Player.log`, or `Player-prev.log` if you already restarted the game.
4. If the game showed an error window, also take the newest zip from `Documents\Timberborn\Error reports`.
5. Upload the files to a file host and paste the link in your post, with what you were doing and your mod list.

## About

- Version described: 0.1.3.2. The version history is in the Workshop page's Change Notes.
- Made with the help of AI: AI tools were used to write, test and document this mod.
- Licence: [MIT](LICENSE). You may reuse and change this code if you keep the copyright notice. It covers this repository only, not the game or other mods.
- This is a fan-made mod. It is not made or endorsed by Mechanistry.
