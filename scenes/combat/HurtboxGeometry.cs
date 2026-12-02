using Godot;

namespace GdTesting.Scenes.Combat;

internal readonly struct HurtboxGeometry(Node2D? collider, bool mirrorLocalX = false, Vector2? centerOverride = null)
{
    public bool IsValid => collider switch
    {
        CollisionShape2D { Shape: not null } => true,
        CollisionPolygon2D { Polygon.Length: >= 3 } => true,
        _ => false,
    };

    public Vector2 LocalCenter
    {
        get
        {
            if (!IsValid)
            {
                throw new InvalidOperationException("Hurtbox requires a configured collision shape or polygon.");
            }

            if (centerOverride is { } explicitCenter)
            {
                return explicitCenter;
            }

            return collider switch
            {
                CollisionShape2D { Shape: not null } shape => shape.Position,
                CollisionPolygon2D { Polygon.Length: >= 3 } polygon => ComputePolygonBounds(polygon).GetCenter(),
                _ => throw new InvalidOperationException("Hurtbox requires a configured collision shape or polygon."),
            };
        }
    }

    public Rect2 GetLocalBounds()
    {
        switch (collider)
        {
            case CollisionShape2D { Shape: { } shape } shapeNode:
            {
                float halfX = ComputeShapeSupport(shapeNode.Transform, shape, Vector2.Right)
                    ?? shape.GetRect().Size.X * 0.5f;
                float halfY = ComputeShapeSupport(shapeNode.Transform, shape, Vector2.Down)
                    ?? shape.GetRect().Size.Y * 0.5f;
                var halfSize = new Vector2(halfX, halfY);
                return new Rect2(shapeNode.Position - halfSize, halfSize * 2.0f);
            }
            case CollisionPolygon2D { Polygon.Length: >= 3 } polygon:
                return ComputePolygonBounds(polygon);
            default:
                throw new InvalidOperationException("Hurtbox requires a configured collision shape or polygon.");
        }
    }

    public void SetDisabled(bool disabled)
    {
        switch (collider)
        {
            case CollisionShape2D shape:
                shape.Disabled = disabled;
                break;
            case CollisionPolygon2D polygon:
                polygon.Disabled = disabled;
                break;
        }
    }

    private Transform2D LocalPolygonTransform(CollisionPolygon2D polygon) =>
        mirrorLocalX ? Transform2D.FlipX * polygon.Transform : polygon.Transform;

    private Rect2 ComputePolygonBounds(CollisionPolygon2D polygon)
    {
        Vector2[] vertices = polygon.Polygon;
        Transform2D transform = LocalPolygonTransform(polygon);
        Vector2 first = transform * vertices[0];
        Vector2 min = first;
        Vector2 max = first;
        for (int i = 1; i < vertices.Length; i++)
        {
            Vector2 vertex = transform * vertices[i];
            min = new Vector2(Mathf.Min(min.X, vertex.X), Mathf.Min(min.Y, vertex.Y));
            max = new Vector2(Mathf.Max(max.X, vertex.X), Mathf.Max(max.Y, vertex.Y));
        }

        return new Rect2(min, max - min);
    }

    public bool TryMeasureSupport(
        Vector2 referenceOrigin,
        Vector2 unitDir,
        bool useGlobalTransform,
        out float extent)
    {
        if (collider is CollisionShape2D { Shape: { } shape } shapeNode && (!useGlobalTransform || !shapeNode.Disabled))
        {
            Transform2D xform = useGlobalTransform ? shapeNode.GlobalTransform : shapeNode.Transform;
            float centerProjection = (xform.Origin - referenceOrigin).Dot(unitDir);
            if (ComputeShapeSupport(xform, shape, unitDir) is { } halfExtent)
            {
                extent = Mathf.Max(0.0f, centerProjection + halfExtent);
                return true;
            }
        }

        if (collider is CollisionPolygon2D { Polygon.Length: >= 3 } polygon && (!useGlobalTransform || !polygon.Disabled))
        {
            Transform2D xform = useGlobalTransform ? polygon.GlobalTransform : LocalPolygonTransform(polygon);
            float best = float.NegativeInfinity;
            foreach (Vector2 vertex in polygon.Polygon)
            {
                best = Mathf.Max(best, ((xform * vertex) - referenceOrigin).Dot(unitDir));
            }

            extent = Mathf.Max(0.0f, best);
            return true;
        }

        extent = 0.0f;
        return false;
    }

    private static float? ComputeShapeSupport(Transform2D xform, Shape2D shape, Vector2 unitDir)
    {
        switch (shape)
        {
            case CircleShape2D circle:
            {
                Vector2 ex = xform.BasisXform(Vector2.Right * circle.Radius);
                Vector2 ey = xform.BasisXform(Vector2.Down * circle.Radius);
                float dx = ex.Dot(unitDir);
                float dy = ey.Dot(unitDir);
                return Mathf.Sqrt(dx * dx + dy * dy);
            }
            case RectangleShape2D rect:
            {
                Vector2 ex = xform.BasisXform(Vector2.Right * (rect.Size.X * 0.5f));
                Vector2 ey = xform.BasisXform(Vector2.Down * (rect.Size.Y * 0.5f));
                return Mathf.Abs(ex.Dot(unitDir)) + Mathf.Abs(ey.Dot(unitDir));
            }
            case CapsuleShape2D capsule:
            {
                float halfStraight = Mathf.Max(0.0f, capsule.Height * 0.5f - capsule.Radius);
                Vector2 axis = xform.BasisXform(Vector2.Down * halfStraight);
                Vector2 rx = xform.BasisXform(Vector2.Right * capsule.Radius);
                Vector2 ry = xform.BasisXform(Vector2.Down * capsule.Radius);
                float rdx = rx.Dot(unitDir);
                float rdy = ry.Dot(unitDir);
                return Mathf.Abs(axis.Dot(unitDir)) + Mathf.Sqrt(rdx * rdx + rdy * rdy);
            }
            default:
                return null;
        }
    }
}
