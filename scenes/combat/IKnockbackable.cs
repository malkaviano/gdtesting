using Godot;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Combat target contract for receiving knockback displacement from <see cref="World.GameMaster"/>.
/// </summary>
public interface IKnockbackable
{
    void ApplyKnockback(Vector2 knockback);
}
