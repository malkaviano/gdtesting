using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Props;

public partial class DestructibleProp : StaticBody2D, IDamageable
{
    [Export(PropertyHint.Range, "1,100,1,or_greater")]
    public int MaxHealth { get; set; } = 1;

    [Export]
    public Texture2D? DestroyedTexture { get; set; }

    private HealthState _health = null!;

    public override void _Ready() => _health = new HealthState(MaxHealth);

    public void ReceiveHit(HitInfo hit)
    {
        if (hit.Damage > 0 && _health.ApplyDamage(hit.Damage) && !_health.IsAlive)
        {
            CollisionLayer = 0;
            DisableColliders();
            if (DestroyedTexture is null)
            {
                QueueFree();
                return;
            }

            var sprite = GetNode<Sprite2D>(nameof(Sprite2D));
            sprite.Texture = DestroyedTexture;
            sprite.ZIndex = -1;
        }
    }

    private void DisableColliders()
    {
        foreach (Node child in GetChildren())
        {
            switch (child)
            {
                case Area2D hurtbox:
                    hurtbox.CollisionLayer = 0;
                    break;
                case CollisionShape2D shape:
                    shape.Disabled = true;
                    shape.Visible = false;
                    break;
                case CollisionPolygon2D polygon:
                    polygon.Disabled = true;
                    polygon.Visible = false;
                    break;
            }
        }
    }
}
