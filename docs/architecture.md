# Architecture

These are the design decisions for Abyssal. The project structure exists; the tile world and the starting base are built, and the other systems listed below are planned.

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

## Tile world

- A tile is one cubic meter, drawn at 32 pixels. A chunk is 32 by 32 tiles. Rows count downwards.
- `TileWorld` owns every tile. Each tile is a `TileContents` value: up to four materials and the mass of each. A chunk holds its tiles in one array.
- Only mass is stored, because that is what the simulation must conserve. Percentages come from mass and density. Gas has no share of its own and fills whatever solids and liquids leave open.
- `TilePressure` derives pressure for liquids and gases. It recalculates all liquid when asked after a change (about 7 ms for the 256 by 128 test map in a debug build), which suits a world at rest. The flow simulation should replace it. Until heat exists, gas has one temperature, set in `test_map.json`.
- Placing a block pushes out only the liquid and gas that no longer fit. `TryPlace` and `TryDig` return what left the tile. The game currently discards it, so mass is lost there until an inventory and flowing water exist.
- `BuildTool` limits editing to a fixed number of tiles around the character, whatever the zoom or window size.

## Starting base

- `BaseLayout` reads the plan in `starting_base.json` and builds it over the flattest stretch of seabed, without touching the ground. It checks the plan first, for example that every fixture has a floor.
- Hull and air are ordinary tiles. Machines and furniture are fixtures: `ResearchBase` holds them, and they are not tiles. There are few of them, so each one is a sprite node.
- `ResearchBase.IsReserved` protects tiles that must not be dug or filled, because a fixture needs them or they belong to the water lock.
- `WaterLock` never has both hatches open. It moves its air into a tank while it floods, so no air is lost. Its water comes from the open sea, which counts as endless. A closed hatch is not a solid tile, so a future flow simulation must ask the lock whether a hatch is open.
- A `Fixture` is made of parts, such as `Upkeep`, `Reactor`, `Battery`, `OxygenSynthesizer` and `PlantPot`. It gets the parts that its entry in `fixtures.json` lists, so a larger battery or another reactor is only a new entry.
- `Fixture.State` says whether a machine is off, idle, operating or broken. It is worked out in the simulation, and views only read it.
- `PowerGrid` is the batteries together: reactors store energy in it and machines draw from it. There are no wires yet.
- `BaseAir` counts the oxygen of all rooms as one supply, because gas does not flow yet. The tiles hold it, and are updated only after a change of 1%, since every changed tile is drawn and lit again. The gas simulation should replace this class.
- `PlayerState` holds the character's health, breath, suit tank and organic material. The Godot character only shows it.
- `Main` advances the base and the wildlife from Godot's fixed physics step, 60 times a second.
- The character walks everywhere. Where `TileContents.IsDry` is false it is in water, where it is slower and sinks and jumps more gently. An empty tile counts as wet, because water would rush in once it flows.

## Wildlife

- `OceanLife` holds the fish and wild plants of the world. `wildlife.json` lists the species, and its seed makes every run place and move them the same way.
- Fish are points that steer toward a goal, not physics bodies, and check the tile in front of them before they move. Open water for them is any wet tile outside the base.
- Wild and potted plants share the class `Plant`, which only knows how to grow and be cut.
- Plants and fish look for lost ground or water only when `TileWorld.Revision` has changed.
- `WildlifeView` shows `wildlife/species/<id>.tscn` for each species. `WildlifeControls` offers what is in reach when `FixtureControls` has nothing to offer.

## Data files

Materials, map settings and balancing values are JSON files embedded in the assembly that uses them, in its `Data/` folder or beside the feature it belongs to. `DataFile` reads them and rejects unknown or missing fields. Tuning for a Godot node, such as the character's speed, is an exported property on that node.

## Displaying tiles

