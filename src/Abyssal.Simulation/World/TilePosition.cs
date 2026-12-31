namespace Abyssal.Simulation.World;

/// <summary>A tile's column and row. Rows count downwards from the top of the world, as in Godot.</summary>
public readonly record struct TilePosition(int X, int Y);
