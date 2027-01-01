using Godot;

namespace Abyssal.Lighting;

/// <summary>
/// Loads a picture together with its relief, for shaders that include light.gdshaderinc. The art
/// scripts save them as <c>name.png</c> and <c>name_relief.png</c>.
/// </summary>
public static class LitTexture
{
    /// <param name="path">The picture's path without its ending.</param>
    public static CanvasTexture Load(string path) => new()
    {
        DiffuseTexture = GD.Load<Texture2D>($"{path}.png"),
        NormalTexture = GD.Load<Texture2D>($"{path}_relief.png"),
    };
}
