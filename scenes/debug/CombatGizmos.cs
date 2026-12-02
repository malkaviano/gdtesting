using System.Linq;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;

namespace GdTesting.Scenes.Debug;

/// <summary>
/// Draws the pawn's weapon geometry and briefly marks each resolved strike in world space.
/// </summary>
[Tool]
public partial class CombatGizmos : Node2D
{
    private const double StrikeFlashDuration = 0.25;
    private Pawn _pawn = null!;
    private double _activeStrikeFlashTime;
    private int _lastStrikeAttackId;
    private Vector2 _lastStrikeWorldStart;
    private Vector2 _lastStrikeWorldEnd;
    private float _lastStrikeRadius;

    public override void _EnterTree()
    {
        _pawn = GetParent<Pawn>();
        _pawn.EffectTriggered += OnEffectTriggered;
    }

    public override void _ExitTree() => _pawn.EffectTriggered -= OnEffectTriggered;

    private void OnEffectTriggered(AttackEffectNotification notification)
    {
        if (notification.Effect is MeleeStrikeEffect strike && ShouldDrawCombatGizmos())
        {
            (Vector2 start, Vector2 end) = MeleeCombat.ResolveSweepSegment(
                _pawn,
                strike,
                notification.Facing,
                notification.StepTravel,
                notification.StartFraction,
                notification.EndFraction);

            if (notification.AttackId != 0 && notification.AttackId == _lastStrikeAttackId && _activeStrikeFlashTime > 0.0)
            {
                _lastStrikeWorldEnd = end;
            }
            else
            {
                _lastStrikeAttackId = notification.AttackId;
                _lastStrikeWorldStart = start;
                _lastStrikeWorldEnd = end;
                _lastStrikeRadius = strike.Radius;
            }

            _activeStrikeFlashTime = StrikeFlashDuration;
            QueueRedraw();
        }
    }

    public override void _Process(double delta)
    {
        _activeStrikeFlashTime = Math.Max(0.0, _activeStrikeFlashTime - delta);
        Visible = ShouldDrawCombatGizmos();
        if (Visible)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (!ShouldDrawCombatGizmos())
        {
            return;
        }

        IHurtbox? hurtbox = Engine.IsEditorHint()
            ? _pawn.GetChildren().OfType<IHurtbox>().FirstOrDefault()
            : _pawn.Hurtbox;
        if (hurtbox is null)
        {
            return;
        }

        WeaponProfile? profile = Engine.IsEditorHint() ? _pawn.InitialWeapon : _pawn.EquippedProfile ?? _pawn.InitialWeapon;
        if (Engine.IsEditorHint())
        {
            FacingDirection editorFacing = _pawn.GetNodeOrNull<PawnPreview>(nameof(PawnPreview))?.Facing ?? PawnState.DefaultFacing;
            if (hurtbox is not Hurtbox editorHurtbox || editorHurtbox.HasCollider(editorFacing))
            {
                Vector2 localCenter = hurtbox.LocalCenter;
                Color centerColor = new(0.8f, 0.8f, 0.8f, 0.7f);
                DrawLine(localCenter + Vector2.Left * 2.0f, localCenter + Vector2.Right * 2.0f, centerColor, 1.0f);
                DrawLine(localCenter + Vector2.Up * 2.0f, localCenter + Vector2.Down * 2.0f, centerColor, 1.0f);
            }

            if (_pawn.ShowAllDirectionsInEditor)
            {
                foreach (FacingDirection dir in Enum.GetValues<FacingDirection>())
                {
                    if (dir != editorFacing)
                    {
                        DrawDirectionGizmos(hurtbox, dir, profile, emphasis: 0.50f, drawBodyCenterMoves: false);
                    }
                }
            }

            DrawDirectionGizmos(hurtbox, editorFacing, profile, emphasis: 1.0f, drawBodyCenterMoves: true);
            return;
        }

        DrawDirectionGizmos(hurtbox, _pawn.Facing, profile, emphasis: 1.0f, drawBodyCenterMoves: true);

        if (_activeStrikeFlashTime > 0.0)
        {
            float alpha = (float)(_activeStrikeFlashTime / StrikeFlashDuration);
            DrawSweptDisk(
                ToLocal(_lastStrikeWorldStart),
                ToLocal(_lastStrikeWorldEnd),
                _lastStrikeRadius,
                new Color(1.0f, 0.92f, 0.25f, 0.28f * alpha),
                new Color(1.0f, 0.95f, 0.35f, 0.95f * alpha),
                outlineWidth: 1.5f);
        }
    }

