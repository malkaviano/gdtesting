using System.Collections.Generic;
using Godot;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;

namespace GdTesting.Scenes.Combat;

internal enum EffectGizmoPalette
{
    MoveSlot,
    DerivedEffect,
}

internal readonly record struct EffectPreviewGizmo(
    EffectOrigin Origin,
    LocalEffectVolume Volume,
    EffectGizmoPalette Palette);

internal readonly record struct EffectFlashGizmo(
    int AttackId,
    Vector2 WorldStart,
    Vector2 WorldEnd,
    float Radius,
    EffectGizmoPalette Palette,
    bool MergesAcrossTicks);

internal interface IAttackEffectHandler
{
    bool CanHandle(AttackEffect effect);
    bool? Resolve(Pawn wielder, AttackEffectNotification notification, ISet<IDamageable> hitTargets);
    EffectPreviewGizmo? BuildPreviewGizmo(IHurtbox hurtbox, FacingDirection facing, AttackEffect effect, AttackMotion motion);
    EffectFlashGizmo? BuildRuntimeFlash(Pawn wielder, AttackEffectNotification notification);
}

internal abstract class AttackEffectHandler<TEffect> : IAttackEffectHandler where TEffect : AttackEffect
{
    public bool CanHandle(AttackEffect effect) => effect is TEffect;

    public bool? Resolve(Pawn wielder, AttackEffectNotification notification, ISet<IDamageable> hitTargets) =>
        Resolve(wielder, (TEffect)notification.Effect, notification, hitTargets);

    public EffectPreviewGizmo? BuildPreviewGizmo(
        IHurtbox hurtbox, FacingDirection facing, AttackEffect effect, AttackMotion motion) =>
        BuildPreviewGizmo(hurtbox, facing, (TEffect)effect, motion);

    public EffectFlashGizmo? BuildRuntimeFlash(Pawn wielder, AttackEffectNotification notification) =>
        BuildRuntimeFlash(wielder, (TEffect)notification.Effect, notification);

    protected abstract bool? Resolve(
        Pawn wielder, TEffect effect, AttackEffectNotification notification, ISet<IDamageable> hitTargets);

    protected virtual EffectPreviewGizmo? BuildPreviewGizmo(
        IHurtbox hurtbox, FacingDirection facing, TEffect effect, AttackMotion motion) => null;

    protected virtual EffectFlashGizmo? BuildRuntimeFlash(
        Pawn wielder, TEffect effect, AttackEffectNotification notification) => null;
}

/// <summary>
/// Registry dispatching combat effect execution, preview gizmo geometry, and runtime flashes by effect type.
/// </summary>
internal static class AttackEffectHandlers
{
    private static readonly IAttackEffectHandler[] Registered =
    [
        new MeleeEffectHandler(),
        new ShockwaveEffectHandler(),
        new ProjectileEffectHandler(),
        new CastReleaseHandler(),
    ];

    public static bool? Resolve(Pawn wielder, AttackEffectNotification notification, ISet<IDamageable> hitTargets) =>
        FindHandler(notification.Effect).Resolve(wielder, notification, hitTargets);

    public static EffectPreviewGizmo? BuildPreviewGizmo(
        IHurtbox hurtbox, FacingDirection facing, AttackEffect effect, AttackMotion motion) =>
        FindHandler(effect).BuildPreviewGizmo(hurtbox, facing, effect, motion);

    public static EffectFlashGizmo? BuildRuntimeFlash(Pawn wielder, AttackEffectNotification notification) =>
        FindHandler(notification.Effect).BuildRuntimeFlash(wielder, notification);

    private static IAttackEffectHandler FindHandler(AttackEffect effect)
    {
        foreach (IAttackEffectHandler handler in Registered)
        {
            if (handler.CanHandle(effect))
            {
                return handler;
            }
        }

        throw new NotSupportedException($"No combat handler registered for effect type '{effect.GetType().Name}'.");
    }

