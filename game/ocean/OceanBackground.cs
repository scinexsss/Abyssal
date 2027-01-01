using System.Linq;
using Godot;

namespace Abyssal.Ocean;

/// <summary>Draws the distant ocean behind the world. Its shader does the drawing and this follows the camera.</summary>
public partial class OceanBackground : CanvasLayer
{
    private ColorRect _water = null!;
    private ShaderMaterial _shader = null!;
    private SeaLife[] _seaLife = [];
    private float _horizon;

    public override void _Ready()
    {
        _water = GetNode<ColorRect>("Water");
        _shader = (ShaderMaterial)_water.Material;
        _seaLife = GetChildren().OfType<SeaLife>().ToArray();
    }

    /// <summary>Sets the height in the world, in pixels, at which the distant seabed is in the middle of the view.</summary>
    public void Setup(float horizon)
    {
        _horizon = horizon;
        _shader.SetShaderParameter("horizon", horizon);
    }

    public override void _Process(double delta)
    {
        var screen = _water.GetViewportRect();
        var view = GetViewport().GetCanvasTransform().AffineInverse() * screen;
        _shader.SetShaderParameter("view_center", view.GetCenter());
        _shader.SetShaderParameter("view_size", view.Size);
        foreach (var animals in _seaLife)
        {
            animals.Follow(view.GetCenter(), view.Size, _horizon, screen.Size.X / view.Size.X);
        }
    }
}
