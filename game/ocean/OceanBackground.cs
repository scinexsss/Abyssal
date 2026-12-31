using Godot;

namespace Abyssal.Ocean;

/// <summary>Draws the distant ocean behind the world. Its shader does the drawing and this follows the camera.</summary>
public partial class OceanBackground : CanvasLayer
{
    private ColorRect _water = null!;
    private ShaderMaterial _shader = null!;

    public override void _Ready()
    {
        _water = GetNode<ColorRect>("Water");
        _shader = (ShaderMaterial)_water.Material;
    }

    /// <summary>Sets the height in the world, in pixels, at which the distant seabed is in the middle of the view.</summary>
    public void Setup(float horizon) => _shader.SetShaderParameter("horizon", horizon);

    public override void _Process(double delta)
    {
        var view = GetViewport().GetCanvasTransform().AffineInverse() * _water.GetViewportRect();
        _shader.SetShaderParameter("view_center", view.GetCenter());
        _shader.SetShaderParameter("view_size", view.Size);
    }
}
