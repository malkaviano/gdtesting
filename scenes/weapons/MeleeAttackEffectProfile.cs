using Godot;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Base editor resource for melee overlap effects with shared origin, forward offset, and radius.
/// </summary>
[Tool]
[GlobalClass]
public abstract partial class MeleeAttackEffectProfile : AttackEffectProfile
{
    [Export]
    public MeleeOrigin Origin { get; set; } = MeleeOrigin.FrontSurface;

    [Export(PropertyHint.Range, "0,128,0.5,or_greater,suffix:px")]
    public float ForwardOffset { get; set; } = 4.0f;

    [Export(PropertyHint.Range, "1,128,0.5,or_greater,suffix:px")]
    public float Radius { get; set; } = 12.0f;
}
