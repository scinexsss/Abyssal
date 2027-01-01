using Godot;

namespace Abyssal.Characters;

/// <summary>
/// What one person looks like, put together from layers. Every layer fits every other, so a look can
/// combine the face of one person with the hair or uniform of another.
/// </summary>
[GlobalClass]
public partial class CharacterLook : Resource
{
    /// <summary>The folder in <c>characters/people</c> with the face and lower arms.</summary>
    [Export] public string Body { get; set; } = "";

    /// <summary>The folder in <c>characters/people</c> with the hair.</summary>
    [Export] public string Hair { get; set; } = "";

    /// <summary>The folder in <c>characters/outfits</c> with the variation of the uniform they wear.</summary>
    [Export] public string Outfit { get; set; } = "";
}
