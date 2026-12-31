# Architecture

These are the design decisions for Abyssal. The project structure exists; the systems listed below are planned and not yet built.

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

## Displaying tiles

- Use several `TileMapLayer` nodes, one per visual purpose, such as background, walls and pipes.
- Godot already batches `TileMapLayer` updates at the end of each frame. Avoid calling `update_internals()`, which forces an immediate and expensive update.
- Update changed cells only, never the whole map.
- `TileMapLayer` saves cell coordinates as 16-bit integers (-32768 to 32767). World data, not the tile map, is the source for saved games.

## Not decided yet

- Chunk size, tile size and simulation tick rate
- Save file format
- Data format for machines, recipes and materials
- Target platforms. Godot 4 cannot export C# projects to the web, and its Android and iOS support for C# is experimental.
