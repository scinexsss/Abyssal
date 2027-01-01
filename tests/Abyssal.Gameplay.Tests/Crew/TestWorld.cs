using System;
using System.Collections.Generic;
using Abyssal.Gameplay.Crew;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Tests.Crew;

/// <summary>A single corridor, so that distances and walls are easy to reason about.</summary>
internal sealed class TestWorld : ICrewWorld
{
    /// <summary>What is left to take, by need and column. A need that is not listed never runs out.</summary>
    public Dictionary<string, Dictionary<int, double>> Limited { get; } = [];

    public HashSet<int> Walls { get; } = [];

    /// <summary>Columns from this one onwards are in water.</summary>
    public int WaterStartsAt { get; set; } = int.MaxValue;

    public double TotalTaken { get; private set; }

    public static TilePosition At(int column) => new(column, 0);

    public int? PathLength(CrewMember member, TilePosition to)
    {
        var from = member.Position;
        for (var x = from.X; x != to.X; x += Math.Sign(to.X - from.X))
        {
            if (Walls.Contains(x))
            {
                return null;
            }
        }

        return Walls.Contains(to.X) ? null : Math.Abs(to.X - from.X);
    }

    public StepResult TryStep(CrewMember member, TilePosition to, out TilePosition next)
    {
        next = At(member.Position.X + Math.Sign(to.X - member.Position.X));
        return PathLength(member, to) is null ? StepResult.Blocked : StepResult.Go;
    }

    public bool IsUnderwater(TilePosition position) => position.X >= WaterStartsAt;

    public TilePosition? FindSource(string needId, CrewMember member, IReadOnlySet<TilePosition> taken)
    {
        if (!Limited.TryGetValue(needId, out var stock))
        {
            return member.Position;
        }

        TilePosition? best = null;
        foreach (var (column, amount) in stock)
        {
            if (amount > 0 && !taken.Contains(At(column)) && PathLength(member, At(column)) is { } distance
                && (best is null || distance < PathLength(member, best.Value)))
            {
                best = At(column);
            }
        }

        return best;
    }

    public double Take(string needId, CrewMember member, double amount)
    {
        var position = member.Position;
        if (!Limited.TryGetValue(needId, out var stock))
        {
            return amount;
        }

        var taken = Math.Min(amount, stock.GetValueOrDefault(position.X));
        stock[position.X] = stock.GetValueOrDefault(position.X) - taken;
        TotalTaken += taken;
        return taken;
    }
}
