using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Crew;

/// <summary>Everything the crew needs to know about, or take from, the world around them.</summary>
public interface ICrewWorld
{
    /// <summary>Number of steps between two tiles, or null when there is no way through.</summary>
    int? PathLength(TilePosition from, TilePosition to);

    /// <summary>The next tile on the way, or null when there is no way through.</summary>
    TilePosition? NextStep(TilePosition from, TilePosition to);

    /// <summary>Whether a tile is filled with water, so that crew swim there and underwater skills count.</summary>
    bool IsUnderwater(TilePosition position);

    /// <summary>The best reachable tile where the need can be refilled, or null when there is none.</summary>
    TilePosition? FindSource(string needId, TilePosition from);

    /// <summary>
    /// Removes up to <paramref name="amount"/> from the world and returns how much was removed.
    /// Amounts are in need points, where 100 fills a crew member's need.
    /// </summary>
    double Take(string needId, TilePosition position, double amount);
}