- `TileWorldView` has one layer each for gas, liquid and solid, in front of a layer for the back wall. `BackWall` is the rock seen inside caves. It is scenery worked out from the world's starting state, so digging reveals it and never changes it. Tiles without a back wall show the open ocean.
- Solids are painted by `solid.gdshader`. The surface texture runs on across tiles, and the outline and rounded corners come from a shared atlas that holds one tile for each combination of eight neighbors. Between two solids, the one listed later in `materials.json` draws the line. Each surface has a relief texture that shapes the light on it.
- Materials marked `structural` are drawn by `HullView` instead, a quarter of a tile at a time. Each quarter picks its piece by what is beside it, above or below it and past its corner: more structure, a room or the sea. Quarters need 11 shapes, where whole tiles would need one for each combination of eight neighbors. An open tile with a structural back wall is a room, and everything else that is not structure is the sea.
- `HullView` also draws the panels behind rooms, the shadows of solids on them, and trim such as the cut corners of rooms, lamps and hull clamps, which is in front of characters. Two outer faces that meet become one large curve. `HullTileSet` describes the sheets and must match the scripts in `art/drawing` that draw them.
- `Foundations` works out where structure needs supports and what ground is under each. It keeps a set of undersides and updates it from the changed tiles, so an edit costs 0.2 ms in a debug build, whatever the size of the world. Supports stand in fixed columns, so building on does not move them. They are not tiles: they block nobody and carry no load. A support without firm ground in reach has no `GroundRow`; `FoundationView.MarkUngrounded` shows those in red. Distances are in `foundations.json`.
- `FoundationView` draws the supports behind the solids, which hide the buried part until someone digs there.
- `SedimentView` lays sediment over the steps of the seabed, as it was when the world began. The ground stays made of tiles. Where someone digs or builds, the sediment is gone for good, so worked ground keeps its square edges.
- Collision stays square and with the solid layer. Only the drawing is shaped.
- A changed tile redraws itself and its eight neighbors. On a cloud machine, a debug build took 0.1 ms for an edit and 100 ms for the whole map at the start.
- `SeabedScenery` stands on that sediment and scatters coral and rocks that are pictures only, between the wild plants. It listens to `TileWorldView.TilesChanged` to remove what loses its ground.
- Use several `TileMapLayer` nodes, one per visual purpose, such as background, walls and pipes.
- Godot already batches `TileMapLayer` updates at the end of each frame. Avoid calling `update_internals()`, which forces an immediate and expensive update.
- Update changed cells only, never the whole map.
- `TileMapLayer` saves cell coordinates as 16-bit integers (-32768 to 32767). World data, not the tile map, is the source for saved games.

## Light and ocean

- `WorldLighting` lights the tiles in view and a margin around them, and hands the result to all shaders as a small texture. Every shader that draws something in the world includes `light.gdshaderinc` and applies the light itself, so artwork is painted as if fully lit. Anything drawn without such a shader, such as a screen, glows.
- Surfaces with a relief texture catch light from the direction in which it gets brighter. Use `lit.tres` for ordinary sprites and `swaying.tres` for plants.
- `TileLight` spreads the light tile by tile, so lamps need no light nodes and there is no limit on their number. It runs only when a tile, the character or the view changes, and took 2 to 4 ms in a debug build on a cloud machine at normal and lowest zoom. If larger views make that too slow, relight only the changed part.
- Any material with a `light` color in `materials.json` is a lamp. A `LightPoint` node is a light that can move or switch off, such as a helmet lamp or a machine's screen, and with a `BeamLength` it is a beam, such as a floodlight. The ocean lights every tile that has no back wall and no solid, and comes in through windows.
- `PowerLights` turns the lamps to dim red while the base has no power, and hides every node in the group `needs_power`. It only changes what is seen: lamps use no power.
- `ocean.gdshader` draws the whole ocean background from the camera position. It is scenery, and its vents have no effect on the simulation.
- `SeaLife` draws the distant fish and jellyfish, each kind in one batch. They are scenery too, far behind the world. Animals that the player can reach belong to the gameplay layer.

## What the player can see

- `PlayerSight` covers everything that the player cannot see in black. It is drawn in front of the whole world, so a new view needs nothing for this. Light does not matter: an unlit place in sight is only dim.
- Visible is everything on the camera with a clear line to the character's eyes. Solid tiles and closed hatches block the line.
- `SightField` in the gameplay layer works that out in one pass over the tiles in view, and only when the character, the view, a tile or a hatch changes.
- `ExploredMap` remembers the open sea that the player has seen, which stays visible. Caves and rooms have a back wall and are not remembered. It belongs in saved games once they exist.
- Anything drawn in front of the darkness must hide itself: overlays use `visibility_at`, and the tile inspector asks `PlayerSight.CanSee`. Digging and building work in the dark.

## Overlays

- `OverlayView` colors the tiles in view by one value, such as pressure. It passes the values to `overlay.gdshader` as a small texture, and fills that again only when the view or the world changes.
- Each overlay has its own pattern as well as its own colors, so they can be told apart without color: pressure has contour lines and oxygen has dots that grow. `scale.gdshaderinc` holds the color scales, which the legend shares.
- An overlay shows simulated values only. Wires, pipes, heat and vents get theirs when those simulations exist.
- To add one, extend the `Overlay` enum, give it a value and scale in `OverlayView`, a look in the shaders, an input action and a button in `OverlayBar`.

## Characters and machines

