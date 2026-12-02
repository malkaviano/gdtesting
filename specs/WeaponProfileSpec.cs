using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Pawns;
using GdTesting.Scenes.Projectiles;
using GdTesting.Scenes.Weapons;
using GdTesting.Simulation;
using GdTesting.Simulation.Combat;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class WeaponProfileSpec
{
    private static readonly Dictionary<WeaponKind, string> AuthoredProfiles = new()
    {
        [WeaponKind.Unarmed] = "res://assets/weapons/unarmed.tres",
        [WeaponKind.Longsword1H] = "res://assets/weapons/longsword_1h.tres",
        [WeaponKind.Crossbow] = "res://assets/weapons/crossbow.tres",
        [WeaponKind.Greatsword2H] = "res://assets/weapons/greatsword_2h.tres",
        [WeaponKind.BearClaws] = "res://assets/weapons/bear_claws.tres",
        [WeaponKind.WolfBite] = "res://assets/weapons/wolf_bite.tres",
        [WeaponKind.SpiderVenom] = "res://assets/weapons/spider_venom.tres",
        [WeaponKind.ZombieBite] = "res://assets/weapons/zombie_bite.tres",
        [WeaponKind.SkeletonAxe] = "res://assets/weapons/skeleton_axe.tres",
        [WeaponKind.WerewolfClaws] = "res://assets/weapons/werewolf_claws.tres",
    };

    [TestCase]
    public async Task AllAuthoredWeaponProfilesLoadAndProduceValidConfiguredWeapons()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();

        foreach (var kind in Enum.GetValues<WeaponKind>())
        {
            var profile = ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[kind]);
            AssertObject(profile).IsNotNull();
            AssertThat(profile.Kind).IsEqual(kind);
            AssertObject(profile.Frames).IsNotNull();
            AssertDirectionalAnimations(profile.Frames!, AnimationNames.Idle);
            AssertDirectionalAnimations(profile.Frames!, AnimationNames.Walk);

            var authored = profile.CreateWeapon() as ConfiguredWeapon;
            AssertObject(authored).IsNotNull();
            AssertThat(authored!.Kind).IsEqual(profile.Kind);
            AssertFloat((float)authored.CooldownSeconds).IsEqualApprox((float)profile.CooldownSeconds, 0.0001f);
            AssertFloat(authored.EngagementRange).IsEqualApprox(profile.EngagementRange, 0.0001f);

            if (profile.Kind == WeaponKind.Unarmed)
            {
                AssertBool(authored.CanAttack).IsFalse();
                AssertInt(profile.PrimaryMoves.Length).IsEqual(0);
                AssertInt(profile.SecondaryMoves.Length).IsEqual(0);
                AssertObject(profile.ProjectileEmitter).IsNull();
                continue;
            }

            AssertBool(authored.CanAttack).IsTrue();
            AssertFloat((float)authored.CooldownSeconds).IsGreaterEqual(0.0f);
            AssertFloat(authored.EngagementRange).IsGreater(0.0f);
            AssertInt(profile.PrimaryMoves.Length).IsGreaterEqual(1);
            AssertInt(authored.PrimaryMoves.Count).IsEqual(profile.PrimaryMoves.Length);
            AssertInt(authored.SecondaryMoves.Count).IsEqual(profile.SecondaryMoves.Length);

            if (profile.Kind == WeaponKind.WerewolfClaws)
            {
                AssertInt(profile.PrimaryMoves.Length).IsGreaterEqual(2);
            }

            if (profile.Kind is WeaponKind.Longsword1H or WeaponKind.Greatsword2H or WeaponKind.Crossbow)
            {
                AssertInt(profile.SecondaryMoves.Length).IsGreaterEqual(1);
            }

            bool isRanged = profile.Kind is WeaponKind.Crossbow or WeaponKind.SpiderVenom;
            if (isRanged)
            {
                AssertObject(profile.ProjectileEmitter).IsNotNull();
                AssertObject(profile.ProjectileScene).IsNotNull();
                var projectile = profile.ProjectileScene!.Instantiate<Projectile>();
                runner.Scene().AddChild(projectile);
                AssertDirectionalAnimations(projectile.SpriteFrames, projectile.AnimationPrefix);
            }
            else
            {
                AssertObject(profile.ProjectileEmitter).IsNull();
            }

            for (int i = 0; i < profile.PrimaryMoves.Length; i++)
            {
                AssertDirectionalAnimations(profile.Frames!, authored.PrimaryMoves[i].AnimationPrefix);
                AssertMoveProfileValid(profile.PrimaryMoves[i], authored.PrimaryMoves[i], isRanged);
            }

            for (int i = 0; i < profile.SecondaryMoves.Length; i++)
            {
                AssertDirectionalAnimations(profile.Frames!, authored.SecondaryMoves[i].AnimationPrefix);
                AssertMoveProfileValid(profile.SecondaryMoves[i], authored.SecondaryMoves[i], isRanged);
            }
        }
    }

    [TestCase]
    public async Task EditingWeaponProfileValuesOverridesRuntimePawnCombatStats()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.ZombieArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var zombie = world.GetNode<Pawn>(SceneNodeNames.Zombie);

        WeaponProfile original = zombie.EquippedProfile!;
        var editedProfile = new WeaponProfile
        {
            Kind = original.Kind,
            Frames = original.Frames,
            CooldownSeconds = 0.25,
            PrimaryMoves =
            [
                new AttackMoveProfile
                {
                    AnimationPrefix = AnimationNames.Attack,
                    DurationSeconds = 0.60,
                    Effect = new MeleeStrikeProfile
                    {
                        TriggerTimeSeconds = 0.15,
                        ForwardOffset = 10.0f,
                        Radius = 18.0f,
                        Damage = 2,
                        HoldDurationSeconds = 0.0,
                    },
                },
            ],
        };

        zombie.EquipWeapon(editedProfile);

        AssertFloat((float)zombie.EquippedWeapon.CooldownSeconds).IsEqualApprox(0.25f, 0.0001f);
        var strike = (MeleeStrikeEffect)zombie.EquippedWeapon.PrimaryAttack!.Effect!;
        AssertFloat(strike.ForwardOffset).IsEqual(10.0f);
        AssertFloat(strike.Radius).IsEqual(18.0f);
        AssertInt(strike.Damage).IsEqual(2);
        AssertFloat((float)strike.HoldDurationSeconds).IsEqualApprox(0.0f, 0.0001f);

        // With extended authored melee range, zombie hits from 28 px away even without hold.
        zombie.Position = player.Position + Vector2.Right * 28;
        AssertBool(zombie.TryTriggerAttack()).IsTrue();
        await runner.AwaitMillis(250);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 2);
        AssertBool(player.IsHeld).IsFalse();
    }

    [TestCase(SpecScenes.Skeleton)]
    [TestCase(SpecScenes.BrownBear)]
    [TestCase(SpecScenes.Spider)]
    [TestCase(SpecScenes.Wolf)]
    [TestCase(SpecScenes.Werewolf)]
    public async Task EstimatedLocalFrontSurfaceMatchesPhysicsSurfaceTraceAcrossAllColliderTypes(string scenePath)
    {
        ISceneRunner runner = ISceneRunner.Load(scenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var pawn = (Pawn)runner.Scene();
        pawn.SetPhysicsProcess(false);
        Vector2 localCenter = pawn.ToLocal(pawn.BodyCenter);
        PhysicsDirectSpaceState2D space = pawn.GetWorld2D().DirectSpaceState;

        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            Vector2 physicsFront = SurfaceTrace.FindFrontSurface(space, pawn, pawn.BodyCenter, facing);
            Vector2 analyticalFront = pawn.ToGlobal(SurfaceTrace.EstimateLocalFrontSurface(pawn, localCenter, facing));
            AssertFloat(analyticalFront.DistanceTo(physicsFront)).IsLessEqual(1.5f);
        }
    }

    [TestCase(SpecScenes.Wolf, -20.0f)]
    [TestCase(SpecScenes.Werewolf, -18.0f)]
    public async Task FrontSurfaceTracksProtrudingPolygonFeaturesOnWolfAndWerewolf(string scenePath, float expectedMaxLocalX)
    {
        ISceneRunner runner = ISceneRunner.Load(scenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var pawn = (Pawn)runner.Scene();
        pawn.SetPhysicsProcess(false);
        PhysicsDirectSpaceState2D space = pawn.GetWorld2D().DirectSpaceState;

        Vector2 leftFront = pawn.ToLocal(SurfaceTrace.FindFrontSurface(space, pawn, pawn.BodyCenter, FacingDirection.Left));
        AssertFloat(leftFront.X).IsLessEqual(expectedMaxLocalX);
    }

    [TestCase]
    public async Task SwappingEnemyWeaponDynamicallyUpdatesAiEngagementRange()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SkeletonArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var skeleton = world.GetNode<Pawn>(SceneNodeNames.Skeleton);

        // 70 px offset (~54 px surface gap) is outside SkeletonAxe (12 px) but inside Crossbow (110 px).
        Vector2 startPos = player.Position + Vector2.Right * 70;
        skeleton.Position = startPos;
        skeleton.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.Crossbow]));

        await runner.AwaitMillis(650);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertFloat(skeleton.Position.X).IsEqualApprox(startPos.X, 1.0f);
    }

    [TestCase]
    public async Task RangedEnemyCanLandAMeleeStrikeAfterRearming()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SpiderArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var spider = world.GetNode<Pawn>(SceneNodeNames.Spider);
        spider.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.Unarmed]));
        AssertBool(spider.TryTriggerAttack()).IsFalse();

        spider.GlobalPosition += player.BodyCenter - spider.BodyCenter + new Vector2(23, 22);
        spider.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.SkeletonAxe]));

        await runner.AwaitMillis(900);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
    }

    private static void AssertDirectionalAnimations(SpriteFrames frames, string prefix)
    {
        foreach (var facing in Enum.GetValues<FacingDirection>())
        {
            string key = AnimationNames.ForDirection(prefix, facing);
            AssertBool(frames.HasAnimation(key))
                .OverrideFailureMessage($"Missing animation '{key}' in {frames.ResourcePath}.")
                .IsTrue();
        }
    }

    private static void AssertMoveProfileValid(AttackMoveProfile authoredProfile, AttackMove resolvedMove, bool expectProjectile)
    {
        AssertObject(authoredProfile).IsNotNull();
        AssertFloat((float)authoredProfile.DurationSeconds).IsGreater(0.0f);

        if (expectProjectile)
        {
            var shotProfile = authoredProfile.Effect as ProjectileShotProfile;
            AssertObject(shotProfile).IsNotNull();
            AssertFloat(shotProfile!.Speed).IsGreater(0.0f);
            AssertFloat((float)shotProfile.LifetimeSeconds).IsGreater(0.0f);
            AssertFloat((float)shotProfile.TriggerTimeSeconds).IsLess((float)authoredProfile.DurationSeconds);
        }
        else
        {
            var meleeProfile = authoredProfile.Effect as MeleeStrikeProfile;
            AssertObject(meleeProfile).IsNotNull();
            AssertFloat(meleeProfile!.Radius).IsGreater(0.0f);
            AssertInt(meleeProfile.Damage).IsGreater(0);
            AssertFloat((float)meleeProfile.TriggerTimeSeconds).IsLess((float)authoredProfile.DurationSeconds);
            AssertFloat((float)meleeProfile.ActiveDurationSeconds).IsGreaterEqual(0.0f);
            AssertFloat((float)(meleeProfile.TriggerTimeSeconds + meleeProfile.ActiveDurationSeconds))
                .IsLessEqual((float)authoredProfile.DurationSeconds + 0.0001f);
        }

        AssertMoveMatches(resolvedMove, authoredProfile.ToAttackMove());
    }

    private static void AssertMoveMatches(AttackMove? actual, AttackMove? expected)
    {
        if (expected is null)
        {
            AssertObject(actual).IsNull();
            return;
        }

        AssertObject(actual).IsNotNull();
        AssertString(actual!.AnimationPrefix).IsEqual(expected.AnimationPrefix);
        AssertFloat((float)actual.DurationSeconds).IsEqualApprox((float)expected.DurationSeconds, 0.0001f);
        AssertFloat((float)actual.Motion.WindupSeconds).IsEqualApprox((float)expected.Motion.WindupSeconds, 0.0001f);
        AssertFloat((float)actual.Motion.DriveSeconds).IsEqualApprox((float)expected.Motion.DriveSeconds, 0.0001f);
        AssertFloat(actual.Motion.Distance).IsEqualApprox(expected.Motion.Distance, 0.0001f);

        if (expected.Effect is MeleeStrikeEffect expectedMelee)
        {
            var actualMelee = (MeleeStrikeEffect)actual.Effect!;
            AssertFloat((float)actualMelee.TriggerTimeSeconds).IsEqualApprox((float)expectedMelee.TriggerTimeSeconds, 0.0001f);
            AssertFloat((float)actualMelee.ActiveDurationSeconds).IsEqualApprox((float)expectedMelee.ActiveDurationSeconds, 0.0001f);
            AssertThat(actualMelee.Origin).IsEqual(expectedMelee.Origin);
            AssertFloat(actualMelee.ForwardOffset).IsEqualApprox(expectedMelee.ForwardOffset, 0.0001f);
            AssertFloat(actualMelee.Radius).IsEqualApprox(expectedMelee.Radius, 0.0001f);
            AssertInt(actualMelee.Damage).IsEqual(expectedMelee.Damage);
            AssertFloat(actualMelee.Knockback).IsEqualApprox(expectedMelee.Knockback, 0.0001f);
            AssertFloat((float)actualMelee.HoldDurationSeconds).IsEqualApprox((float)expectedMelee.HoldDurationSeconds, 0.0001f);
        }
        else if (expected.Effect is ProjectileShotEffect expectedShot)
        {
            var actualShot = (ProjectileShotEffect)actual.Effect!;
            AssertFloat((float)actualShot.TriggerTimeSeconds).IsEqualApprox((float)expectedShot.TriggerTimeSeconds, 0.0001f);
            AssertFloat(actualShot.Projectile.Speed).IsEqualApprox(expectedShot.Projectile.Speed, 0.0001f);
            AssertFloat((float)actualShot.Projectile.LifetimeSeconds).IsEqualApprox((float)expectedShot.Projectile.LifetimeSeconds, 0.0001f);
            AssertInt(actualShot.Projectile.Damage).IsEqual(expectedShot.Projectile.Damage);
            AssertFloat(actualShot.Projectile.Knockback).IsEqualApprox(expectedShot.Projectile.Knockback, 0.0001f);
        }
        else
        {
            AssertObject(actual.Effect).IsNull();
        }
    }
}
