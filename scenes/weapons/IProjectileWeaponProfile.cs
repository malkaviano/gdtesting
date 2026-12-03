using Godot;

namespace GdTesting.Scenes.Weapons;

/// <summary>
/// Contract for weapon profiles capable of launching projectiles via an authored <see cref="ProjectileEmitter"/>.
/// </summary>
public interface IProjectileWeaponProfile
{
    ProjectileEmitterProfile? ProjectileEmitter { get; }
    PackedScene? ProjectileScene => ProjectileEmitter?.ProjectileScene;
}
