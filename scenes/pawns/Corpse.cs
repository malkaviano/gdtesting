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
}
