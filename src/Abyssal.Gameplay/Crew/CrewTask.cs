using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Crew;

/// <summary>One job in the colony. Partly finished work is kept when a crew member leaves it.</summary>
public sealed class CrewTask
{
    internal CrewTask(int id, string typeId, TilePosition position, double workSeconds, string? requiredAbility)
    {
        Id = id;
        TypeId = typeId;
        Position = position;
        RemainingWorkSeconds = workSeconds;
        RequiredAbility = requiredAbility;
    }

    public int Id { get; }

    public string TypeId { get; }

    public TilePosition Position { get; }

    /// <summary>An ability needed for this task on top of what its type needs, such as a heavy drill.</summary>
    public string? RequiredAbility { get; }

    /// <summary>Time left for an unskilled, unstressed crew member.</summary>
    public double RemainingWorkSeconds { get; internal set; }

    public CrewMember? Worker { get; internal set; }

    /// <summary>The crew member the player ordered to do this. Nobody else may take it.</summary>
    public CrewMember? OrderedMember { get; internal set; }
}
