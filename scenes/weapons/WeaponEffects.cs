using System.Collections.Generic;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Listens to its pawn's effect notifications and applies swept melee hits or projectile shots after movement.
/// </summary>
public partial class WeaponEffects : Node
{
    private Pawn _wielder = null!;
    private int _lastAttackId;
    private readonly HashSet<IDamageable> _hitTargets = [];

    public override void _EnterTree()
    {
        _wielder = GetParent<Pawn>();
        _wielder.EffectTriggered += OnEffectTriggered;
    }

    public override void _ExitTree()
    {
        _wielder.EffectTriggered -= OnEffectTriggered;
        _hitTargets.Clear();
        _lastAttackId = 0;
    }

    public static bool CanReach(Pawn wielder, Pawn target, FacingDirection facing, AttackMove? move, double delta) =>
        move?.Effect is not MeleeStrikeEffect strike
        || MeleeCombat.CanReach(wielder, target, facing, strike, move.Motion, delta);

    private void OnEffectTriggered(AttackEffectNotification notification)
    {
        if (notification.AttackId != _lastAttackId)
        {
            _hitTargets.Clear();
            _lastAttackId = notification.AttackId;
        }

        switch (notification.Effect)
        {
            case MeleeStrikeEffect strike:
                (Vector2 startCenter, Vector2 endCenter) = MeleeCombat.ResolveSweepSegment(
                    _wielder,
                    strike,
                    notification.Facing,
                    notification.StepTravel,
                    notification.StartFraction,
                    notification.EndFraction);
                bool hit = MeleeCombat.Strike(_wielder, notification.Facing, strike, startCenter, endCenter, _hitTargets);
                _wielder.Simulation.ReportMeleeContact(hit);
                break;
            case ProjectileShotEffect shot:
                _wielder.EquippedProfile?.ProjectileEmitter?.Fire(
                    _wielder, _wielder.BodyCenter, notification.Facing, notification.AimDirection,
                    shot.Projectile, PhysicsLayers.HostileMaskFor(_wielder.Faction));
                break;
        }
    }
}
