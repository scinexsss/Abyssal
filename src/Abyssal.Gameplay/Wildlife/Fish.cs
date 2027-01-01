using System;
using System.Numerics;

namespace Abyssal.Gameplay.Wildlife;

/// <summary>One fish. It wanders between places near it, and swims away from a swimmer who comes close.</summary>
public sealed class Fish
{
    private const float NearEnough = 0.5f;

    private Vector2 _goal;
    private double _secondsUntilNewGoal;

    internal Fish(FishSpecies species, Vector2 position)
    {
        Species = species;
        Position = position;
        _goal = position;
    }

    public FishSpecies Species { get; }

    /// <summary>Its middle, in tiles from the top left of the world.</summary>
    public Vector2 Position { get; private set; }

    /// <summary>Tiles per second.</summary>
    public Vector2 Velocity { get; private set; }

    internal void Advance(OceanLife ocean, Vector2? swimmer, float seconds)
    {
        var wanted = ChooseVelocity(ocean, swimmer, seconds);
        var change = wanted - Velocity;
        var most = Species.Acceleration * seconds;
        Velocity = change.Length() <= most ? wanted : Velocity + Vector2.Normalize(change) * most;

        // Each direction is tried by itself, so that a fish fleeing into a wall slides along it.
        var step = Velocity * seconds;
        var isBlocked = false;
        if (CanMove(ocean, new Vector2(step.X, 0)))
        {
            Position += new Vector2(step.X, 0);
        }
        else
        {
            Velocity = Velocity with { X = 0 };
            isBlocked = true;
        }

        if (CanMove(ocean, new Vector2(0, step.Y)))
        {
            Position += new Vector2(0, step.Y);
        }
        else
        {
            Velocity = Velocity with { Y = 0 };
            isBlocked = true;
        }

        if (isBlocked)
        {
            _secondsUntilNewGoal = 0;
        }
    }

    private Vector2 ChooseVelocity(OceanLife ocean, Vector2? swimmer, float seconds)
    {
        if (swimmer is { } danger && Vector2.Distance(danger, Position) is > 0 and var distance
            && distance < Species.FleeDistance)
        {
            _secondsUntilNewGoal = 0;
            return (Position - danger) / distance * Species.FleeSpeed;
        }

        _secondsUntilNewGoal -= seconds;
        if (_secondsUntilNewGoal <= 0 || Vector2.Distance(_goal, Position) < NearEnough)
        {
            (_goal, _secondsUntilNewGoal) = ocean.ChooseGoal(this);
        }

        var way = _goal - Position;
        return way == Vector2.Zero ? way : Vector2.Normalize(way) * Species.CruiseSpeed;
    }

    /// <summary>Whether there is open water where its leading edge would be.</summary>
    private bool CanMove(OceanLife ocean, Vector2 step)
    {
        var edge = new Vector2(
            MathF.CopySign(Species.Length / 2, step.X) * (step.X == 0 ? 0 : 1),
            MathF.CopySign(Species.Height / 2, step.Y) * (step.Y == 0 ? 0 : 1));
        return step == Vector2.Zero || ocean.IsOpenWater(Position + step + edge);
    }
}
