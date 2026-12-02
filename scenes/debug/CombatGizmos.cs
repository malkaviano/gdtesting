using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;

namespace GdTesting.Scenes.Debug;

/// <summary>
/// Draws the pawn's weapon geometry and briefly marks each resolved strike in world space.
/// </summary>
[Tool]
public partial class CombatGizmos : Node2D
{
    private const double StrikeFlashDuration = 0.25;
    private Pawn _pawn = null!;
    private Vector2 _localBodyCenter;
    private double _activeStrikeFlashTime;
    private Vector2 _lastStrikeWorldCenter;
    private float _lastStrikeRadius;

    public override void _EnterTree()
    {
        _pawn = GetParent<Pawn>();
        _pawn.EffectTriggered += OnEffectTriggered;
    }

    public override void _ExitTree() => _pawn.EffectTriggered -= OnEffectTriggered;

    private void OnEffectTriggered(AttackEffect effect, FacingDirection facing, System.Numerics.Vector2? aimDirection)
    {
        if (effect is MeleeStrikeEffect strike && ShouldDrawCombatGizmos())
        {
            _lastStrikeWorldCenter = MeleeCombat.StrikeCenter(_pawn, strike, facing);
            _lastStrikeRadius = strike.Radius;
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

        _localBodyCenter = _pawn.LocalBodyCenter;
        WeaponProfile? profile = Engine.IsEditorHint() ? _pawn.InitialWeapon : _pawn.EquippedProfile ?? _pawn.InitialWeapon;
        if (Engine.IsEditorHint())
        {
            Color centerColor = new(0.8f, 0.8f, 0.8f, 0.7f);
            DrawLine(_localBodyCenter + Vector2.Left * 2.0f, _localBodyCenter + Vector2.Right * 2.0f, centerColor, 1.0f);
            DrawLine(_localBodyCenter + Vector2.Up * 2.0f, _localBodyCenter + Vector2.Down * 2.0f, centerColor, 1.0f);

            FacingDirection editorFacing = _pawn.GetNodeOrNull<PawnPreview>(nameof(PawnPreview))?.Facing ?? _pawn.InitialFacing;
            if (_pawn.ShowAllDirectionsInEditor)
            {
                foreach (FacingDirection dir in Enum.GetValues<FacingDirection>())
                {
                    if (dir != editorFacing)
                    {
                        DrawDirectionGizmos(dir, profile, emphasis: 0.50f, drawBodyCenterMoves: false);
                    }
                }
            }

            DrawDirectionGizmos(editorFacing, profile, emphasis: 1.0f, drawBodyCenterMoves: true);
            return;
        }

        DrawDirectionGizmos(_pawn.Facing, profile, emphasis: 1.0f, drawBodyCenterMoves: true);

        if (_activeStrikeFlashTime > 0.0)
        {
            float alpha = (float)(_activeStrikeFlashTime / StrikeFlashDuration);
            Vector2 localStrikeCenter = ToLocal(_lastStrikeWorldCenter);
            DrawCircle(localStrikeCenter, _lastStrikeRadius, new Color(1.0f, 0.92f, 0.25f, 0.28f * alpha));
            DrawArc(localStrikeCenter, _lastStrikeRadius, 0.0f, Mathf.Tau, 32, new Color(1.0f, 0.95f, 0.35f, 0.95f * alpha), 1.5f);
        }
    }

    private bool ShouldDrawCombatGizmos() => Engine.IsEditorHint()
        ? _pawn.ShowCombatGizmos
        : _pawn.ShowGizmosInGame || (GetTree()?.DebugCollisionsHint ?? false);

    private void DrawDirectionGizmos(FacingDirection facing, WeaponProfile? profile, float emphasis, bool drawBodyCenterMoves)
    {
        Vector2 frontSurface = SurfaceTrace.EstimateLocalFrontSurface(_pawn, _localBodyCenter, facing);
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
            frontSurface,
            facingVec,
            new Color(1.0f, 0.35f, 0.2f, 0.9f * emphasis),
            new Color(1.0f, 0.35f, 0.2f, 0.16f * emphasis),
            emphasis,
            drawBodyCenterMoves);
        DrawMoveSetGizmos(
            profile.SecondaryMoves,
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
                    Vector2 motionEnd = _localBodyCenter + facingVec * simMotion.Distance;
                    DrawLine(_localBodyCenter, motionEnd, new Color(0.95f, 0.45f, 0.95f, 0.85f * emphasis), 1.0f);
                    DrawCircle(motionEnd, 1.5f, new Color(0.95f, 0.45f, 0.95f, 0.9f * emphasis));
                }

                continue;
            }

            if (melee.Origin == MeleeOrigin.BodyCenter && !drawBodyCenterMoves)
            {
                continue;
            }

            Vector2 baseOrigin = melee.Origin == MeleeOrigin.FrontSurface ? frontSurface : _localBodyCenter;
            if (melee.Origin == MeleeOrigin.FrontSurface && !drewOriginMarker)
            {
                DrawCircle(frontSurface, 2.0f, new Color(1.0f, 1.0f, 1.0f, 0.95f * emphasis));
                drewOriginMarker = true;
            }

            float impactShift = simMotion.SampleDisplacement(melee.TriggerTimeSeconds);
            Vector2 impactOrigin = baseOrigin + facingVec * impactShift;
            if (hasMotion)
            {
                DrawLine(baseOrigin, impactOrigin, new Color(0.95f, 0.45f, 0.95f, 0.85f * emphasis), 1.0f);
                DrawCircle(impactOrigin, 1.5f, new Color(0.95f, 0.45f, 0.95f, 0.95f * emphasis));
                if (Mathf.Abs(simMotion.Distance - impactShift) > 0.25f)
                {
                    Vector2 fullEnd = baseOrigin + facingVec * simMotion.Distance;
                    DrawLine(impactOrigin, fullEnd, new Color(0.95f, 0.45f, 0.95f, 0.40f * emphasis), 1.0f);
                }
            }

            Vector2 hitCenter = impactOrigin + facingVec * melee.ForwardOffset;
            DrawCircle(hitCenter, melee.Radius, fillColor);
            DrawArc(hitCenter, melee.Radius, 0.0f, Mathf.Tau, 32, outlineColor, 1.0f);
        }
    }
}
