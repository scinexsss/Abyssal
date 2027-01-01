using Abyssal.Gameplay.Base;
using Abyssal.Lighting;
using Godot;

namespace Abyssal.Base;

/// <summary>
/// The picture of a machine, with the parts that show what it is doing. Every part is optional.
/// </summary>
public partial class MachineArt : Node2D
{
    private float _speed;

    /// <summary>Turns while the machine operates.</summary>
    [Export] public Node2D? Rotor { get; set; }

    /// <summary>Full speed of the rotor, in turns per second.</summary>
    [Export] public float RotorSpeed { get; set; } = 1.6f;

    /// <summary>Time that the rotor needs to reach full speed or stop, in seconds.</summary>
    [Export] public float RotorDelay { get; set; } = 1.2f;

    /// <summary>Screens and lights, which are dark without power.</summary>
    [Export] public CanvasItem? Glow { get; set; }

    /// <summary>The light that the screens throw on what is near.</summary>
    [Export] public LightPoint? Light { get; set; }

    /// <summary>A lamp whose color shows the machine's state.</summary>
    [Export] public CanvasItem? Indicator { get; set; }

    [Export] public Color OperatingColor { get; set; } = new(0.42f, 0.86f, 0.52f);
    [Export] public Color IdleColor { get; set; } = new(0.95f, 0.66f, 0.25f);
    [Export] public Color BrokenColor { get; set; } = new(0.92f, 0.26f, 0.2f);

    /// <summary>Shows a state, and moves the parts by the time that has passed.</summary>
    public void Show(MachineState state, double delta)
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
            _speed = Mathf.MoveToward(_speed, target, RotorSpeed / RotorDelay * (float)delta);
            Rotor.Rotation = Mathf.Wrap(Rotor.Rotation + _speed * Mathf.Tau * (float)delta, 0, Mathf.Tau);
        }
    }
}
