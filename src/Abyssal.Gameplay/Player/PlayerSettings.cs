using System.IO;
using Abyssal.Simulation.Data;

namespace Abyssal.Gameplay.Player;

/// <summary>Balancing values for the player's character. The shipped ones are in player.json.</summary>
public sealed record PlayerSettings
{
    /// <summary>Oxygen used by breathing.</summary>
    public required double BreathKilogramsPerSecond { get; init; }

    /// <summary>With less oxygen than this in a tile, the air is too thin to breathe.</summary>
    public required double LeastBreathableKilogramsPerTile { get; init; }

    /// <summary>What a diving suit's tank holds.</summary>
    public required double SuitOxygenKilograms { get; init; }

    /// <summary>The most organic material the character can carry.</summary>
    public required double OrganicMaterialKilograms { get; init; }

    public static PlayerSettings Load()
    {
        var settings = DataFile.Parse<PlayerSettings>(
            DataFile.ReadEmbedded(typeof(PlayerSettings).Assembly, "player.json"));
        if (settings is not
            {
                BreathKilogramsPerSecond: > 0,
                LeastBreathableKilogramsPerTile: > 0,
                SuitOxygenKilograms: > 0,
                OrganicMaterialKilograms: > 0,
            })
        {
            throw new InvalidDataException("Every value in player.json must be above 0.");
        }

        return settings;
    }
}
