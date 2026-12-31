# How to

## Set up a computer

| Software | Purpose | Needed |
| --- | --- | --- |
| Godot 4.8, .NET edition | Game engine | Yes |
| .NET SDK 10, 64-bit | Compiling and testing | Yes |
| Git | Version control | Yes |
| VS Code | Code editor | Recommended |
| Claude Code | AI-assisted development | Recommended |
| Krita | Hand-drawn textures and sprites | When art begins |
| Blender | 2.5D assets | Optional |

xUnit needs no install. `dotnet test` downloads it.

1. Install the tools and clone the repository.
2. Run `dotnet build` in the repository root.
3. In Godot, choose Import and select `game/project.godot`.
4. In Godot, open Editor > Editor Settings > Dotnet > Editor and select Visual Studio Code.
5. Open the repository root in VS Code and accept the recommended extensions.
6. To start the game from VS Code with F5, set an environment variable named `GODOT4` to the full path of the Godot executable, then restart VS Code.

## Add a simulation system

1. Add a folder for the system in `src/Abyssal.Simulation/`, such as `Atmosphere/`.
2. Store its state in chunk arrays, not in an object per tile.
3. Advance it from the shared fixed timestep. Do not give it its own update loop.
4. Pass in a seed for any randomness, so that results can be reproduced.
5. Add tests, including one that checks that resources are conserved where they should be.

## Add a gameplay or visual feature

Put rules that do not need Godot in a folder in `src/Abyssal.Gameplay/`, with tests. Put the feature's scene, scripts and assets together in one folder in `game/`, named after the feature. Scripts that extend Godot classes must be `partial`, and the file name must match the class name.

## Add balancing values

Keep machine stats, recipes, material properties and skill trees in JSON data files, not in code. See "Data files" in [architecture.md](architecture.md).

## Add a material

Add an entry to `src/Abyssal.Simulation/Data/materials.json`. Solids need `density` (kg per cubic meter) and `placedFraction` (the share of a tile one block fills), liquids need `density`, and gases need `molarMass` (kg per mole). A new solid can be placed with the next number key. Add `light`, a color, to make a material glow.

A solid is drawn in its plain `color` until it has its own art. To add art, save a seamless 256 by 256 pixel texture, which covers 8 by 8 tiles, as `game/world/textures/<id>.png`. Then copy a file in `game/world/solids/` to `<id>.tres` and point it at the texture. Paint it as if fully lit, without outlines. The current textures come from `art/make_tile_textures.py`, and any of them can be replaced by a hand-drawn file.

## Change the starting base or add a fixture

Edit the plan in `src/Abyssal.Gameplay/Base/starting_base.json`. Positions count from the top left of its `rows`, where `#` is hull, `*` is a lamp, `.` is air and `~` is sea. The lamps are also what lights the rooms.

A new machine or piece of furniture needs an entry in `fixtures.json`, with its size in tiles and any working parts, such as `battery` or `plantPot`, and a picture at `game/base/art/<id>.svg`. Draw 32 units per tile, as if fully lit. After Godot imports the picture, set its SVG scale to 4 and turn on mipmaps, so that it stays sharp when zoomed. A fixture with a `plantPot` also needs `<id>_plants.svg`, the plants alone, which rise from behind it.

Values for the character, such as how long a suit's oxygen lasts, are in `src/Abyssal.Gameplay/Player/player.json`.

## Change crew needs, skills or task types

Edit `src/Abyssal.Gameplay/Crew/crew.json` and rebuild. The file is checked when it loads, and `dotnet test` reports a mistake such as a skill that requires an unknown skill. List a skill after the skills it requires.

To let a skill unlock a tool or station, add it to `abilities` and name it in the skill. To make a hybrid skill, list two trees and require a skill from each.

## Add large art files

Decide whether to use Git LFS before committing the first large textures or Blender files, because moving them out of Git's history later means rewriting it.

## Upgrade Godot or .NET

Change every place in the same commit:

- Godot: `Godot.NET.Sdk` in `game/Abyssal.csproj`, `config/features` in `game/project.godot`, and the README and this file
- .NET: `global.json`, `TargetFramework` in every `.csproj` file, and the README and this file

Then run `dotnet test` and open the project in the new editor.
