using System.Collections.Generic;
using Abyssal.Gameplay.Base;
using Abyssal.Lighting;
using Abyssal.World;
using Godot;

namespace Abyssal.Base;

/// <summary>
/// Draws the decorations outside a base, from <c>base/decorations/&lt;id&gt;.png</c>, and breaks one into
/// pieces when it is destroyed. They are behind the hull, which hides how they are fastened.
/// </summary>
public partial class DecorationView : Node2D
{
    private const float ArtScale = WorldScale.PixelsPerTile / 128f;

    private readonly Dictionary<Decoration, Sprite2D> _sprites = [];

    /// <summary>The light and shade that decorations and their pieces are drawn with.</summary>
    [Export] public Material Lit { get; set; } = null!;

    public void Setup(Decorations decorations, TileWorldView view)
    {
        foreach (var decoration in decorations.All)
        {
            var sprite = new Sprite2D
            {
                Texture = LitTexture.Load($"res://base/decorations/{decoration.Definition.Id}"),
                Material = Lit,
                Centered = false,
                Position = WorldScale.RectOf(decoration.Area).Position,
                Scale = Vector2.One * ArtScale,
            };
            AddChild(sprite);
            _sprites.Add(decoration, sprite);
        }

        decorations.Destroyed += Break;
        view.TilesChanged += decorations.Update;
    }

    private void Break(Decoration decoration)
    {
        _sprites.Remove(decoration, out var sprite);
        AddChild(new Debris(sprite!.Texture, ArtScale) { Position = sprite.Position, Material = Lit });
        sprite.QueueFree();
    }
}
