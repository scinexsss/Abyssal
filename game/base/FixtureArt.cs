using Abyssal.Gameplay.Base;
using Godot;

namespace Abyssal.Base;

/// <summary>
/// The root of a fixture's scene when its picture changes with what the fixture does. Scenes of plain
/// furniture do not need it.
/// </summary>
public abstract partial class FixtureArt : Node2D
{
    /// <summary>Shows the fixture as it is now, and moves parts by the time that has passed.</summary>
    public abstract void Show(Fixture fixture, double delta);
}
