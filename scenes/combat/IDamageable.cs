namespace GdTesting.Scenes.Combat;

/// <summary>
/// Combat target contract exposing damage application for resolution through <see cref="World.GameMaster"/>.
/// </summary>
public interface IDamageable
{
    bool ApplyDamage(int amount);
}
