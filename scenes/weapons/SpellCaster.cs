using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Weapons;

/// <summary>Publishes the release of this wielder's spell in world coordinates.</summary>
public partial class SpellCaster : WeaponEffects
{
    [Signal]
    public delegate void CastReleasedEventHandler(Vector2 origin, Vector2 direction);

    internal void Release(Pawn wielder, StaffWeaponProfile staff, AttackEffectNotification cast)
    {
        var aim = cast.AimDirection ?? cast.Facing.ToUnitVector();
        Vector2 origin = wielder.ToGlobal(staff.TipOffsets[cast.Facing]);
        EmitSignal(SignalName.CastReleased, origin, new Vector2(aim.X, aim.Y));
    }
}