    private bool ShouldDrawCombatGizmos() => Engine.IsEditorHint()
        ? _pawn.ShowCombatGizmos
        : _pawn.ShowGizmosInGame || (GetTree()?.DebugCollisionsHint ?? false);

    private void DrawDirectionGizmos(IHurtbox hurtbox, FacingDirection facing, WeaponProfile? profile, float emphasis, bool drawBodyCenterMoves)
    {
        if (hurtbox is Hurtbox concrete && !concrete.HasCollider(facing))
        {
            return;
        }

        Vector2 localCenter = hurtbox.GetLocalCenter(facing);
        Vector2 frontSurface = SurfaceTrace.EstimateLocalFrontSurface(hurtbox, facing);
        System.Numerics.Vector2 facingUnit = facing.ToUnitVector();
        Vector2 facingVec = new(facingUnit.X, facingUnit.Y);

        if (profile is null)
        {
            return;
        }

        float engagementRange = Engine.IsEditorHint() ? profile.EngagementRange : _pawn.EquippedWeapon.EngagementRange;
        DrawEngagementGizmo(frontSurface, facingVec, engagementRange, emphasis);

        DrawMoveSetGizmos(
            profile.PrimaryMoves,
            localCenter,
            frontSurface,
            facingVec,
            new Color(1.0f, 0.35f, 0.2f, 0.9f * emphasis),
            new Color(1.0f, 0.35f, 0.2f, 0.16f * emphasis),
            emphasis,
            drawBodyCenterMoves);
        DrawMoveSetGizmos(
            profile.SecondaryMoves,
            localCenter,
            frontSurface,
            facingVec,
            new Color(0.25f, 0.85f, 1.0f, 0.85f * emphasis),
            new Color(0.25f, 0.85f, 1.0f, 0.12f * emphasis),
            emphasis,
            drawBodyCenterMoves);

        if (profile.ProjectileEmitter is not null)
        {
            Vector2 muzzle = profile.GetMuzzleOffset(facing);
            Color muzzleColor = new(0.35f, 0.95f, 0.45f, 0.95f * emphasis);
            DrawCircle(muzzle, 2.0f, muzzleColor);
            DrawLine(muzzle + Vector2.Left * 4.0f, muzzle + Vector2.Right * 4.0f, muzzleColor, 1.0f);
            DrawLine(muzzle + Vector2.Up * 4.0f, muzzle + Vector2.Down * 4.0f, muzzleColor, 1.0f);
        }
    }

    private void DrawEngagementGizmo(Vector2 frontSurface, Vector2 facingVec, float range, float emphasis)
    {
        if (range <= 0.0f)
        {
            return;
        }

        Color engagementColor = new(1.0f, 0.85f, 0.2f, 0.85f * emphasis);
        Vector2 tip = frontSurface + facingVec * range;
        Vector2 perp = new(-facingVec.Y, facingVec.X);
        DrawLine(frontSurface, tip, engagementColor, 1.0f);
        DrawLine(tip - perp * 3.0f, tip + perp * 3.0f, engagementColor, 1.0f);
    }

