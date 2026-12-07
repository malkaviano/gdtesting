using System;
using Godot;
using GdTesting.Simulation;
using GdTesting.Simulation.Persistence;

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
    /// Captures durable floor corpse visuals for a defeated <paramref name="pawn"/>, or <see langword="null"/> when unsupported.
    /// </summary>
    public static CorpseSnapshot? CaptureSnapshot(Pawn pawn)
    {
        ArgumentNullException.ThrowIfNull(pawn);

        AnimatedSprite2D? sprite = pawn.Sprite;
        if (sprite?.SpriteFrames is not { } frames
            || string.IsNullOrWhiteSpace(frames.ResourcePath)
            || ResolveDeathAnimation(frames, pawn.Facing) is null)
        {
            return null;
        }

        return new CorpseSnapshot(
            frames.ResourcePath,
            pawn.Facing,
            new PositionSnapshot(sprite.Offset.X, sprite.Offset.Y),
            new PositionSnapshot(sprite.Scale.X, sprite.Scale.Y));
    }

    /// <summary>
    /// Spawns a non-colliding <see cref="Corpse"/> settled on the final frame of its death animation at <paramref name="globalPosition"/>.
    /// </summary>
    public static Corpse? SpawnSettled(
        Node sceneRoot,
        CorpseSnapshot snapshot,
        Vector2 globalPosition,
        string? nodeName = null)
    {
        ArgumentNullException.ThrowIfNull(sceneRoot);
        ArgumentNullException.ThrowIfNull(snapshot);
        snapshot.Validate();

        if (!ResourceLoader.Exists(snapshot.SpriteFramesPath))
        {
            return null;
        }

        SpriteFrames? frames = GD.Load<SpriteFrames>(snapshot.SpriteFramesPath);
        string? animation = ResolveDeathAnimation(frames, snapshot.Facing);
        if (frames is null || animation is null)
        {
            return null;
        }

        int lastFrame = Math.Max(0, frames.GetFrameCount(animation) - 1);
        var corpse = new Corpse
        {
            Name = string.IsNullOrWhiteSpace(nodeName) ? nameof(Corpse) : nodeName.Trim(),
            SpriteFrames = frames,
            Offset = new Vector2(snapshot.Offset.X, snapshot.Offset.Y),
            Scale = new Vector2(snapshot.Scale.X, snapshot.Scale.Y),
            TextureFilter = TextureFilterEnum.Nearest,
            ZIndex = GroundZIndex,
            Position = sceneRoot is Node2D root2D ? root2D.ToLocal(globalPosition) : globalPosition,
        };

        sceneRoot.AddChild(corpse);
        corpse.GlobalPosition = globalPosition;
        corpse.Animation = animation;
        corpse.Stop();
        corpse.Frame = lastFrame;
        return corpse;
    }
}
