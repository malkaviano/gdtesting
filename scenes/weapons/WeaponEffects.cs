using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Listens to its pawn's effect notifications and applies them to the world after movement.
/// </summary>
public partial class WeaponEffects : Node
{
    private Pawn _wielder = null!;

    public override void _EnterTree()
    {
        _wielder = GetParent<Pawn>();
        _wielder.EffectTriggered += OnEffectTriggered;
    }

    public override void _ExitTree() => _wielder.EffectTriggered -= OnEffectTriggered;

    public static bool CanReach(Pawn wielder, Pawn target, FacingDirection facing, AttackMove? move, double delta) =>
        move?.Effect is not MeleeStrikeEffect strike
        || MeleeCombat.CanReach(wielder, target, facing, strike, move.Motion, delta);

    private void OnEffectTriggered(AttackEffect effect, FacingDirection facing, System.Numerics.Vector2? aimDirection)
    {
        switch (effect)
        {
            case MeleeStrikeEffect strike:
                bool hit = MeleeCombat.Strike(_wielder, facing, strike);
                _wielder.Simulation.ReportMeleeContact(hit);
                break;
            case ProjectileShotEffect shot:
                _wielder.EquippedProfile?.ProjectileEmitter?.Fire(
                    _wielder, _wielder.BodyCenter, facing, aimDirection,
                    shot.Projectile, PhysicsLayers.HostileMaskFor(_wielder.Faction));
                break;
        }
    }
}
