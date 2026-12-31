# Architecture

These are the design decisions for Abyssal. The project structure exists; the systems listed below are planned and not yet built.

## The most important rule

**Never make a simulated tile its own Godot node.** Tile information lives in arrays, grouped into chunks. The simulation runs on those arrays independently of Godot, and `TileMapLayer` nodes display the results. This lets the colony grow without per-tile node overhead.

## Layers

| Layer | Technology | Location | Planned responsibilities |
| --- | --- | --- | --- |
| Presentation | Godot | `game/` | 2D sprites, animations, lighting, shaders, ocean backgrounds, UI, player input |
| Gameplay | Pure C# | `src/Abyssal.Gameplay/` | Crew AI, construction, inventory, automation, research, player control |
| Simulation | Pure C# | `src/Abyssal.Simulation/` | Gas and oxygen, water and pressure, heat transfer, electrical networks, pipes and ventilation, ocean currents |
| World data | Pure C# | `src/Abyssal.Simulation/` | Chunk-based tile storage, material properties, environmental state, save data |

Dependencies point one way: presentation uses gameplay, gameplay uses the simulation, and the simulation uses world data. The simulation and gameplay never reference Godot. `ArchitectureTests` fails if the simulation does.

World data shares a project with the simulation because every simulation system reads and writes it. Gameplay has its own project so that its rules can be tested without Godot. Scripts that extend Godot classes stay in `game/`.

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

## Crew

`CrewSystem` owns every crew member and task. The crew is not connected to the game yet: that needs an `ICrewWorld` for the real map, and a caller that runs `Advance` from the shared fixed timestep.

- **World access.** The crew reach the world only through `ICrewWorld`, which finds paths and sources, and removes what is consumed. A need rises by exactly what was removed, so resources are conserved.
- **Decisions.** Condition, movement and work advance every step. Choices are made at a slower interval set in the data, because they compare every free member with every open task. If path finding makes this expensive, the place to improve is `ICrewWorld.PathLength`, for example with a distance map per member.
- **Choosing a task.** Low needs come first, then an order from the player, then the member's priorities. Within a priority, the best score wins: skill speed minus a small penalty for distance. All pairs are compared before any are assigned, so a task goes to the member it suits best. A member finishes a task before looking for another.
- **Interruptions.** Low oxygen interrupts anything. Other needs do not interrupt each other, so that two low needs cannot send someone back and forth.
- **Results.** The crew only do the work. `TaskCompleted` tells the system that created the task to apply its result.
- **Randomness.** There is none. Ties are settled by id, so the same colony always makes the same choices.

These rules fill gaps in the design and are easy to change: unmet needs drain health until the member dies, skill points come from time spent working, full stress stops work until it falls, and each member is given one of several skill trees.

## Not decided yet

- Chunk size, tile size and simulation tick rate
- Save file format
- Data format for machines, recipes and materials
- Target platforms. Godot 4 cannot export C# projects to the web, and its Android and iOS support for C# is experimental.
