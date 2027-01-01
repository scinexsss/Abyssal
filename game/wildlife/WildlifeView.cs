using System;
using System.Collections.Generic;
using Abyssal.Gameplay.Wildlife;
using Abyssal.World;
using Godot;

namespace Abyssal.Wildlife;

/// <summary>Draws all fish and wild plants. Each species has a scene, <c>wildlife/species/&lt;id&gt;.tscn</c>.</summary>
public partial class WildlifeView : Node2D
{
    private readonly Dictionary<object, Node2D> _views = [];

    public void Show(OceanLife oceanLife)
    {
        foreach (var plant in oceanLife.Plants)
        {
            AddPlant(plant);
        }

        foreach (var fish in oceanLife.Fish)
        {
            AddFish(fish);
        }

        oceanLife.FishAdded += AddFish;
        oceanLife.FishRemoved += Remove;
        oceanLife.PlantRemoved += Remove;
    }

    private void AddFish(Fish fish)
    {
        var view = Add<FishView>(fish, fish.Species.Id);
        view.Show(fish);
    }

    private void AddPlant(WildPlant plant)
    {
        var view = Add<WildPlantView>(plant, plant.Species.Id);

        // Sunk a little, because the ground's outline is uneven.
        view.Position = new Vector2(plant.Tile.X + 0.5f, plant.Tile.Y + 1.08f) * WorldScale.PixelsPerTile;

        // The same plant looks the same in every run.
        var random = new Random(plant.Tile.X);
        var size = random.NextSingle() * 0.3f + 0.8f;
        view.Show(plant, new Vector2(random.Next(2) == 0 ? -size : size, size));
    }

    private T Add<T>(object shown, string id) where T : Node2D
    {
        var view = GD.Load<PackedScene>($"res://wildlife/species/{id}.tscn").Instantiate<T>();
        AddChild(view);
        _views.Add(shown, view);
        return view;
    }

    private void Remove(object shown)
    {
        if (_views.Remove(shown, out var view))
        {
            view.QueueFree();
        }
    }
}