- `CharacterRig` is one person, for the player and the crew alike. It only shows what it is told, and passes that on to the `CharacterFigure` in use: one in uniform and one in the diving suit. They are separate scenes because the suit is much bulkier, so its joints are elsewhere and every pose moves more heavily. Both have the same animations, so callers never need to know which one is shown.
- `CharacterRig.Walk` takes the speed along the ground and chooses the step that fits it, so that feet do not slide. Each figure knows the speeds at which its walk and run were animated.
- `CharacterFigure` stacks the layers of a `CharacterLook`: lower arms, uniform, head, face and hair. Everyone shares the same joints, so each layer can come from someone else. In the suit, the person's own head shows inside the helmet.
- `BentSprite` bends a whole limb or torso, drawn in one piece, around its joints. Jointed sprites would show a seam at every elbow and knee. It does this itself because `Skeleton2D` blends bone positions, which pinches a limb that bends this far. `lit_bent.gdshader` lights the result.
- `CharacterFace` shows one picture for each expression, and blinks by itself. The player's and crew's views choose the expression from real state, such as breath, rest and stress.
- `BaseView` shows `base/fixtures/<id>.tscn` for each fixture. A scene whose root is a `FixtureArt` is told what the fixture does: `MachineArt` turns a machine's state into moving parts, flames, screens and an indicator lamp, and `PlantPotArt` grows the plants.

## Crew

`CrewSystem` owns every crew member and task. `BaseCrew` puts two of them in the research base and advances everything they need from the shared fixed timestep. Who they are, and when they look after the base, is in `base_crew.json`.

- **World access.** The crew reach the world only through `ICrewWorld`, which finds paths and sources, and removes what is consumed. A need rises by exactly what was removed, so resources are conserved.
- **The real map.** `BaseCrewWorld` is the `ICrewWorld` of the game. `PathFinder` walks and climbs from a member outward and stops as soon as it finds the place asked for, because most places are near and the sea is large. Routes are kept for a second, and every step checks that its tile is still free. Places outside are reached by way of the suit locker, where the member changes.
- **On foot outside.** Nobody swims. In water a member can climb a ledge of two tiles, by way of the tile above them, and in air a ledge of one. They never go down further than they can climb, so they always have a way back. `BaseLayout` makes the ladder from the deck to the ground as long as the site needs.
- **Movement.** A member moves from tile to tile. A step that has started always finishes, so nobody stops between two tiles, and `CrewMemberView` shows them in between. They do not collide with the player.
- **Sharing with the player.** `Breathing` and `DivingSuit` are the same for both. `LockOperator` decides when the water lock is safe to change for everyone in it, and lets one crew member at a time have it. Everyone who can be in the lock must be given to `LockOperator.Watch`.
- **Chores.** `CrewChores` turns worn machines, grown plants and a low reactor into tasks, and applies their results. It cancels what is no longer needed, for example because the player did it. New upkeep work belongs there.
- **Supplies.** A fixture with a `crewSupply` in `fixtures.json` refills needs, such as a bed or a couch. One person fits in each of its places. Members without anything to do go where the `leisureNeed` of `crew.json` is refilled.
- **Decisions.** Condition, movement and work advance every step. Choices are made at a slower interval set in the data, because they compare every free member with every open task.
- **Choosing a task.** Low needs come first, then an order from the player, then the member's priorities. Within a priority, the best score wins: skill speed minus a small penalty for distance. All pairs are compared before any are assigned, so a task goes to the member it suits best. A member finishes a task before looking for another.
- **Skills.** All trees are open to every member, and a skill that requires nothing is a starting point. A skill can raise a statistic or give an ability, which is a tool, suit or station they may use. A hybrid skill belongs to several trees and requires a skill from each. A limit on points per member keeps builds distinct.
- **Abilities.** A task type can need an ability, and a single task can need another, such as hard rock that needs a pickaxe. Only qualified members take such a task or can be ordered to. Other systems, such as stations, should check `CrewMember.Abilities`.
- **Interruptions.** Low oxygen interrupts anything. Other needs do not interrupt each other, so that two low needs cannot send someone back and forth.
- **Results.** The crew only do the work. `TaskCompleted` tells the system that created the task to apply its result.
- **Randomness.** There is none. Ties are settled by id, so the same colony always makes the same choices.

These rules fill gaps in the design and are easy to change: unmet needs drain health until the member dies, skill points come from time spent working, up to a limit per member, and full stress stops work until it falls.

## Not decided yet

- Simulation tick rate
- Save file format
- Target platforms. Godot 4 cannot export C# projects to the web, and its Android and iOS support for C# is experimental.