    private void DrawMoveSetGizmos(
        AttackMoveProfile[] moves,
        Vector2 localCenter,
        Vector2 frontSurface,
        Vector2 facingVec,
        Color outlineColor,
        Color fillColor,
        float emphasis,
        bool drawBodyCenterMoves)
    {
        bool drewOriginMarker = false;
        foreach (AttackMoveProfile move in moves)
        {
            if (move is null)
            {
                continue;
            }

            AttackMotion simMotion = move.Motion?.ToAttackMotion() ?? AttackMotion.None;
            bool hasMotion = simMotion.DriveSeconds > 0.0 && simMotion.Distance != 0.0f;

            if (move.Effect is not MeleeStrikeProfile melee)
            {
                if (hasMotion)
                {
                    Vector2 motionEnd = localCenter + facingVec * simMotion.Distance;
                    DrawLine(localCenter, motionEnd, new Color(0.95f, 0.45f, 0.95f, 0.85f * emphasis), 1.0f);
                    DrawCircle(motionEnd, 1.5f, new Color(0.95f, 0.45f, 0.95f, 0.9f * emphasis));
                }

                continue;
            }

            if (melee.Origin == MeleeOrigin.BodyCenter && !drawBodyCenterMoves)
            {
                continue;
            }

            Vector2 baseOrigin = melee.Origin == MeleeOrigin.FrontSurface ? frontSurface : localCenter;
            if (melee.Origin == MeleeOrigin.FrontSurface && !drewOriginMarker)
            {
                DrawCircle(frontSurface, 2.0f, new Color(1.0f, 1.0f, 1.0f, 0.95f * emphasis));
                drewOriginMarker = true;
            }

            float startShift = simMotion.SampleDisplacement(melee.TriggerTimeSeconds);
            float endShift = melee.ActiveDurationSeconds > 0.0
                ? simMotion.SampleDisplacement(melee.TriggerTimeSeconds + melee.ActiveDurationSeconds)
                : startShift;
            Vector2 impactOrigin = baseOrigin + facingVec * endShift;
            if (hasMotion)
            {
                DrawLine(baseOrigin, impactOrigin, new Color(0.95f, 0.45f, 0.95f, 0.85f * emphasis), 1.0f);
                DrawCircle(impactOrigin, 1.5f, new Color(0.95f, 0.45f, 0.95f, 0.95f * emphasis));
                if (Mathf.Abs(simMotion.Distance - endShift) > 0.25f)
                {
                    Vector2 fullEnd = baseOrigin + facingVec * simMotion.Distance;
                    DrawLine(impactOrigin, fullEnd, new Color(0.95f, 0.45f, 0.95f, 0.40f * emphasis), 1.0f);
                }
            }

            Vector2 startHitCenter = baseOrigin + facingVec * (startShift + melee.ForwardOffset);
            Vector2 endHitCenter = baseOrigin + facingVec * (endShift + melee.ForwardOffset);
            DrawSweptDisk(startHitCenter, endHitCenter, melee.Radius, fillColor, outlineColor);
        }
    }

    private void DrawSweptDisk(
        Vector2 start,
        Vector2 end,
        float radius,
        Color fillColor,
        Color outlineColor,
        float outlineWidth = 1.0f)
    {
        if (start.DistanceTo(end) <= 0.25f)
        {
            DrawCircle(end, radius, fillColor);
            DrawArc(end, radius, 0.0f, Mathf.Tau, 32, outlineColor, outlineWidth);
            return;
        }

        const int halfArcSteps = 16;
        float baseAngle = (end - start).Angle();
        var vertices = new Vector2[(halfArcSteps + 1) * 2 + 1];
        int index = 0;

        for (int i = 0; i <= halfArcSteps; i++)
        {
            float angle = baseAngle - Mathf.Pi * 0.5f + Mathf.Pi * ((float)i / halfArcSteps);
            vertices[index++] = end + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        for (int i = 0; i <= halfArcSteps; i++)
        {
            float angle = baseAngle + Mathf.Pi * 0.5f + Mathf.Pi * ((float)i / halfArcSteps);
            vertices[index++] = start + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        vertices[index] = vertices[0];
        DrawColoredPolygon(vertices[..^1], fillColor);
        DrawPolyline(vertices, outlineColor, outlineWidth);
    }
}
