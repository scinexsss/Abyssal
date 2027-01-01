using System;
using Godot;

namespace Abyssal.Base;

/// <summary>Pieces of a picture that drift apart, sink and fade in the water, and then remove themselves.</summary>
public partial class Debris : Node2D
{
    private const int PieceSize = 64;
    private const float Seconds = 2.6f;
    private const float FadeSeconds = 0.9f;

    // In world pixels and seconds. Water stops the burst quickly, and then the pieces sink.
    private const float Burst = 95;
    private const float Drag = 2.4f;
    private const float SinkSpeed = 34;
    private const float MaxSpin = 2.2f;

    private readonly Texture2D _texture;
    private readonly float _scale;
    private readonly Piece[] _pieces;
    private float _age;

    /// <param name="texture">The picture to break, whose top left corner is at this node.</param>
    /// <param name="scale">World pixels per pixel of the picture.</param>
    public Debris(Texture2D texture, float scale)
    {
        _texture = texture;
        _scale = scale;
        var columns = texture.GetWidth() / PieceSize;
        var rows = texture.GetHeight() / PieceSize;
        _pieces = new Piece[columns * rows];
        var middle = texture.GetSize() / 2;
        for (var i = 0; i < _pieces.Length; i++)
        {
            var region = new Rect2(i % columns * PieceSize, i / columns * PieceSize, PieceSize, PieceSize);
            var outward = (region.GetCenter() - middle).Normalized();
            var push = (outward + Vector2.FromAngle(Random.Shared.NextSingle() * Mathf.Tau) * 0.7f) * Burst;
            _pieces[i] = new Piece(region, push, (Random.Shared.NextSingle() * 2 - 1) * MaxSpin);
        }
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= Seconds)
        {
            QueueFree();
            return;
        }

        Modulate = Colors.White with { A = Mathf.Min(1, (Seconds - _age) / FadeSeconds) };
        QueueRedraw();
    }

    public override void _Draw()
    {
        // How far a push has carried by now, when drag wears it down.
        var carried = (1 - MathF.Exp(-Drag * _age)) / Drag;
        var sunk = SinkSpeed * (_age - carried);
        foreach (var (region, push, spin) in _pieces)
        {
            var place = region.GetCenter() * _scale + push * carried + new Vector2(0, sunk);
            DrawSetTransform(place, spin * _age, Vector2.One * _scale);
            DrawTextureRectRegion(_texture, new Rect2(-region.Size / 2, region.Size), region);
        }
    }

    /// <param name="Region">Its part of the picture.</param>
    /// <param name="Push">Speed at which it flies off.</param>
    /// <param name="Spin">Turning speed, in radians per second.</param>
    private readonly record struct Piece(Rect2 Region, Vector2 Push, float Spin);
}
