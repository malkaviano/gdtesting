using System.Collections.Generic;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Props;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Resolves combat hits, hit VFX, active hold lifecycles, corpse spawning, and prop destruction for scenes.
/// </summary>
public sealed class CombatSystem
{
    private readonly HoldTracker<Pawn, IHoldable> _holds = new();
    private readonly Dictionary<Pawn, Action> _exitHandlers = [];

    /// <summary>
    /// Applies <paramref name="hit"/> to <see cref="HitInfo.Target"/> and triggers damage, VFX, death, and destruction rules.
    /// </summary>
    public void ApplyHit(HitInfo hit)
    {
        ArgumentNullException.ThrowIfNull(hit.Attacker);
        ArgumentNullException.ThrowIfNull(hit.Target);

        switch (hit.Target)
        {
            case Pawn pawn:
                ApplyPawnHit(pawn, hit);
                break;
            case DestructibleProp prop:
                ApplyPropHit(prop, hit);
                break;
            default:
                throw new NotSupportedException($"Unsupported damageable target '{hit.Target.GetType().Name}'.");
        }
    }

    /// <summary>
    /// Spawns a floor <see cref="Corpse"/> sibling beside <paramref name="pawn"/> when its sprites define a death clip.
    /// </summary>
    public Corpse? SpawnCorpse(Pawn pawn)
    {
        ArgumentNullException.ThrowIfNull(pawn);

        AnimatedSprite2D? sprite = pawn.Sprite;
        if (pawn.GetParent() is null
            || sprite is null
            || Corpse.ResolveDeathAnimation(sprite.SpriteFrames, pawn.Facing) is not { } animation)
        {
            return null;
        }

        var corpse = new Corpse
        {
            Name = $"{pawn.Name}Corpse",
            SpriteFrames = sprite.SpriteFrames,
            Offset = sprite.Offset,
            Scale = sprite.Scale,
            TextureFilter = sprite.TextureFilter != CanvasItem.TextureFilterEnum.ParentNode
                ? sprite.TextureFilter
                : pawn.TextureFilter,
            ZIndex = Corpse.GroundZIndex,
        };
        pawn.AddSibling(corpse);
        corpse.GlobalPosition = pawn.GlobalPosition;
        corpse.Play(animation);
        return corpse;
    }

    /// <summary>
    /// Releases internal hold subscriptions and tracking state when shutting down.
    /// </summary>
    public void Clear()
    {
        foreach ((Pawn attacker, Action handler) in _exitHandlers)
        {
            if (GodotObject.IsInstanceValid(attacker))
            {
                attacker.TreeExiting -= handler;
            }
        }

        _exitHandlers.Clear();
        _holds.Clear();
    }

    private void ApplyPawnHit(Pawn pawn, HitInfo hit)
    {
        if (!pawn.IsAlive)
        {
            return;
        }

        if (hit.Damage > 0 && pawn.ApplyDamage(hit.Damage))
        {
            if (pawn.ShowBloodSplash && hit.CausesBloodSplash && pawn.BloodSplashScene is not null)
            {
                SpawnEffect(pawn, pawn.BloodSplashScene, hit.ImpactPosition ?? pawn.BodyCenter);
            }
        }

        if (hit.ImpactScene is not null)
        {
            SpawnEffect(pawn, hit.ImpactScene, hit.ImpactPosition ?? pawn.BodyCenter);
        }

        if (pawn.IsAlive)
        {
            TryApplyHold(hit.Attacker, pawn, hit.HoldDurationSeconds);
        }

        TryApplyKnockback(pawn, hit.Knockback);

        if (!pawn.IsAlive)
        {
            HandlePawnDeath(pawn);
        }
    }

    private void HandlePawnDeath(Pawn pawn)
    {
        ReleaseHoldsBy(pawn);
        UntrackVictim(pawn);
        pawn.ClearHold();
        SpawnCorpse(pawn);
        pawn.QueueFree();
    }

    private void TryApplyHold(Pawn attacker, IDamageable target, double durationSeconds)
    {
        if (target is not IHoldable holdable
            || durationSeconds <= 0.0
            || !GodotObject.IsInstanceValid(attacker)
            || !attacker.IsInsideTree()
            || !attacker.IsAlive)
        {
            return;
        }

        holdable.ApplyHold(durationSeconds);
        TrackHold(attacker, holdable);
    }

    private static void TryApplyKnockback(IDamageable target, Vector2 knockback)
    {
        if (target is not IKnockbackable knockbackable
            || knockback == Vector2.Zero
            || (target is IHoldable holdable && holdable.IsHeld))
        {
            return;
        }

        knockbackable.ApplyKnockback(knockback);
    }

    private void TrackHold(Pawn attacker, IHoldable victim)
    {
        HoldTrackResult<Pawn> tracked = _holds.Track(attacker, victim);
        if (tracked.EmptiedPreviousAttacker is { } previous)
        {
            DetachExitHandler(previous);
        }

        if (tracked.AttackerBecameActive)
        {
            Action onExiting = () => ReleaseHoldsBy(attacker);
            _exitHandlers[attacker] = onExiting;
            attacker.TreeExiting += onExiting;
        }
    }

    private void ReleaseHoldsBy(Pawn attacker)
    {
        DetachExitHandler(attacker);
        foreach (IHoldable victim in _holds.ReleaseByAttacker(attacker))
        {
            if (victim is not GodotObject obj || GodotObject.IsInstanceValid(obj))
            {
                victim.ClearHold();
            }
        }
    }

    private void UntrackVictim(IHoldable victim)
    {
        if (_holds.UntrackVictim(victim) is { } emptiedAttacker)
        {
            DetachExitHandler(emptiedAttacker);
        }
    }

    private void DetachExitHandler(Pawn attacker)
    {
        if (_exitHandlers.Remove(attacker, out Action? handler) && GodotObject.IsInstanceValid(attacker))
        {
            attacker.TreeExiting -= handler;
        }
    }

    private static void ApplyPropHit(DestructibleProp prop, HitInfo hit)
    {
        if (!prop.IsAlive)
        {
            return;
        }

        if (hit.ImpactScene is not null)
        {
            SpawnEffect(prop, hit.ImpactScene, hit.ImpactPosition ?? prop.GlobalPosition);
        }

        if (hit.Damage > 0 && prop.ApplyDamage(hit.Damage) && !prop.IsAlive)
        {
            if (prop.DestroyedTexture is null)
            {
                prop.DisableCollisions();
                prop.QueueFree();
                return;
            }

            prop.BreakIntoDebris();
        }
    }

    private static void SpawnEffect(Node anchor, PackedScene effectScene, Vector2 globalPosition)
    {
        if (anchor.GetParent() is null)
        {
            return;
        }

        var effect = effectScene.Instantiate<Node2D>();
        anchor.AddSibling(effect);
        effect.GlobalPosition = globalPosition;
    }
}
