using Abyssal.Gameplay.Base;
using Abyssal.Lighting;
using Abyssal.World;
using Godot;

namespace Abyssal.Base;

/// <summary>
/// Turns the base's lights down to red emergency lighting while it has no power. Nodes in the group
/// <c>needs_power</c>, such as a bed's reading lamp, go dark.
/// </summary>
public partial class PowerLights : Node
{
    // Brightness of the lamps in the moments after the power fails, each shown for one flicker.
    private static readonly float[] Failing = [0.25f, 0.9f, 0.1f, 0.6f, 0.15f, 0.35f, 0];

    private static readonly StringName Group = "needs_power";

    private PowerGrid _power = null!;
    private WorldLighting _lighting = null!;
    private HullView _hull = null!;
    private bool _hasPower = true;
    private double _sinceFailure;

    /// <summary>Light of the lamps on emergency power, as a share of their normal light.</summary>
    [Export] public Color EmergencyLight { get; set; } = new(0.34f, 0.05f, 0.03f);

    /// <summary>Color of the lamps themselves on emergency power.</summary>
    [Export] public Color EmergencyGlow { get; set; } = new(0.95f, 0.22f, 0.14f);

    /// <summary>Seconds that each brightness lasts while the lights fail.</summary>
    [Export] public double Flicker { get; set; } = 0.07;

    /// <summary>
    /// Share of the batteries' capacity at which the lights return. Above 0, so that a base that uses
    /// power as fast as it makes it does not blink.
    /// </summary>
    [Export] public double ReturnCharge { get; set; } = 0.01;

    public void Setup(PowerGrid power, WorldLighting lighting, HullView hull)
    {
        _power = power;
        _lighting = lighting;
        _hull = hull;
    }

    public override void _Process(double delta)
    {
        var hasPower = _hasPower ? _power.Kilojoules > 0 : _power.Kilojoules >= ReturnCharge * _power.Capacity;
        if (hasPower != _hasPower)
        {
            _hasPower = hasPower;
            _sinceFailure = 0;
            GetTree().SetGroup(Group, CanvasItem.PropertyName.Visible, hasPower);
            if (hasPower)
            {
                Show(1);
            }
        }
        else if (!hasPower && _sinceFailure <= Failing.Length * Flicker)
        {
            Show(Failing[Mathf.Min((int)(_sinceFailure / Flicker), Failing.Length - 1)]);
            _sinceFailure += delta;
        }
    }

    /// <summary>Sets the lamps between emergency light, at 0, and normal light, at 1.</summary>
    private void Show(float normal)
    {
        _lighting.LampTint = EmergencyLight.Lerp(Colors.White, normal);
        _hull.TintLamps(EmergencyGlow.Lerp(Colors.White, normal));
    }
}
