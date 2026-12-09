using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Simulation;

namespace GdTesting.Scenes.Enemies;

/// <summary>
/// Detect and pursue circles. Both areas ignore combat: layer 0 and not monitorable.
/// </summary>
[Tool, GlobalClass]
public partial class TargetSensors : Node2D, ITargetSensors
{
    public const float DefaultDetectRadius = 150f;
    public const float DefaultPursueRadius = 240f;
    public const string DetectAreaName = "DetectArea";
    public const string PursueAreaName = "PursueArea";

    private static readonly Color DetectFill = new(0.95f, 0.62f, 0.12f, 0.14f);
    private static readonly Color DetectOutline = new(0.95f, 0.62f, 0.12f, 0.95f);
    private static readonly Color PursueFill = new(0.22f, 0.48f, 0.95f, 0.08f);
    private static readonly Color PursueOutline = new(0.25f, 0.55f, 0.98f, 0.85f);

    private float _detectRadius = DefaultDetectRadius;
    private float _pursueRadius = DefaultPursueRadius;
    private CircleShape2D? _detectCircle;
    private CircleShape2D? _pursueCircle;

    [Export(PropertyHint.Range, "0,2000,1,or_greater,suffix:px")]
    public float DetectRadius
    {
        get => _detectRadius;
        set => SetRadius(ref _detectRadius, value);
    }

    [Export(PropertyHint.Range, "0,2000,1,or_greater,suffix:px")]
    public float PursueRadius
    {
        get => _pursueRadius;
        set => SetRadius(ref _pursueRadius, value);
    }

    public override void _Ready()
    {
        ApplyRadii();
        if (Engine.IsEditorHint())
        {
            QueueRedraw();
        }
    }

    public override string[] _GetConfigurationWarnings()
    {
        var warnings = new List<string>();
        WarnArea(warnings, DetectAreaName);
        WarnArea(warnings, PursueAreaName);
        if (_pursueRadius < _detectRadius)
        {
            warnings.Add("PursueRadius is smaller than DetectRadius.");
        }

        return [.. warnings];
    }

    public override void _Draw()
    {
        if (!Engine.IsEditorHint())
        {
            return;
        }

        DrawSensor(_pursueRadius, PursueFill, PursueOutline, pointCount: 96);
        DrawSensor(_detectRadius, DetectFill, DetectOutline, pointCount: 64);
    }

    public void ConfigureFor(Pawn pawn)
    {
        ArgumentNullException.ThrowIfNull(pawn);
        uint mask = PhysicsLayers.HostileBodyMaskFor(pawn.Faction);
        ConfigureArea(FindArea(DetectAreaName), mask);
        ConfigureArea(FindArea(PursueAreaName), mask);
    }

    public bool IsInPursueRange(Pawn target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!GodotObject.IsInstanceValid(target)
            || target.IsQueuedForDeletion()
            || FindArea(PursueAreaName) is not { } area)
        {
            return false;
        }

        return area.OverlapsBody(target);
    }

    public Pawn? FindNearestDetected(Pawn self)
    {
        ArgumentNullException.ThrowIfNull(self);
        if (FindArea(DetectAreaName) is not { } area)
        {
            return null;
        }

        Pawn? nearest = null;
        float nearestDistSq = float.MaxValue;
        foreach (Node2D body in area.GetOverlappingBodies())
        {
            if (body is not Pawn candidate || !IsSelectable(self, candidate))
            {
                continue;
            }

            float distSq = self.BodyCenter.DistanceSquaredTo(candidate.BodyCenter);
            if (distSq < nearestDistSq)
            {
                nearestDistSq = distSq;
                nearest = candidate;
            }
        }

        return nearest;
    }

    private void SetRadius(ref float field, float value)
    {
        float clamped = Mathf.Max(0f, value);
        if (Mathf.IsEqualApprox(field, clamped))
        {
            return;
        }

        field = clamped;
        ApplyRadii();
        if (Engine.IsEditorHint() && IsInsideTree())
        {
            QueueRedraw();
            UpdateConfigurationWarnings();
        }
    }

    private void ApplyRadii()
    {
        SyncShape(FindArea(DetectAreaName), _detectRadius, ref _detectCircle);
        SyncShape(FindArea(PursueAreaName), _pursueRadius, ref _pursueCircle);
    }

    private static void SyncShape(Area2D? area, float radius, ref CircleShape2D? runtimeCircle)
    {
        CollisionShape2D? collider = FindCollisionShape(area);
        if (collider is null)
        {
            return;
        }

        if (Engine.IsEditorHint())
        {
            if (collider.Shape is CircleShape2D circle && !Mathf.IsEqualApprox(circle.Radius, radius))
            {
                circle.Radius = radius;
            }

            return;
        }

        if (runtimeCircle is null || !GodotObject.IsInstanceValid(runtimeCircle))
        {
            runtimeCircle = new CircleShape2D { Radius = radius };
        }
        else if (!Mathf.IsEqualApprox(runtimeCircle.Radius, radius))
        {
            runtimeCircle.Radius = radius;
        }

        if (collider.Shape != runtimeCircle)
        {
            collider.Shape = runtimeCircle;
        }
    }

    private static void ConfigureArea(Area2D? area, uint mask)
    {
        if (area is null)
        {
            return;
        }

        area.InputPickable = false;
        area.CollisionLayer = 0;
        area.CollisionMask = mask;
        area.Monitorable = false;
        area.Monitoring = true;
    }

    private void WarnArea(List<string> warnings, string areaName)
    {
        if (FindArea(areaName) is not { } area)
        {
            warnings.Add($"TargetSensors requires a child Area2D named {areaName}.");
            return;
        }

        if (FindCollisionShape(area)?.Shape is not CircleShape2D)
        {
            warnings.Add($"{areaName} requires a CircleShape2D.");
        }
    }

    private void DrawSensor(float radius, Color fill, Color outline, int pointCount)
    {
        if (radius <= 0f)
        {
            return;
        }

        DrawCircle(Vector2.Zero, radius, fill);
        DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, pointCount, outline, 1.0f);
    }

    private Area2D? FindArea(string name) => GetNodeOrNull<Area2D>(name);

    private static CollisionShape2D? FindCollisionShape(Area2D? area)
    {
        if (area is null)
        {
            return null;
        }

        int childCount = area.GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            if (area.GetChild(i) is CollisionShape2D shape)
            {
                return shape;
            }
        }

        return null;
    }

    private static bool IsSelectable(Pawn self, Pawn candidate) =>
        candidate != self
        && GodotObject.IsInstanceValid(candidate)
        && !candidate.IsQueuedForDeletion()
        && candidate.IsAlive
        && self.Faction.IsHostileTo(candidate.Faction);
}
