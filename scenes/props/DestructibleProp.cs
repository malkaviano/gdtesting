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

    public bool IsAlive => _health.IsAlive;

    public override void _Ready() => _health = new HealthState(MaxHealth);

    public bool ApplyDamage(int amount) => _health.ApplyDamage(amount);

    internal void DisableCollisions()
    {
        CollisionLayer = 0;
        DisableColliders();
    }

    internal void BreakIntoDebris()
    {
        DisableCollisions();
        var sprite = GetNode<Sprite2D>(nameof(Sprite2D));
        sprite.Texture = DestroyedTexture;
        sprite.ZIndex = -1;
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
