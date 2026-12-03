using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Props;

public partial class DestructibleProp : StaticBody2D, IDamageable
{
    [Export(PropertyHint.Range, "1,100,1,or_greater")]
    public int MaxHealth { get; set; } = 1;

    private HealthState _health = null!;

    public override void _Ready() => _health = new HealthState(MaxHealth);

    public void ReceiveHit(HitInfo hit)
    {
        if (hit.Damage > 0 && _health.ApplyDamage(hit.Damage) && !_health.IsAlive)
        {
            CollisionLayer = 0;
            QueueFree();
        }
    }
}
