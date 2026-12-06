using System.Collections.Generic;
using System.Linq;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Equipment;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Pawns;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Debug;

/// <summary>
/// Draws the pawn's weapon geometry and briefly marks each resolved strike in world space.
/// </summary>
[Tool]
public partial class CombatGizmos : Node2D
{
    private const double StrikeFlashDuration = 0.25;

    [ExportGroup("Debug Gizmos")]
    [Export]
    public bool ShowCombatGizmos { get; set; } = true;

    [Export]
    public bool ShowAllDirectionsInEditor { get; set; }

    [Export]
    public bool ShowGizmosInGame { get; set; }

    private readonly record struct ActiveFlash(
        int AttackId,
        Vector2 WorldStart,
        Vector2 WorldEnd,
        float Radius,
        EffectGizmoPalette Palette,
        bool MergesAcrossTicks,
        double RemainingTime);

    private Pawn _pawn = null!;
    private readonly List<ActiveFlash> _activeFlashes = [];

    private readonly record struct GizmoWeaponView(
        float EngagementRange,
        IReadOnlyList<AttackMove> PrimaryMoves,
        IReadOnlyList<AttackMove> SecondaryMoves,
        ProjectileEmitterSpec? ProjectileEmitter);

    public override void _EnterTree()
    {
        _pawn = GetParent<Pawn>();
        _pawn.EffectTriggered += OnEffectTriggered;
    }

    public override void _ExitTree()
    {
        _pawn.EffectTriggered -= OnEffectTriggered;
        _activeFlashes.Clear();
    }

    private void OnEffectTriggered(AttackEffectNotification notification)
    {
        if (!ShouldDrawCombatGizmos()
            || AttackEffectHandlers.BuildRuntimeFlash(_pawn, notification) is not { } flash)
        {
            return;
        }

        if (flash.MergesAcrossTicks && flash.AttackId != 0)
        {
            for (int i = _activeFlashes.Count - 1; i >= 0; i--)
            {
                ActiveFlash existing = _activeFlashes[i];
                if (existing.MergesAcrossTicks
                    && existing.AttackId == flash.AttackId
                    && existing.Palette == flash.Palette)
                {
                    _activeFlashes[i] = existing with
                    {
                        WorldEnd = flash.WorldEnd,
                        Radius = flash.Radius,
                        RemainingTime = StrikeFlashDuration,
                    };
                    QueueRedraw();
                    return;
                }
            }
        }

        _activeFlashes.Add(new ActiveFlash(
            flash.AttackId,
            flash.WorldStart,
            flash.WorldEnd,
            flash.Radius,
            flash.Palette,
            flash.MergesAcrossTicks,
            StrikeFlashDuration));
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        for (int i = _activeFlashes.Count - 1; i >= 0; i--)
        {
            double remaining = _activeFlashes[i].RemainingTime - delta;
            if (remaining <= 0.0)
            {
                _activeFlashes.RemoveAt(i);
            }
            else
            {
                _activeFlashes[i] = _activeFlashes[i] with { RemainingTime = remaining };
            }
        }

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
            ? FindChildHurtbox()
            : _pawn.Hurtbox;
        if (hurtbox is null)
        {
            return;
        }

        GizmoWeaponView? weapon = ResolveWeaponView();
        if (Engine.IsEditorHint())
        {
            FacingDirection editorFacing = _pawn.GetNodeOrNull<PawnPreview>(nameof(PawnPreview))?.Facing ?? PawnState.DefaultFacing;
            if (hurtbox.HasGeometry(editorFacing))
            {
                Vector2 localCenter = hurtbox.GetLocalCenter(editorFacing);
                Color centerColor = new(0.8f, 0.8f, 0.8f, 0.7f);
                DrawLine(localCenter + Vector2.Left * 2.0f, localCenter + Vector2.Right * 2.0f, centerColor, 1.0f);
                DrawLine(localCenter + Vector2.Up * 2.0f, localCenter + Vector2.Down * 2.0f, centerColor, 1.0f);
            }

            if (ShowAllDirectionsInEditor)
            {
                foreach (FacingDirection dir in Enum.GetValues<FacingDirection>())
                {
                    if (dir != editorFacing)
                    {
                        DrawDirectionGizmos(hurtbox, dir, weapon, emphasis: 0.50f, drawBodyCenterMoves: false);
                    }
                }
            }

            DrawDirectionGizmos(hurtbox, editorFacing, weapon, emphasis: 1.0f, drawBodyCenterMoves: true);
            return;
        }

        DrawDirectionGizmos(hurtbox, _pawn.Facing, weapon, emphasis: 1.0f, drawBodyCenterMoves: true);

        foreach (ActiveFlash flash in _activeFlashes)
        {
            float alpha = (float)(flash.RemainingTime / StrikeFlashDuration);
            (Color flashFill, Color flashOutline) = flash.Palette == EffectGizmoPalette.DerivedEffect
                ? (new Color(0.70f, 0.42f, 1.0f, 0.28f * alpha), new Color(0.78f, 0.55f, 1.0f, 0.95f * alpha))
                : (new Color(1.0f, 0.92f, 0.25f, 0.28f * alpha), new Color(1.0f, 0.95f, 0.35f, 0.95f * alpha));
            DrawSweptDisk(
                ToLocal(flash.WorldStart),
                ToLocal(flash.WorldEnd),
                flash.Radius,
                flashFill,
                flashOutline,
                outlineWidth: 1.5f);
        }
    }

