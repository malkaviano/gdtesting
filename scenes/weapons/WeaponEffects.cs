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
    /// Executes <paramref name="notification"/> and returns whether an area check hit any target, or <see langword="null"/> for projectiles.
    /// </summary>
    internal bool? ResolveEffect(Pawn wielder, AttackEffectNotification notification)
    {
        if (notification.AttackId != _lastAttackId)
        {
            _hitTargets.Clear();
            _lastAttackId = notification.AttackId;
        }

        return AttackEffectHandlers.Resolve(wielder, notification, _hitTargets);
    }
}
