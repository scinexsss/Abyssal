using Abyssal.Gameplay.Base;
using Abyssal.Lighting;
using Godot;

namespace Abyssal.Base;

/// <summary>
/// The picture of a machine, with the parts that show what it is doing. Every part is optional.
/// </summary>
public partial class MachineArt : FixtureArt
{
    private const float IdleFlame = 0.4f;

    private float _speed;
    private double _time;

    /// <summary>Turns while the machine operates.</summary>
    [Export] public Node2D? Rotor { get; set; }

    /// <summary>Full speed of the rotor, in turns per second.</summary>
    [Export] public float RotorSpeed { get; set; } = 1.6f;

    /// <summary>Time that the rotor needs to reach full speed or stop, in seconds.</summary>
    [Export] public float RotorDelay { get; set; } = 1.2f;

    /// <summary>Screens and lights, which are dark without power.</summary>
    [Export] public CanvasItem? Glow { get; set; }

    /// <summary>A fire that flickers while the machine operates, and dies down while it waits.</summary>
    [Export] public CanvasItem? Flame { get; set; }

    /// <summary>A charge display, lit from its bottom up by how full the battery is.</summary>
    [Export] public Sprite2D? Charge { get; set; }

    /// <summary>Number of steps in the charge display.</summary>
    [Export] public int ChargeSteps { get; set; } = 4;

    /// <summary>The light that the screens throw on what is near.</summary>
    [Export] public LightPoint? Light { get; set; }

    /// <summary>A lamp whose color shows the machine's state.</summary>
    [Export] public CanvasItem? Indicator { get; set; }

    [Export] public Color OperatingColor { get; set; } = new(0.42f, 0.86f, 0.52f);
    [Export] public Color IdleColor { get; set; } = new(0.95f, 0.66f, 0.25f);
    [Export] public Color BrokenColor { get; set; } = new(0.92f, 0.26f, 0.2f);

    public override void Show(Fixture fixture, double delta)
    {
        if (fixture.State is { } state)
        {
            ShowState(state, (float)delta);
        }

        if (Charge is not null && fixture.Battery is { } battery)
        {
            // A broken battery keeps its charge, but the base cannot use it.
            Charge.Visible = fixture.State != MachineState.Broken;
            ShowCharge(Charge, battery.Kilojoules / battery.Capacity);
        }
    }

    private void ShowState(MachineState state, float delta)
    {
        var hasPower = state is MachineState.Idle or MachineState.Operating;
        if (Glow is not null)
        {
            Glow.Visible = hasPower;
        }

        if (Light is not null)
        {
            Light.Visible = hasPower;
        }

        if (Flame is not null)
        {
            _time += delta;
            Flame.Visible = hasPower;
            Flame.Modulate = Colors.White with { A = state == MachineState.Operating ? Flicker(_time) : IdleFlame };
        }

        if (Indicator is not null)
        {
            Indicator.Visible = state != MachineState.Off;
            Indicator.Modulate = state switch
            {
                MachineState.Operating => OperatingColor,
                MachineState.Idle => IdleColor,
                _ => BrokenColor,
            };
        }

        if (Rotor is not null)
        {
            var target = state == MachineState.Operating ? RotorSpeed : 0;
            _speed = Mathf.MoveToward(_speed, target, RotorSpeed / RotorDelay * delta);
            Rotor.Rotation = Mathf.Wrap(Rotor.Rotation + _speed * Mathf.Tau * delta, 0, Mathf.Tau);
        }
    }

    /// <summary>Unrelated waves make a flicker that does not seem to repeat.</summary>
    private static float Flicker(double time) =>
        0.86f + 0.07f * (float)(Mathf.Sin(time * 9.1) + Mathf.Sin(time * 14.3 + 1));

    private void ShowCharge(Sprite2D display, double share)
    {
        var size = display.Texture.GetSize();
        var height = size.Y * Mathf.CeilToInt(share * ChargeSteps) / ChargeSteps;
        display.RegionRect = new Rect2(0, size.Y - height, size.X, height);
        display.Offset = new Vector2(0, -height);
    }
}
