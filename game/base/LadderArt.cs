using Godot;

namespace Abyssal.Base;

/// <summary>A ladder, whose picture of one tile repeats for its whole height.</summary>
public partial class LadderArt : Node2D
{
    public void Show(int tiles)
    {
        var body = GetNode<Sprite2D>("Body");
        var size = new Vector2(body.RegionRect.Size.X, body.Texture.GetHeight() * tiles);
        body.RegionRect = new Rect2(Vector2.Zero, size);
        body.Offset = new Vector2(0, -size.Y);
    }
}
