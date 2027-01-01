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
| skia-python | Drawing the base, machines and plants again | When changing art |
| Blender | Rendering the fish again, as its Python package `bpy` | When changing fish |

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

A solid is drawn in its plain `color` until it has its own art. To add art, save a seamless 1024 by 1024 pixel texture, which covers 16 by 16 tiles, as `game/world/textures/<id>.png`, and its normal map as `<id>_relief.png`. Turn on mipmaps for both in Godot's import settings. Then copy a file in `game/world/solids/` to `<id>.tres` and point it at the textures. Paint it as if fully lit, without outlines. Materials marked `structural` need no texture, because they are drawn from hull pieces. The current textures come from `art/make_tile_textures.py`, and any of them can be replaced by a hand-drawn file.

## Change the starting base or add a fixture

Edit the plan in `src/Abyssal.Gameplay/Base/starting_base.json`. Positions count from the top left of its `rows`, where `#` is hull, `*` is a lamp, `.` is air and `~` is sea. The lamps are also what lights the rooms. Supports under it appear by themselves. `groundLadder` leads from an opening in the outside deck to the ground, as deep as it is there.

A new machine or piece of furniture needs an entry in `fixtures.json`, with its size in tiles and any working parts, such as `battery` or `plantPot`, and a scene at `game/base/fixtures/<id>.tscn` with its origin at the lower left corner. Copy `bed.tscn` for furniture or `oxygen_synthesizer.tscn` for a machine. Copy `small_plant_pot.tscn` for something that grows. Add `window` to let the ocean show through the back wall behind it. Put screens and lamps that go dark with the base's power in the node group `needs_power`, unless the machine's own state already controls them.

Equipment that only decorates the outside needs an entry in `decorations.json`, with the side of the hull that holds it as `mount`, a place under `decorations` in the plan, and a picture at `game/base/decorations/<id>.png` with its relief. Draw it in `art/drawing/decorations.py`.

A new fish or wild plant needs an entry in `src/Abyssal.Gameplay/Wildlife/wildlife.json` and a scene at `game/wildlife/species/<id>.tscn`. Copy `mudback.tscn` or `kelp_tall.tscn`.

Values for the character, such as how long a suit's oxygen lasts, are in `src/Abyssal.Gameplay/Player/player.json`.

## Make or replace art

Sprites have 128 pixels per tile and are painted as if fully lit. Each is up to three files: `<name>.png`, `<name>_relief.png` (a normal map, green pointing up) and `<name>_glow.png` (only the parts that give light). Godot builds mipmaps for new pictures by itself.

The base, its supports, machines and furniture, and the plants and rocks of the seabed are drawn by the scripts in `art/drawing`. Install their packages with `pip install skia-python pillow numpy`, then run for example `python art/drawing/fixtures.py bed`. `kit.py` holds the palette and the rules of the style, so use it for new pieces:

- Shapes are flat plates with a dark line of 4 to 6 pixels and cut corners. Give each shape a height, and `kit.py` shades its edges from above and makes the relief.
- Navy is for the hull, slate for secondary structure, ceramic gray for frames and machines, graphite for seals and recesses. Amber marks moving parts, handles and hazards, cyan is for screens, and orange for fabric. Red is kept for emergencies.
- Do not paint light, text or the state of a machine into a picture.

The fish come from `art/blender`, which needs `pip install bpy pillow numpy` and the Python version that `bpy` asks for. Painting over a picture works too, as long as its size and joints stay the same. A later run of the script replaces the painting.

The interface takes all colors, fonts and borders from `game/ui/theme.tres`. Pictures of the solids come from `art/make_material_icons.py`, and a solid without one shows its plain color. The font is Barlow Semi Condensed, under the license beside it.

| Art | State |
| --- | --- |
| Hull, rooms, supports, lamps, windows, ladder, hatches, furniture, floodlights, machines and plant pots | Finished set in the look that Zach approved |
| Decorations outside the base | First finished set |
| Seabed plants, coral and rocks | First finished set |
| Fish that can be caught | First version, to be improved |
| Distant ocean with fish and jellyfish, rock, dirt and sand | First finished set |
| The player, Mara, Tomas and the diving suit | Cut from Zach's reference picture, for Zach to review |
| Interface panels, icons and font | First finished set |
| Large sea life | Missing, to be made by an artist |

## Change who the crew are, or when they work on the base

Edit `src/Abyssal.Gameplay/Crew/base_crew.json` and rebuild. It holds each member's name, first skill and starting needs, and the limits at which they maintain machines and gather fuel. Every member needs a bed in the base.

## Add a person

The layers in `game/characters` are the original art of the crew, and are painted by hand or cut from a picture. No script makes them.

1. Make a folder in `game/characters/people` with `head`, `hair`, `face`, `near_arm` and `far_arm`, each with a `_relief` picture. Start from copies of someone else's, because every layer must keep its canvas and its place on it. The canvas is 230 by 540 pixels, at 297 pixels per meter.
2. `face` holds 16 frames of 48 by 52 pixels: the expressions in the order of `FaceExpression`, then the same ones with closed eyes.
3. For a new variation of the uniform, make a folder in `game/characters/outfits` with `torso`, `near_arm`, `far_arm`, `near_leg` and `far_leg` in the same way. The arms end at the cuffs.
4. Add a `look.tres` to the person's folder. It names the body, hair and outfit, and each can come from someone else.
5. Use the folder's name as the `Person` of a `CharacterRig`. `CrewView` lists the looks of the crew in order.

Limbs bend at the joints in `UniformFigure.tscn` and `SuitFigure.tscn`. Each layer needs some art hidden under its neighbor, such as the top of a leg under the belt, so that no gap opens when it moves. The diving suit is on a canvas of 270 by 620 pixels. After changing it, run `python art/drawing/fixtures.py suit_locker`, which hangs it in the locker.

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
