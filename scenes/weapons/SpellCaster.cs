using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Weapons;

/// <summary>Publishes the release of this wielder's spell in world coordinates.</summary>
public partial class SpellCaster : WeaponEffects
{
    [Signal]
    public delegate void CastReleasedEventHandler(Vector2 origin, Vector2 direction);

    internal void Release(Pawn wielder, CardinalOffsets tipOffsets, AttackEffectNotification cast)
    {
        var aim = cast.AimDirection ?? cast.Facing.ToUnitVector();
        System.Numerics.Vector2 localTip = tipOffsets.For(cast.Facing);
        Vector2 origin = wielder.ToGlobal(new Vector2(localTip.X, localTip.Y));
        EmitSignal(SignalName.CastReleased, origin, new Vector2(aim.X, aim.Y));
    }
}
