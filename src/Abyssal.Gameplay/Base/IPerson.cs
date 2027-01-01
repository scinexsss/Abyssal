namespace Abyssal.Gameplay.Base;

/// <summary>Someone who can be in the way of a hatch or be drowned by a water lock.</summary>
public interface IPerson
{
    bool WearsSuit { get; }

    /// <summary>Whether any part of them is in the area.</summary>
    bool Overlaps(TileArea area);
}
