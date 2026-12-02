using Godot;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// A left-facing polygon that reflects across its parent's local X = 0 axis.
/// </summary>
[Tool]
public partial class MirroredHurtboxPolygon : CollisionPolygon2D
{
    // Godot can save the scene while the editor is previewing the right-facing polygon.
    private static readonly StringName MirrorFlag = "_hurtbox_mirrored";
    public bool Mirrored => HasMeta(MirrorFlag);

    public void SetMirrored(bool mirrored)
    {
        if (Mirrored == mirrored)
        {
            return;
        }

        // Reflect both the vertices and their local frame to keep the collider scale positive.
        Vector2[] vertices = Polygon;
        for (int i = 0; i < vertices.Length; i++)
        {
            vertices[i].X = -vertices[i].X;
        }

        Transform = Transform2D.FlipX * Transform * Transform2D.FlipX;
        Polygon = vertices;
        if (mirrored)
        {
            SetMeta(MirrorFlag, true);
        }
        else
        {
            RemoveMeta(MirrorFlag);
        }
    }
}
