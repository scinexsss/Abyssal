using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Abyssal.Simulation.Data;

namespace Abyssal.Gameplay.Base;

/// <summary>Where on the outside of the hull a decoration is held.</summary>
public enum DecorationMount
{
    Roof,
    LeftWall,
    RightWall,
    Underside,
}

/// <summary>A kind of equipment that only decorates the outside of a base. Its size is in tiles.</summary>
public sealed record DecorationDefinition
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required DecorationMount Mount { get; init; }
    public required string Description { get; init; }

    /// <summary>The tiles of structure that hold it when it fills an area.</summary>
    internal TileArea HeldBy(TileArea area) => Mount switch
    {
        DecorationMount.Roof => new(area.X, area.Bottom, area.Width, 1),
        DecorationMount.Underside => new(area.X, area.Y - 1, area.Width, 1),
        DecorationMount.LeftWall => new(area.Right, area.Y, 1, area.Height),
        DecorationMount.RightWall => new(area.X - 1, area.Y, 1, area.Height),
        _ => throw new InvalidOperationException($"There is no mount {Mount}."),
    };
}

/// <summary>Every kind of decoration. The shipped ones are in decorations.json.</summary>
public sealed class DecorationCatalog
{
    private readonly Dictionary<string, DecorationDefinition> _byId;

    private DecorationCatalog(DecorationDefinition[] definitions)
    {
        if (definitions.FirstOrDefault(kind => kind.Width < 1 || kind.Height < 1) is { } empty)
        {
            throw new InvalidDataException($"Decoration '{empty.Id}' must be at least one tile in size.");
        }

        _byId = definitions.ToDictionary(kind => kind.Id);
    }

    public DecorationDefinition this[string id] =>
        _byId.TryGetValue(id, out var definition)
            ? definition
            : throw new KeyNotFoundException($"There is no decoration with the id '{id}'.");

    public static DecorationCatalog Load() =>
        new(DataFile.Parse<CatalogFile>(DataFile.ReadEmbedded(typeof(DecorationCatalog).Assembly, "decorations.json")).Decorations);

    private sealed record CatalogFile
    {
        public required DecorationDefinition[] Decorations { get; init; }
    }
}
