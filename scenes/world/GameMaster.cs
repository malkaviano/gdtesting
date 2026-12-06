using System.Collections.Generic;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Props;
using GdTesting.Simulation.Persistence;

namespace GdTesting.Scenes.World;

/// <summary>
/// Autoload coordinator resolving combat hits, hit VFX, pawn death, corpse spawning, prop destruction, and scene transitions.
/// </summary>
public partial class GameMaster : Node
{
    public static GameMaster Instance { get; private set; } = null!;

    public SceneTransitionStore Transitions { get; } = new();

    private sealed class ActiveHoldGroup(Action onAttackerExiting)
    {
        public HashSet<IHoldable> Victims { get; } = [];
        public Action OnAttackerExiting { get; } = onAttackerExiting;
    }

    private readonly Dictionary<Pawn, ActiveHoldGroup> _holdsByAttacker = [];
    private readonly Dictionary<IHoldable, Pawn> _holderByVictim = [];

    public override void _EnterTree() => Instance = this;

    public override void _ExitTree()
    {
        foreach ((Pawn attacker, ActiveHoldGroup group) in _holdsByAttacker)
        {
            if (IsInstanceValid(attacker))
            {
                attacker.TreeExiting -= group.OnAttackerExiting;
            }
        }

        _holdsByAttacker.Clear();
        _holderByVictim.Clear();
        Transitions.Clear();

        if (ReferenceEquals(Instance, this))
        {
            Instance = null!;
        }
    }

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
            || !IsInstanceValid(attacker)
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
        UntrackVictim(victim);
        if (!_holdsByAttacker.TryGetValue(attacker, out ActiveHoldGroup? group))
        {
            Action onExiting = () => ReleaseHoldsBy(attacker);
            group = new ActiveHoldGroup(onExiting);
            _holdsByAttacker.Add(attacker, group);
            attacker.TreeExiting += onExiting;
        }

        group.Victims.Add(victim);
        _holderByVictim[victim] = attacker;
    }

    private void ReleaseHoldsBy(Pawn attacker)
    {
        if (!_holdsByAttacker.Remove(attacker, out ActiveHoldGroup? group))
        {
            return;
        }

        if (IsInstanceValid(attacker))
        {
            attacker.TreeExiting -= group.OnAttackerExiting;
        }

        foreach (IHoldable victim in group.Victims)
        {
            _holderByVictim.Remove(victim);
            if (victim is not GodotObject obj || IsInstanceValid(obj))
            {
                victim.ClearHold();
            }
        }
    }

    private void UntrackVictim(IHoldable victim)
    {
        if (!_holderByVictim.Remove(victim, out Pawn? attacker))
        {
            return;
        }

        if (_holdsByAttacker.TryGetValue(attacker, out ActiveHoldGroup? group)
            && group.Victims.Remove(victim)
            && group.Victims.Count == 0)
        {
            _holdsByAttacker.Remove(attacker);
            if (IsInstanceValid(attacker))
            {
                attacker.TreeExiting -= group.OnAttackerExiting;
            }
        }
    }

    private void ApplyPropHit(DestructibleProp prop, HitInfo hit)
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
