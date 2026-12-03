using System.Collections.Generic;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Resolves triggered weapon effects (melee strikes/sweeps and projectile shots) for its owning pawn.
/// </summary>
public partial class WeaponEffects : Node
{
    private int _lastAttackId;
    private readonly HashSet<IDamageable> _hitTargets = [];

    public override void _ExitTree()
    {
        _hitTargets.Clear();
        _lastAttackId = 0;
    }

    /// <summary>
    /// Executes <paramref name="notification"/> and returns whether a melee check hit any target, or <see langword="null"/> for projectiles.
    /// </summary>
    internal bool? ResolveEffect(Pawn wielder, AttackEffectNotification notification)
    {
        if (notification.AttackId != _lastAttackId)
        {
            _hitTargets.Clear();
            _lastAttackId = notification.AttackId;
        }

        switch (notification.Effect)
        {
            case MeleeAttackEffect melee:
                (Vector2 startCenter, Vector2 endCenter) = MeleeCombat.ResolveSweepSegment(
                    wielder,
                    melee,
                    notification.Facing,
                    notification.StepTravel,
                    notification.StartFraction,
                    notification.EndFraction);
                return MeleeCombat.Strike(wielder, notification.Facing, melee, startCenter, endCenter, _hitTargets);

            case ProjectileShotEffect shot:
                if (wielder.EquippedProfile is not IProjectileWeaponProfile { ProjectileEmitter: { } emitter })
                {
                    throw new InvalidOperationException(
                        $"Pawn '{wielder.Name}' fired a projectile without a configured {nameof(IProjectileWeaponProfile)} emitter.");
                }

                emitter.Fire(
                    wielder, wielder.BodyCenter, notification.Facing, notification.AimDirection,
                    shot.Projectile, PhysicsLayers.HostileMaskFor(wielder.Faction));
                return null;

            default:
                return null;
        }
    }
}