    private sealed class MeleeEffectHandler : AttackEffectHandler<MeleeAttackEffect>
    {
        protected override bool? Resolve(
            Pawn wielder, MeleeAttackEffect effect, AttackEffectNotification notification, ISet<IDamageable> hitTargets)
        {
            (Vector2 startCenter, Vector2 endCenter) = MeleeCombat.ResolveSweepSegment(
                wielder,
                effect,
                notification.Facing,
                notification.StepTravel,
                notification.StartFraction,
                notification.EndFraction);
            return MeleeCombat.Strike(wielder, notification.Facing, effect, startCenter, endCenter, hitTargets);
        }

        protected override EffectPreviewGizmo? BuildPreviewGizmo(
            IHurtbox hurtbox, FacingDirection facing, MeleeAttackEffect effect, AttackMotion motion) =>
            new(
                effect.Origin,
                MeleeCombat.ComputeLocalSweep(hurtbox, facing, effect, motion),
                EffectGizmoPalette.MoveSlot);

        protected override EffectFlashGizmo? BuildRuntimeFlash(
            Pawn wielder, MeleeAttackEffect effect, AttackEffectNotification notification)
        {
            (Vector2 start, Vector2 end) = MeleeCombat.ResolveSweepSegment(
                wielder,
                effect,
                notification.Facing,
                notification.StepTravel,
                notification.StartFraction,
                notification.EndFraction);
            return new EffectFlashGizmo(
                notification.AttackId,
                start,
                end,
                effect.Radius,
                EffectGizmoPalette.MoveSlot,
                effect is IContinuousMeleeEffect);
        }
    }

    private sealed class ShockwaveEffectHandler : AttackEffectHandler<ShockwaveEffect>
    {
        protected override bool? Resolve(
            Pawn wielder, ShockwaveEffect effect, AttackEffectNotification notification, ISet<IDamageable> hitTargets)
        {
            Vector2 center = ShockwaveCombat.PulseCenter(wielder, effect, notification.Facing);
            return ShockwaveCombat.Pulse(wielder, notification.Facing, effect, center, hitTargets);
        }

        protected override EffectPreviewGizmo? BuildPreviewGizmo(
            IHurtbox hurtbox, FacingDirection facing, ShockwaveEffect effect, AttackMotion motion) =>
            new(
                effect.Origin,
                ShockwaveCombat.ComputeLocalPulse(hurtbox, facing, effect, motion),
                EffectGizmoPalette.DerivedEffect);

        protected override EffectFlashGizmo? BuildRuntimeFlash(
            Pawn wielder, ShockwaveEffect effect, AttackEffectNotification notification)
        {
            Vector2 center = ShockwaveCombat.PulseCenter(wielder, effect, notification.Facing);
            return new EffectFlashGizmo(
                notification.AttackId,
                center,
                center,
                effect.Radius,
                EffectGizmoPalette.DerivedEffect,
                MergesAcrossTicks: false);
        }
    }

    private sealed class CastReleaseHandler : AttackEffectHandler<CastReleaseEffect>
    {
        protected override bool? Resolve(Pawn wielder, CastReleaseEffect effect, AttackEffectNotification notification, ISet<IDamageable> hitTargets)
        {
            if (wielder.Equipment.ActiveLoadout.CastTipOffsets is not { } tipOffsets
                || wielder.GetChildren().OfType<SpellCaster>().FirstOrDefault() is not { } caster)
            {
                throw new InvalidOperationException($"Cast release on '{wielder.Name}' requires a staff weapon with tip offsets and a SpellCaster.");
            }
            caster.Release(wielder, tipOffsets, notification);
            return null;
        }
    }

    private sealed class ProjectileEffectHandler : AttackEffectHandler<ProjectileShotEffect>
    {
        protected override bool? Resolve(
            Pawn wielder, ProjectileShotEffect effect, AttackEffectNotification notification, ISet<IDamageable> hitTargets)
        {
            if (wielder.Equipment.ActiveLoadout.ProjectileEmitter is not { } emitter)
            {
                throw new InvalidOperationException(
                    $"Pawn '{wielder.Name}' fired a projectile without a configured {nameof(ProjectileEmitterSpec)} emitter.");
            }

            ProjectileLauncher.Fire(
                emitter, wielder, wielder.BodyCenter, notification.Facing, notification.AimDirection,
                effect.Projectile, PhysicsLayers.AttackMaskFor(wielder.Faction));
            return null;
        }
    }
}