    private bool ShouldDrawCombatGizmos() => Engine.IsEditorHint()
        ? ShowCombatGizmos
        : ShowGizmosInGame || (GetTree()?.DebugCollisionsHint ?? false);

    private GizmoWeaponView? ResolveWeaponView()
    {
        if (Engine.IsEditorHint())
        {
            WeaponLoadout initial = _pawn.GetChildren().OfType<EquipmentManager>().FirstOrDefault()?.TryResolveInitialLoadout()
                ?? WeaponLoadout.Empty;
            if (initial.IsEmpty || !initial.Weapon.CanAttack)
            {
                return null;
            }

            return new GizmoWeaponView(
                initial.Weapon.EngagementRange,
                initial.Weapon.GetPrimaryMoves(),
                initial.Weapon.GetSecondaryMoves(),
                initial.ProjectileEmitter);
        }

        Weapon equipped = _pawn.EquippedWeapon;
        return new GizmoWeaponView(
            equipped.EngagementRange,
            equipped.GetPrimaryMoves(),
            equipped.GetSecondaryMoves(),
            _pawn.Equipment.ActiveLoadout.ProjectileEmitter);
    }

    private void DrawDirectionGizmos(
        IHurtbox hurtbox, FacingDirection facing, GizmoWeaponView? weapon, float emphasis, bool drawBodyCenterMoves)
    {
        if (!hurtbox.HasGeometry(facing) || weapon is not { } view)
        {
            return;
        }

        Vector2 localCenter = hurtbox.GetLocalCenter(facing);
        Vector2 frontSurface = SurfaceTrace.FindLocalFrontSurface(hurtbox, facing);
        System.Numerics.Vector2 facingUnit = facing.ToUnitVector();
        Vector2 facingVec = new(facingUnit.X, facingUnit.Y);

        DrawEngagementGizmo(frontSurface, facingVec, view.EngagementRange, emphasis);

        DrawMoveSetGizmos(
            hurtbox,
            facing,
            view.PrimaryMoves,
            localCenter,
            frontSurface,
            facingVec,
            new Color(1.0f, 0.35f, 0.2f, 0.9f * emphasis),
            new Color(1.0f, 0.35f, 0.2f, 0.16f * emphasis),
            emphasis,
            drawBodyCenterMoves);
        DrawMoveSetGizmos(
            hurtbox,
            facing,
            view.SecondaryMoves,
            localCenter,
            frontSurface,
            facingVec,
            new Color(0.25f, 0.85f, 1.0f, 0.85f * emphasis),
            new Color(0.25f, 0.85f, 1.0f, 0.12f * emphasis),
            emphasis,
            drawBodyCenterMoves);

        if (view.ProjectileEmitter is { } emitter)
        {
            Vector2 muzzle = ProjectileLauncher.GetPreviewOffset(emitter, localCenter, facing);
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
        IHurtbox hurtbox,
        FacingDirection facing,
        IReadOnlyList<AttackMove> moves,
        Vector2 localCenter,
        Vector2 frontSurface,
        Vector2 facingVec,
        Color outlineColor,
        Color fillColor,
        float emphasis,
        bool drawBodyCenterMoves)
    {
        Color derivedOutline = new(0.66f, 0.36f, 1.0f, 0.90f * emphasis);
        Color derivedFill = new(0.66f, 0.36f, 1.0f, 0.16f * emphasis);

        bool drewOriginMarker = false;
        foreach (AttackMove move in moves)
        {
            bool hasMotion = move.Motion.DriveSeconds > 0.0 && move.Motion.Distance != 0.0f;
            bool drewAreaEffect = false;

            foreach (AttackEffect effect in move.Effects)
            {
                if (AttackEffectHandlers.BuildPreviewGizmo(hurtbox, facing, effect, move.Motion) is not { } gizmo)
                {
                    continue;
                }

                if (gizmo.Origin == EffectOrigin.BodyCenter && !drawBodyCenterMoves)
                {
                    continue;
                }

                (Color effectOutline, Color effectFill) = gizmo.Palette == EffectGizmoPalette.DerivedEffect
                    ? (derivedOutline, derivedFill)
                    : (outlineColor, fillColor);

                drewAreaEffect = true;
                if (gizmo.Origin == EffectOrigin.FrontSurface && !drewOriginMarker)
                {
                    DrawCircle(frontSurface, 2.0f, new Color(1.0f, 1.0f, 1.0f, 0.95f * emphasis));
                    drewOriginMarker = true;
                }

                LocalEffectVolume volume = gizmo.Volume;
                if (hasMotion)
                {
                    DrawLine(volume.BaseOrigin, volume.MotionEndOrigin, new Color(0.95f, 0.45f, 0.95f, 0.85f * emphasis), 1.0f);
                    DrawCircle(volume.MotionEndOrigin, 1.5f, new Color(0.95f, 0.45f, 0.95f, 0.95f * emphasis));
                    if (volume.BaseOrigin.DistanceTo(volume.MotionEndOrigin) is float impactDist
                        && Mathf.Abs(Mathf.Abs(move.Motion.Distance) - impactDist) > 0.25f)
                    {
                        Vector2 fullEnd = volume.BaseOrigin + facingVec * move.Motion.Distance;
                        DrawLine(volume.MotionEndOrigin, fullEnd, new Color(0.95f, 0.45f, 0.95f, 0.40f * emphasis), 1.0f);
                    }
                }

                DrawSweptDisk(volume.StartCenter, volume.EndCenter, volume.Radius, effectFill, effectOutline);
            }

            if (!drewAreaEffect && hasMotion)
            {
                Vector2 motionEnd = localCenter + facingVec * move.Motion.Distance;
                DrawLine(localCenter, motionEnd, new Color(0.95f, 0.45f, 0.95f, 0.85f * emphasis), 1.0f);
                DrawCircle(motionEnd, 1.5f, new Color(0.95f, 0.45f, 0.95f, 0.9f * emphasis));
            }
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

    private IHurtbox? FindChildHurtbox()
    {
        int childCount = _pawn.GetChildCount();
        for (int i = 0; i < childCount; i++)
        {
            if (_pawn.GetChild(i) is IHurtbox hurtbox)
            {
                return hurtbox;
            }
        }

        return null;
    }
}
