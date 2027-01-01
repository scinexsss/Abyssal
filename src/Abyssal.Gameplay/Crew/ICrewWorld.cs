using System.Collections.Generic;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Crew;

public enum StepResult
{
    /// <summary>The next tile can be entered now.</summary>
    Go,

    /// <summary>The way will open, such as a hatch that is about to.</summary>
    Wait,

    /// <summary>There is no way there.</summary>
    Blocked,
}

/// <summary>Everything the crew needs to know about, or take from, the world around them.</summary>
public interface ICrewWorld
{
    /// <summary>Number of steps to a tile, or null when there is no way through.</summary>
    int? PathLength(CrewMember member, TilePosition to);

    /// <summary>
    /// Finds the next tile on the way, and does what entering it takes, such as putting on a suit or
    /// opening a hatch. Ask again while the answer is to wait.
    /// </summary>
    StepResult TryStep(CrewMember member, TilePosition to, out TilePosition next);

    /// <summary>Whether a tile is filled with water, so that crew are slower there and underwater skills count.</summary>
    bool IsUnderwater(TilePosition position);

    /// <summary>
    /// The best reachable tile where the need can be refilled, or null when there is none.
    /// </summary>
    /// <param name="needId">The need to refill.</param>
    /// <param name="member">Who needs it.</param>
    /// <param name="taken">Places at supplies that others are using or on their way to.</param>
    TilePosition? FindSource(string needId, CrewMember member, IReadOnlySet<TilePosition> taken);

    /// <summary>
    /// Removes up to <paramref name="amount"/> from the world where the member is, and returns how much was
    /// removed. Amounts are in need points, where 100 fills a crew member's need.
    /// </summary>
    double Take(string needId, CrewMember member, double amount);
}
