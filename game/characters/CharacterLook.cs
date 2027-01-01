using Godot;

namespace Abyssal.Characters;

/// <summary>
/// What one person looks like, put together from layers. Every layer fits every other, so a look can
/// combine the face of one person with the hair or clothes of another.
/// </summary>
[GlobalClass]
public partial class CharacterLook : Resource
{
    /// <summary>The folder in <c>characters/people</c> with the face and bare arms.</summary>
    [Export] public string Body { get; set; } = "";

    /// <summary>The folder in <c>characters/people</c> with the hair.</summary>
    [Export] public string Hair { get; set; } = "";

    /// <summary>The folder in <c>characters/outfits</c> with the work clothes.</summary>
    [Export] public string Outfit { get; set; } = "";

    /// <summary>The folder in <c>characters/outfits</c> with the equipment worn over the clothes.</summary>
    [Export] public string Gear { get; set; } = "";
}
