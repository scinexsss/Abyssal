using System;
using System.Collections.Generic;
using Abyssal.Base;
using Abyssal.Gameplay.Wildlife;
using Abyssal.Player;
using Abyssal.World;
using Godot;

namespace Abyssal.Wildlife;

/// <summary>
/// Lets a diver catch the nearest fish or cut the nearest wild plant, and says what they can do.
/// A fixture in reach comes first, so this must come after <see cref="FixtureControls"/> in the scene.
/// </summary>
public partial class WildlifeControls : Node
{
    private OceanLife _oceanLife = null!;
    private PlayerCharacter _player = null!;
    private FixtureControls _fixtures = null!;

    /// <summary>How close the character's center must be to the middle of a fish or the foot of a plant, in meters.</summary>
    [Export] public float Reach { get; set; } = 1.6f;

    /// <summary>What is in reach and what can be done with it, or null when there is nothing.</summary>
    public string? Prompt { get; private set; }

    public void Setup(OceanLife oceanLife, PlayerCharacter player, FixtureControls fixtures)
    {
        _oceanLife = oceanLife;
        _player = player;
        _fixtures = fixtures;
    }

    public override void _PhysicsProcess(double delta)
    {
        Prompt = null;
        if (_fixtures.Prompt is not null || !_player.IsInOpenWater)
        {
            return;
        }

        if (FindNearest(_oceanLife.Fish, PlaceOf) is { } fish)
        {
            Offer(fish.Species.Name, "Catch it", fish.Species.Kilograms, () => _player.State.Catch(fish, _oceanLife));
        }
        else if (FindNearest(_oceanLife.Plants, PlaceOf, plant => plant.Plant.IsGrown) is { } grown)
        {
            Offer(grown.Species.Name, "Gather", grown.Plant.HarvestKilograms, () => _player.State.Harvest(grown.Plant));
        }
        else if (FindNearest(_oceanLife.Plants, PlaceOf) is { } growing)
        {
            Prompt = $"{growing.Species.Name}   {growing.Plant.Growth:0%} grown";
        }
    }

    private static Vector2 PlaceOf(Fish fish) =>
        new Vector2(fish.Position.X, fish.Position.Y) * WorldScale.PixelsPerTile;

    private static Vector2 PlaceOf(WildPlant plant) => WorldScale.CenterOf(plant.Tile);

    private void Offer(string name, string action, double kilograms, Action perform)
    {
        if (!_player.State.HasRoomFor(kilograms))
        {
            Prompt = $"{name}\nYou cannot carry any more";
            return;
        }

        Prompt = $"{name}\nE   {action} ({kilograms:0.#} kg)";
        if (Input.IsActionJustPressed("interact"))
        {
            perform();
        }
    }

    private T? FindNearest<T>(IReadOnlyList<T> all, Func<T, Vector2> placeOf, Predicate<T>? isWanted = null)
        where T : class
    {
        T? nearest = null;
        var nearestDistance = Reach * WorldScale.PixelsPerTile;
        foreach (var one in all)
        {
            var distance = _player.GlobalPosition.DistanceTo(placeOf(one));
            if (distance < nearestDistance && (isWanted is null || isWanted(one)))
            {
                nearest = one;
                nearestDistance = distance;
            }
        }

        return nearest;
    }
}
