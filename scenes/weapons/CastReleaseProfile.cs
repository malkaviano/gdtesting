using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

[Tool]
[GlobalClass]
public partial class CastReleaseProfile : AttackEffectProfile
{
    internal override AttackEffectCategory Category => AttackEffectCategory.CastRelease;

    public override void ValidateFor(ArmedWeaponProfile owner, AttackMoveProfile move)
    {
        base.ValidateFor(owner, move);
        if (owner is not StaffWeaponProfile)
        {
            throw new InvalidOperationException($"{nameof(CastReleaseProfile)} requires a staff with tip offsets.");
        }
    }

    public override void _ValidateProperty(Godot.Collections.Dictionary property)
    {
        if (property["name"].AsString() is nameof(Damage) or nameof(Knockback))
        {
            property["usage"] = (long)PropertyUsageFlags.None;
        }
    }

    public override AttackEffect ToAttackEffect() => new CastReleaseEffect(TriggerTimeSeconds);
}
