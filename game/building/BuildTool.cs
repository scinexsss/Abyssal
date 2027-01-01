using System;
using System.Collections.Generic;
using System.Linq;
using Abyssal.Gameplay.Base;
using Abyssal.Gameplay.Crew;
using Abyssal.Player;
using Abyssal.Simulation.World;
using Abyssal.World;
using Godot;

namespace Abyssal.Building;

/// <summary>
/// Lets the player dig and place tiles and destroy decorations with the mouse, within a fixed area around their character,
/// and outlines the tile under the pointer.
/// </summary>
public partial class BuildTool : Node2D
{
    private static readonly Color EditableColor = new(1, 1, 1, 0.9f);
    private static readonly Color LockedColor = new(0.9f, 0.3f, 0.25f, 0.9f);
    private static readonly Color ReachBorderColor = new(1, 1, 1, 0.25f);

    private TileWorld _world = null!;
    private ResearchBase _base = null!;
    private CrewSystem _crew = null!;
    private PlayerCharacter _player = null!;
    private int _selected;

    /// <summary>
    /// Tiles that can be edited to each side of the character. The default matches the camera view
    /// at normal zoom, and zooming out or using a larger window does not extend it.
    /// </summary>
    [Export] public Vector2I Reach { get; set; } = new(20, 11);

    /// <summary>Raised with an index into <see cref="Placeable"/> when the player picks another material.</summary>
    public event Action<int>? SelectionChanged;

    /// <summary>The solids the player can place, in the order of their number keys.</summary>
    public IReadOnlyList<TileMaterial> Placeable { get; private set; } = [];

    /// <summary>The tile under the pointer, or null when that is outside the world or on a panel.</summary>
    public TilePosition? Hovered { get; private set; }

    public void Setup(TileWorld world, ResearchBase researchBase, CrewSystem crew, PlayerCharacter player)
    {
        _world = world;
        _base = researchBase;
        _crew = crew;
        _player = player;
        Placeable = world.Materials.All.Where(material => material.Phase == MaterialPhase.Solid).ToArray();
    }

    public override void _Process(double delta)
    {
        Hovered = FindHovered();
        if (Hovered is { } tile && CanEdit(tile))
        {
            // What an edit removes or displaces leaves the world until there is an inventory and flowing water.
            if (IsHeldOrClicked("dig"))
            {
                // A decoration takes the hit for what is behind it.
                if (!_base.Decorations.TryDestroy(tile))
                {
                    _world.TryDig(tile, out _);
                }
            }
            else if (IsHeldOrClicked("place") && !IsOccupied(tile))
            {
                _world.TryPlace(tile, Placeable[_selected], out _);
            }
        }

        QueueRedraw();
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        var index = (int)(key.PhysicalKeycode - Key.Key1);
        if (index >= 0 && index < Placeable.Count && index < 9)
        {
            _selected = index;
            SelectionChanged?.Invoke(index);
        }
    }

    public override void _Draw()
    {
        var reach = WorldScale.RectOf(new TilePosition(_player.Tile.X - Reach.X, _player.Tile.Y - Reach.Y));
        reach.Size *= Reach * 2 + Vector2I.One;
        DrawRect(reach, ReachBorderColor, filled: false, width: 2);

        if (Hovered is { } tile)
        {
            var color = CanEdit(tile) ? EditableColor : LockedColor;
            DrawRect(WorldScale.RectOf(tile), color, filled: false, width: 2);
        }
    }

    // A quick click can start and end within one frame, when the button no longer counts as held.
    private static bool IsHeldOrClicked(StringName action) =>
        Input.IsActionPressed(action) || Input.IsActionJustPressed(action);

    private bool IsOccupied(TilePosition tile) =>
        _player.Overlaps(tile) || _crew.Members.Any(member => member.Overlaps(new TileArea(tile.X, tile.Y, 1, 1)));

    private bool CanEdit(TilePosition tile) => IsInReach(tile) && !_base.IsReserved(tile);

    private bool IsInReach(TilePosition tile) =>
        Math.Abs(tile.X - _player.Tile.X) <= Reach.X && Math.Abs(tile.Y - _player.Tile.Y) <= Reach.Y;

    private TilePosition? FindHovered()
    {
        var viewport = GetViewport();
        if (!GetViewportRect().HasPoint(viewport.GetMousePosition()) || viewport.GuiGetHoveredControl() is not null)
        {
            return null;
        }

        var tile = WorldScale.TileAt(GetGlobalMousePosition());
        return _world.Contains(tile) ? tile : null;
    }
}
