namespace GdTesting.Scenes.Combat;

/// <summary>
/// Generic combat contract implemented by any scene node that can receive damage or knockback.
/// </summary>
public interface IDamageable
{
    void ReceiveHit(HitInfo hit);
}
