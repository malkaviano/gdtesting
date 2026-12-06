using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Spells;

/// <summary>Launches the equipped projectile spell when its caster releases the staff.</summary>
public partial class ProjectileSpell : Node
{
    [Export] public PackedScene ProjectileScene { get; set; } = null!;
    [Export(PropertyHint.Range, "0,128,0.5,or_greater,suffix:px")] public float SpawnDistance { get; set; }
    [Export] public float Speed { get; set; } = 160.0f;
    [Export] public double LifetimeSeconds { get; set; } = 1.2;
    [Export] public int Damage { get; set; } = 1;

    public void Cast(Vector2 origin, Vector2 direction)
    {
        if (ProjectileScene is null)
        {
            throw new InvalidOperationException($"{nameof(ProjectileSpell)} '{Name}' requires a configured {nameof(ProjectileScene)}.");
        }

        var wielder = GetParent<Pawn>();
        var aim = new System.Numerics.Vector2(direction.X, direction.Y);
        var emitter = new RadialProjectileEmitterSpec(ProjectileScene.ResourcePath, SpawnDistance);
        ProjectileLauncher.Fire(
            emitter,
            ProjectileScene,
            wielder,
            origin,
            FacingDirectionExtensions.FromVector(aim),
            aim,
            new ProjectileSpec(Speed, LifetimeSeconds, Damage),
            PhysicsLayers.AttackMaskFor(wielder.Faction));
    }
}
