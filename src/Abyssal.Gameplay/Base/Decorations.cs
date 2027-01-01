using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Simulation.World;

namespace Abyssal.Gameplay.Base;

/// <summary>A piece of decoration on the outside of a base.</summary>
public sealed record Decoration(DecorationDefinition Definition, TileArea Area);

/// <summary>
/// The decorations of a base. They do nothing and block nobody, but the player can destroy them. One is
/// also destroyed when something is built where it is, or when structure that holds it is gone.
/// </summary>
public sealed class Decorations
{
    private readonly TileWorld _world;
    private readonly List<Decoration> _all;

    internal Decorations(TileWorld world, IEnumerable<Decoration> decorations)
    {
        _world = world;
        _all = [.. decorations];
    }

    /// <summary>Raised after a decoration was destroyed and is no longer listed.</summary>
    public event Action<Decoration>? Destroyed;

    public IReadOnlyList<Decoration> All => _all;

    public Decoration? At(TilePosition tile) => _all.Find(decoration => decoration.Area.Contains(tile));

    /// <summary>Destroys the decoration over a tile. Returns false when there is none.</summary>
    public bool TryDestroy(TilePosition tile)
    {
        if (At(tile) is not { } decoration)
        {
            return false;
        }

        Destroy(decoration);
        return true;
    }

    /// <summary>Destroys what changed tiles leave no room or no hold for.</summary>
    public void Update(IReadOnlyList<TilePosition> changes)
    {
        for (var i = _all.Count - 1; i >= 0; i--)
        {
            var decoration = _all[i];
            var heldBy = decoration.Definition.HeldBy(decoration.Area);
            if (changes.Any(tile =>
                (decoration.Area.Contains(tile) && _world.SolidAt(tile) is not null)
                || (heldBy.Contains(tile) && _world.SolidAt(tile) is not { IsStructural: true })))
            {
                Destroy(decoration);
            }
        }
    }

    private void Destroy(Decoration decoration)
    {
        _all.Remove(decoration);
        Destroyed?.Invoke(decoration);
    }
}
