# Abyssal

A 2D underwater colony simulation, built with Godot 4 and C#.

You start inside a small research base on the seabed. You can walk around it, put on a diving suit, leave through the water lock, inspect what each tile contains, see pressure and oxygen across the map, and dig and place tiles. Keep the base alive by harvesting sea grass, gathering kelp and catching fish for the reactor, and maintaining the machines.

## Pinned versions

| Tool | Version | Pinned in |
| --- | --- | --- |
| Godot, .NET edition | 4.8 | `game/Abyssal.csproj`, `game/project.godot` |
| .NET SDK | 10.0 | `global.json` |

The standard edition of Godot cannot run C#, so use the download labelled .NET.

## Layout

| Path | Contents |
| --- | --- |
| `game/` | Godot project: presentation and player input |
| `src/Abyssal.Gameplay/` | Gameplay rules such as crew behavior, in pure C# with no Godot reference |
| `src/Abyssal.Simulation/` | Simulation and world data, in pure C# with no Godot reference |
| `tests/Abyssal.Simulation.Tests/` | xUnit tests for the simulation |
| `tests/Abyssal.Gameplay.Tests/` | xUnit tests for gameplay |
| `docs/` | Notes for future work |

## Build, test and run

From the repository root:

```sh
dotnet build
dotnet test
```

To run the game, import `game/project.godot` in Godot and press F5. The controls are listed on screen.

## Notes

- [Game design](docs/design.md): the vision for the game
- [Architecture](docs/architecture.md): the layers and the rules between them
- [How to](docs/how-to.md): set up a computer and add things to the project
