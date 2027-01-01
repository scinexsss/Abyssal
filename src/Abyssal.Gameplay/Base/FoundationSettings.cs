using Abyssal.Simulation.Data;

namespace Abyssal.Gameplay.Base;

/// <summary>How the supports under structure are laid out. All lengths are in tiles.</summary>
/// <param name="Spacing">Columns between supports under a long stretch.</param>
/// <param name="FootingWidth">Columns that a footing takes up. No other support stands that close.</param>
/// <param name="EndInset">Columns between the end of a stretch and its outermost support.</param>
/// <param name="Reach">The longest way down to the ground that a support can bridge.</param>
/// <param name="Embedment">How deep a pile goes into firm ground. Thinner ground does not carry it.</param>
/// <param name="FootingDepth">How far a footing reaches down a slope before only its pile goes on.</param>
/// <param name="BraceSpan">Open rows that two neighbors both need before they are braced together.</param>
public sealed record FoundationSettings(
    int Spacing, int FootingWidth, int EndInset, int Reach, int Embedment, int FootingDepth, int BraceSpan)
{
    public static FoundationSettings Load() =>
        DataFile.Parse<FoundationSettings>(DataFile.ReadEmbedded(typeof(FoundationSettings).Assembly, "foundations.json"));
}
