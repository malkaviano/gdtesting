using Godot;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Pawns;

/// <summary>
/// Non-colliding floor corpse left behind by a defeated <see cref="Pawn"/> to play its death animation.
/// </summary>
public partial class Corpse : AnimatedSprite2D
{
    public const int GroundZIndex = -1;

    /// <summary>
    /// Resolves <c>death_{dir}</c> when authored on <paramref name="frames"/>, falling back to non-directional <c>death</c>.
    /// </summary>
    public static string? ResolveDeathAnimation(SpriteFrames? frames, FacingDirection facing)
    {
        if (frames is null)
        {
            return null;
        }

        string directional = AnimationNames.ForDirection(AnimationNames.Death, facing);
        if (frames.HasAnimation(directional))
        {
            return directional;
        }

        return frames.HasAnimation(AnimationNames.Death) ? AnimationNames.Death : null;
    }

    /// <summary>
    /// Spawns a floor <see cref="Corpse"/> sibling beside <paramref name="source"/> when its sprites define a death clip.
    /// </summary>
    public static Corpse? SpawnFrom(Pawn source, AnimatedSprite2D? sprite, FacingDirection facing)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.GetParent() is null
            || sprite is null
            || ResolveDeathAnimation(sprite.SpriteFrames, facing) is not { } animation)
        {
            return null;
        }

        var corpse = new Corpse
        {
            Name = $"{source.Name}Corpse",
            SpriteFrames = sprite.SpriteFrames,
            Offset = sprite.Offset,
            Scale = sprite.Scale,
            TextureFilter = sprite.TextureFilter != TextureFilterEnum.ParentNode
                ? sprite.TextureFilter
                : source.TextureFilter,
            ZIndex = GroundZIndex,
        };
        source.AddSibling(corpse);
        corpse.GlobalPosition = source.GlobalPosition;
        corpse.Play(animation);
        return corpse;
    }
}
