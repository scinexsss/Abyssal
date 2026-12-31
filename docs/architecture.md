# Architecture

These are the design decisions for Abyssal. The project structure exists; the tile world is built, and the other systems listed below are planned.

## The most important rule

**Never make a simulated tile its own Godot node.** Tile information lives in arrays, grouped into chunks. The simulation runs on those arrays independently of Godot, and `TileMapLayer` nodes display the results. This lets the colony grow without per-tile node overhead.

## Layers

| Layer | Technology | Location | Planned responsibilities |
| --- | --- | --- | --- |
| Presentation | Godot | `game/` | 2D sprites, animations, lighting, shaders, ocean backgrounds, UI, player input |
| Gameplay | C# | `game/` | Crew AI, construction, inventory, automation, research, player control |
| Simulation | Pure C# | `src/Abyssal.Simulation/` | Gas and oxygen, water and pressure, heat transfer, electrical networks, pipes and ventilation, ocean currents |
| World data | Pure C# | `src/Abyssal.Simulation/` | Chunk-based tile storage, material properties, environmental state, save data |

Dependencies point one way: presentation uses gameplay, gameplay uses the simulation, and the simulation uses world data. The simulation never references Godot. `ArchitectureTests` fails if it does.

World data shares a project with the simulation because every simulation system reads and writes it. Gameplay shares the Godot project until there is a reason to separate it.

## How a change reaches the screen

1. Gameplay sends a command to the simulation, such as "build a wall here".
2. The simulation advances in fixed timesteps, updating the active chunks.
3. The simulation records which tiles changed.
4. Presentation reads those changes and updates only the matching `TileMapLayer` cells.

Presentation reads simulation state and never owns it.

## Tile world

- A tile is one cubic meter, drawn at 32 pixels. A chunk is 32 by 32 tiles. Rows count downwards.
- `TileWorld` owns every tile. Each tile is a `TileContents` value: up to four materials and the mass of each. A chunk holds its tiles in one array.
- Only mass is stored, because that is what the simulation must conserve. Percentages come from mass and density. Gas has no share of its own and fills whatever solids and liquids leave open.
- `TilePressure` derives pressure for liquids and gases. It recalculates all liquid when asked after a change (about 7 ms for the 256 by 128 test map in a debug build), which suits a world at rest. The flow simulation should replace it. Until heat exists, gas has one temperature, set in `test_map.json`.
- Placing a block pushes out only the liquid and gas that no longer fit. `TryPlace` and `TryDig` return what left the tile. The game currently discards it, so mass is lost there until an inventory and flowing water exist.
- `BuildTool` limits editing to a fixed number of tiles around the character, whatever the zoom or window size.

## Data files

Materials, map settings and balancing values are JSON files embedded in the assembly that uses them, in its `Data/` folder. `DataFile` reads them and rejects unknown or missing fields. Tuning for a Godot node, such as the character's speed, is an exported property on that node.

## Displaying tiles

- `TileWorldView` has one layer each for gas, liquid and solid. `MaterialTileSet` generates stand-in graphics from each material's color, and will be replaced by drawn textures.

- Use several `TileMapLayer` nodes, one per visual purpose, such as background, walls and pipes.
- Godot already batches `TileMapLayer` updates at the end of each frame. Avoid calling `update_internals()`, which forces an immediate and expensive update.
- Update changed cells only, never the whole map.
- `TileMapLayer` saves cell coordinates as 16-bit integers (-32768 to 32767). World data, not the tile map, is the source for saved games.

## Not decided yet

- Simulation tick rate
- Save file format
- Target platforms. Godot 4 cannot export C# projects to the web, and its Android and iOS support for C# is experimental.
