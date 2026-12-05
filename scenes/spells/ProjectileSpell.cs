using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Spells;

/// <summary>Launches the equipped projectile spell when its caster releases the staff.</summary>
public partial class ProjectileSpell : Node
{
    [Export] public RadialProjectileEmitter Emitter { get; set; } = null!;
    [Export] public float Speed { get; set; } = 160.0f;
    [Export] public double LifetimeSeconds { get; set; } = 1.2;
    [Export] public int Damage { get; set; } = 1;

    public void Cast(Vector2 origin, Vector2 direction)
    {
        var wielder = GetParent<Pawn>();
        var aim = new System.Numerics.Vector2(direction.X, direction.Y);
        Emitter.Fire(wielder, origin, FacingDirectionExtensions.FromVector(aim), aim,
            new ProjectileSpec(Speed, LifetimeSeconds, Damage), PhysicsLayers.AttackMaskFor(wielder.Faction));
    }
}
