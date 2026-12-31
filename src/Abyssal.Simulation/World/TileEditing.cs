using System;

namespace Abyssal.Simulation.World;

/// <summary>
/// The rules for placing and digging blocks. Both report what left the tile, so that no mass
/// disappears without the caller knowing.
/// </summary>
public static class TileEditing
{
    // Rounding can leave a sliver of space beside a full block. Less than this counts as none.
    private const float NegligibleFraction = 1e-5f;

    /// <summary>
    /// Places one block of a solid in a tile that has no solid yet. The block pushes out only the
    /// liquid and gas it has no room for, and the gas that stays keeps its pressure.
    /// </summary>
    public static bool TryPlace(this TileWorld world, TilePosition position, TileMaterial solid, out TileContents displaced)
    {
        if (solid.Phase != MaterialPhase.Solid)
        {
            throw new ArgumentException($"{solid.Name} is not a solid.", nameof(solid));
        }

        displaced = default;
        if (!world.Contains(position))
        {
            return false;
        }

        var materials = world.Materials;
        var before = world[position];
        if (before.Main(MaterialPhase.Solid, materials) is not null)
        {
            return false;
        }

        var liquidBefore = before.FractionOf(MaterialPhase.Liquid, materials);
        var room = 1 - solid.PlacedFraction;
        var liquidKept = KeptShare(liquidBefore, MathF.Min(liquidBefore, room));
        var gasKept = KeptShare(1 - liquidBefore, room - liquidBefore * liquidKept);

        var after = default(TileContents);
        after.TryAdd(solid, solid.PlacedFraction * solid.Density);
        var pushedOut = default(TileContents);
        for (var i = 0; i < before.Count; i++)
        {
            var part = before[i];
            var material = materials[part.MaterialIndex];
            var kept = part.Mass * (material.Phase == MaterialPhase.Liquid ? liquidKept : gasKept);
            if (kept > 0 && !after.TryAdd(material, kept))
            {
                return false;
            }

            if (part.Mass > kept)
            {
                pushedOut.TryAdd(material, part.Mass - kept);
            }
        }

        world[position] = after;
        displaced = pushedOut;
        return true;
    }

    /// <summary>Removes every solid from a tile and leaves its liquid and gas in place.</summary>
    public static bool TryDig(this TileWorld world, TilePosition position, out TileContents removed)
    {
        removed = default;
        if (!world.Contains(position))
        {
            return false;
        }

        var before = world[position];
        var after = default(TileContents);
        for (var i = 0; i < before.Count; i++)
        {
            var part = before[i];
            var material = world.Materials[part.MaterialIndex];
            if (material.Phase == MaterialPhase.Solid)
            {
                removed.TryAdd(material, part.Mass);
            }
            else
            {
                after.TryAdd(material, part.Mass);
            }
        }

        if (removed.Count == 0)
        {
            return false;
        }

        world[position] = after;
        return true;
    }

    private static float KeptShare(float before, float after) =>
        before <= NegligibleFraction || after <= NegligibleFraction ? 0 : MathF.Min(1, after / before);
}
