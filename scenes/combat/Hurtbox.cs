using System.Collections.Generic;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Combat;

/// <summary>
/// Encapsulates an actor's combat collider(s), activating the appropriate collider when facing changes.
/// </summary>
[Tool]
public partial class Hurtbox : Node, IHurtbox
{
    public const string DefaultColliderNodeName = "HurtboxCollider";

    [Export]
    public Node2D? DefaultCollider { get; set; }

    [ExportGroup("Directional Overrides")]
    [Export]
    public Node2D? DownCollider { get; set; }

    [Export]
    public Node2D? LeftCollider { get; set; }

    [Export]
    public Node2D? RightCollider { get; set; }

    [Export]
    public Node2D? UpCollider { get; set; }

    private Node2D? _owner;
    private FacingDirection _activeFacing = FacingDirection.Down;
    private bool _hasExplicitFacing;

    public FacingDirection ActiveFacing => _activeFacing;
    public CollisionObject2D? PhysicsBody => OwnerNode as CollisionObject2D;
    public Vector2 LocalCenter => GetLocalCenter(_activeFacing);
    public Vector2 WorldCenter => ToGlobal(LocalCenter);

    private Node2D? OwnerNode => _owner ??= GetParentOrNull<Node2D>();

    public override string[] _GetConfigurationWarnings()
    {
        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            if (!HasCollider(facing))
            {
                return ["Hurtbox requires a valid DefaultCollider or all directional collider overrides."];
            }
        }

        return [];
    }

    public override void _EnterTree() => _owner = GetParentOrNull<Node2D>();

    public override void _ExitTree() => _owner = null;

    public override void _Ready()
    {
        _owner = GetParentOrNull<Node2D>();
        FacingDirection targetFacing = !_hasExplicitFacing && _owner is Pawn pawn
            ? pawn.InitialFacing
            : _activeFacing;

        if (Engine.IsEditorHint())
        {
            if (HasCollider(targetFacing))
            {
                SetFacing(targetFacing);
            }

            return;
        }

        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            RequireCollider(facing);
        }

        SetFacing(targetFacing);
    }

    internal bool HasCollider(FacingDirection facing) => IsValidCollider(ResolveCollider(facing));

    public void SetFacing(FacingDirection facing)
    {
        _activeFacing = facing;
        _hasExplicitFacing = true;

        Node2D? active = Engine.IsEditorHint()
            ? (HasCollider(facing) ? ResolveCollider(facing) : null)
            : RequireCollider(facing);
        if (active is null)
        {
            return;
        }

        List<Node2D> colliders = CollectManagedColliders();
        bool manageVisibility = colliders.Count > 1;
        foreach (Node2D collider in colliders)
        {
            bool isActive = collider == active;
            SetColliderDisabled(collider, !isActive);
            if (manageVisibility)
            {
                collider.Visible = isActive;
            }
        }
    }

    public Vector2 GetLocalCenter(FacingDirection facing) => RequireCollider(facing) switch
    {
        CollisionShape2D shape => shape.Position,
        CollisionPolygon2D polygon => ComputePolygonBounds(polygon).GetCenter(),
        _ => throw new InvalidOperationException($"Unsupported collider type on Hurtbox '{Name}'."),
    };

    public Rect2 GetLocalBounds(FacingDirection facing)
    {
        switch (RequireCollider(facing))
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
            case CollisionPolygon2D polygon:
                return ComputePolygonBounds(polygon);
            default:
                throw new InvalidOperationException($"Unsupported collider type on Hurtbox '{Name}'.");
        }
    }

    public Vector2 ToGlobal(Vector2 localPoint) => OwnerNode?.ToGlobal(localPoint) ?? localPoint;

    public bool TryMeasureLocalSupportExtent(FacingDirection facing, Vector2 localOrigin, Vector2 unitDir, out float extent) =>
        TryMeasureColliderSupport(
            ResolveCollider(facing),
            localOrigin,
            unitDir,
            useGlobalTransform: false,
            ignoreDisabled: true,
            out extent);

    public bool TryMeasureWorldSupportExtent(Vector2 worldOrigin, Vector2 unitDir, out float extent) =>
        TryMeasureColliderSupport(
            ResolveCollider(_activeFacing),
            worldOrigin,
            unitDir,
            useGlobalTransform: true,
            ignoreDisabled: false,
            out extent);

    private Node2D? ResolveCollider(FacingDirection facing)
    {
        Node2D? directional = facing switch
        {
            FacingDirection.Down => DownCollider,
            FacingDirection.Left => LeftCollider,
            FacingDirection.Right => RightCollider,
            FacingDirection.Up => UpCollider,
            _ => null,
        };

        return directional ?? DefaultCollider;
    }

    private Node2D RequireCollider(FacingDirection facing)
    {
        Node2D? collider = ResolveCollider(facing);
        if (!IsValidCollider(collider))
        {
            throw new InvalidOperationException(
                $"Hurtbox '{Name}' on '{OwnerNode?.Name ?? "unknown"}' has no valid collider configured for facing '{facing}'.");
        }

        return collider!;
    }

    private static bool IsValidCollider(Node2D? collider) => collider switch
    {
        CollisionShape2D { Shape: not null } => true,
        CollisionPolygon2D { Polygon.Length: >= 3 } => true,
        _ => false,
    };

    private List<Node2D> CollectManagedColliders()
    {
        var colliders = new List<Node2D>(5);
        AddUniqueCollider(colliders, DefaultCollider);
        AddUniqueCollider(colliders, DownCollider);
        AddUniqueCollider(colliders, LeftCollider);
        AddUniqueCollider(colliders, RightCollider);
        AddUniqueCollider(colliders, UpCollider);
        return colliders;
    }

    private static void AddUniqueCollider(List<Node2D> colliders, Node2D? candidate)
    {
        if (candidate is not null && !colliders.Contains(candidate))
        {
            colliders.Add(candidate);
        }
    }

    private static void SetColliderDisabled(Node2D collider, bool disabled)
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

    private static Rect2 ComputePolygonBounds(CollisionPolygon2D polygon)
    {
        Vector2 first = polygon.Transform * polygon.Polygon[0];
        Vector2 min = first;
        Vector2 max = first;
        for (int i = 1; i < polygon.Polygon.Length; i++)
        {
            Vector2 vertex = polygon.Transform * polygon.Polygon[i];
            min = new Vector2(Mathf.Min(min.X, vertex.X), Mathf.Min(min.Y, vertex.Y));
            max = new Vector2(Mathf.Max(max.X, vertex.X), Mathf.Max(max.Y, vertex.Y));
        }

        return new Rect2(min, max - min);
    }

    private static bool TryMeasureColliderSupport(
        Node2D? collider,
        Vector2 referenceOrigin,
        Vector2 unitDir,
        bool useGlobalTransform,
        bool ignoreDisabled,
        out float extent)
    {
        if (collider is CollisionShape2D { Shape: { } shape } shapeNode && (ignoreDisabled || !shapeNode.Disabled))
        {
            Transform2D xform = useGlobalTransform ? shapeNode.GlobalTransform : shapeNode.Transform;
            float centerProjection = (xform.Origin - referenceOrigin).Dot(unitDir);
            if (ComputeShapeSupport(xform, shape, unitDir) is { } halfExtent)
            {
                extent = Mathf.Max(0.0f, centerProjection + halfExtent);
                return true;
            }
        }

        if (collider is CollisionPolygon2D { Polygon.Length: >= 3 } polygon && (ignoreDisabled || !polygon.Disabled))
        {
            Transform2D xform = useGlobalTransform ? polygon.GlobalTransform : polygon.Transform;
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
