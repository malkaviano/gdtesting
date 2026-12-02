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

            var authored = profile.CreateWeapon();
            AssertThat(authored.Kind).IsEqual(profile.Kind);

            if (profile.Kind == WeaponKind.Unarmed)
            {
                AssertObject(profile).IsInstanceOf<UnarmedWeaponProfile>();
                AssertObject(authored).IsInstanceOf<UnarmedWeapon>();
                AssertBool(authored.CanAttack).IsFalse();
                continue;
            }

            var armedProfile = profile as ArmedWeaponProfile;
            var configured = authored as ConfiguredWeapon;
            AssertObject(armedProfile).IsNotNull();
            AssertObject(configured).IsNotNull();
            AssertFloat((float)configured!.CooldownSeconds).IsEqualApprox((float)armedProfile!.CooldownSeconds, 0.0001f);
            AssertFloat(configured.EngagementRange).IsEqualApprox(armedProfile.EngagementRange, 0.0001f);

            IReadOnlyList<AttackMove> primaryMoves = configured.GetPrimaryMoves();
            IReadOnlyList<AttackMove> secondaryMoves = configured.GetSecondaryMoves();
            AssertBool(configured.CanAttack).IsTrue();
            AssertFloat((float)configured.CooldownSeconds).IsGreaterEqual(0.0f);
            AssertFloat(configured.EngagementRange).IsGreater(0.0f);
            AssertInt(armedProfile.PrimaryMoves.Length).IsGreaterEqual(1);
            AssertInt(primaryMoves.Count).IsEqual(armedProfile.PrimaryMoves.Length);
            AssertInt(secondaryMoves.Count).IsEqual(armedProfile.SecondaryMoves.Length);

            if (profile.Kind == WeaponKind.WerewolfClaws)
            {
                AssertInt(armedProfile.PrimaryMoves.Length).IsGreaterEqual(2);
            }

            if (profile.Kind is WeaponKind.Longsword1H or WeaponKind.Greatsword2H or WeaponKind.Crossbow)
            {
                AssertInt(armedProfile.SecondaryMoves.Length).IsGreaterEqual(1);
            }

            bool isRanged = profile.Kind is WeaponKind.Crossbow or WeaponKind.SpiderVenom;
            if (isRanged)
            {
                var ranged = armedProfile as RangedWeaponProfile;
                AssertObject(ranged).IsNotNull();
                AssertObject(ranged!.ProjectileEmitter).IsNotNull();
                AssertObject(ranged.ProjectileScene).IsNotNull();
                if (profile.Kind == WeaponKind.Crossbow)
                {
                    AssertObject(ranged.ProjectileEmitter).IsInstanceOf<CardinalMuzzleEmitter>();
                }
                else
                {
                    var radial = ranged.ProjectileEmitter as RadialProjectileEmitter;
                    AssertObject(radial).IsNotNull();
                    AssertFloat(radial!.SpawnDistance).IsEqualApprox(11.0f, 0.0001f);
                }

                var projectile = ranged.ProjectileScene!.Instantiate<Projectile>();
                runner.Scene().AddChild(projectile);
                AssertDirectionalAnimations(projectile.SpriteFrames, projectile.AnimationPrefix);
            }
            else
            {
                AssertObject(armedProfile).IsInstanceOf<MeleeWeaponProfile>();
            }

            for (int i = 0; i < armedProfile.PrimaryMoves.Length; i++)
            {
                AssertDirectionalAnimations(profile.Frames!, primaryMoves[i].AnimationPrefix);
                AssertMoveProfileValid(armedProfile.PrimaryMoves[i], primaryMoves[i], isRanged);
            }

            for (int i = 0; i < armedProfile.SecondaryMoves.Length; i++)
            {
                AssertDirectionalAnimations(profile.Frames!, secondaryMoves[i].AnimationPrefix);
                AssertMoveProfileValid(armedProfile.SecondaryMoves[i], secondaryMoves[i], isRanged);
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
        var editedProfile = new MeleeWeaponProfile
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

        // With extended authored melee range, zombie hits from 28 px away even without hold.
        zombie.Position = player.Position + Vector2.Right * 28;
        zombie.Simulation.SetFacing(FacingDirection.Left);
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
    public async Task LocalFrontSurfaceMatchesWorldSurfaceBoundsAndPhysicsCollider(string scenePath)
    {
        ISceneRunner runner = ISceneRunner.Load(scenePath, autoFree: true);
        await runner.AwaitIdleFrame();

        var pawn = (Pawn)runner.Scene();
        pawn.SetPhysicsProcess(false);
        PhysicsDirectSpaceState2D space = pawn.GetWorld2D().DirectSpaceState;

        foreach (FacingDirection facing in Enum.GetValues<FacingDirection>())
        {
            Vector2 localFront = SurfaceTrace.FindLocalFrontSurface(pawn.Hurtbox, facing);
            Vector2 worldFront = SurfaceTrace.FindFrontSurface(pawn.Hurtbox, facing);
            AssertBool(worldFront.IsEqualApprox(pawn.ToGlobal(localFront))).IsTrue();

            Rect2 bounds = pawn.Hurtbox.GetLocalBounds(facing);
            float expectedCoord = facing switch
            {
                FacingDirection.Left => bounds.Position.X,
                FacingDirection.Right => bounds.End.X,
                FacingDirection.Up => bounds.Position.Y,
                FacingDirection.Down => bounds.End.Y,
                _ => throw new ArgumentOutOfRangeException(nameof(facing), facing, null),
            };
            float actualCoord = facing is FacingDirection.Left or FacingDirection.Right ? localFront.X : localFront.Y;
            AssertFloat(actualCoord).IsEqualApprox(expectedCoord, 0.01f);

            System.Numerics.Vector2 dir = facing.ToUnitVector();
            var unit = new Vector2(dir.X, dir.Y);
            Vector2 center = pawn.Hurtbox.GetLocalCenter(facing);
            Vector2 worldCenter = pawn.ToGlobal(center);
            using var query = PhysicsRayQueryParameters2D.Create(worldCenter + unit * 256.0f, worldCenter, pawn.CollisionLayer);
            query.HitFromInside = true;
            var hit = space.IntersectRay(query);
            AssertBool(hit.TryGetValue(PhysicsHitKeys.Position, out Variant posVar)).IsTrue();
            float physicsExtent = (posVar.AsVector2() - worldCenter).Dot(unit);
            float analyticalExtent = (localFront - center).Dot(unit);
            AssertFloat(analyticalExtent).IsGreaterEqual(physicsExtent - 0.5f);
            if (pawn.Hurtbox is SimpleHurtbox)
            {
                AssertFloat(analyticalExtent).IsEqualApprox(physicsExtent, 1.5f);
            }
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

        Vector2 leftFront = pawn.ToLocal(SurfaceTrace.FindFrontSurface(pawn.Hurtbox, FacingDirection.Left));
        AssertFloat(leftFront.X).IsLessEqual(expectedMaxLocalX);
    }

    [TestCase]
    public async Task SwappingMeleeWeaponUpdatesMeleeControllerEngagementRange()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SkeletonArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var skeleton = world.GetNode<Pawn>(SceneNodeNames.Skeleton);

        // ~17 px surface gap (33 px center offset) is inside Greatsword2H (20 px) but outside ZombieBite (3 px).
        Vector2 startPos = player.Position + Vector2.Right * 33;
        skeleton.Position = startPos;
        skeleton.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.Greatsword2H]));

        await runner.AwaitMillis(350);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertFloat(skeleton.Position.X).IsEqualApprox(startPos.X, 1.0f);

        skeleton.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.Unarmed]));
        AssertBool(skeleton.TryTriggerAttack()).IsFalse();
        skeleton.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.Crossbow]));
        await runner.AwaitMillis(250);
        AssertBool(skeleton.IsAttacking).IsFalse();
    }

    [TestCase]
    public async Task SwappingRangedWeaponUpdatesRangedControllerEngagementRange()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SpiderArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var spider = world.GetNode<Pawn>(SceneNodeNames.Spider);

        // ~100 px gap is outside SpiderVenom (90 px) but inside Crossbow (110 px).
        Vector2 startPos = player.Position + Vector2.Right * 116;
        spider.Position = startPos;
        spider.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.Crossbow]));

        await runner.AwaitMillis(850);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertFloat(spider.Position.X).IsEqualApprox(startPos.X, 1.0f);

        spider.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.SkeletonAxe]));
        await runner.AwaitMillis(250);
        AssertBool(spider.IsAttacking).IsFalse();
    }

    [TestCase]
    public async Task RangedControllerHoldsFireWhenLineOfSightIsBlocked()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SpiderArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var spider = world.GetNode<Pawn>(SceneNodeNames.Spider);
        spider.Position = player.Position + Vector2.Right * 70;
        spider.EquipWeapon(spider.EquippedProfile!);

        var wall = new StaticBody2D
        {
            Position = (player.BodyCenter + spider.BodyCenter) * 0.5f,
            CollisionLayer = PhysicsLayers.Player | PhysicsLayers.Enemy,
        };
        wall.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(12, 80) } });
        world.AddChild(wall);

        await runner.AwaitMillis(550);
        AssertBool(spider.IsAttacking).IsFalse();
        AssertInt(world.GetChildren().OfType<Projectile>().Count()).IsEqual(0);
        AssertInt(player.Health).IsEqual(player.MaxHealth);

        wall.QueueFree();
        await runner.AwaitMillis(700);
        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
    }

    [TestCase]
    public async Task MeleeControllerAlignsDiagonallyToLandStrike()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.SkeletonArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var skeleton = world.GetNode<Pawn>(SceneNodeNames.Skeleton);

        skeleton.GlobalPosition += player.BodyCenter - skeleton.BodyCenter + new Vector2(23, 22);

        await runner.AwaitMillis(900);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
    }

    [TestCase]
    public void EmptyMeleeWeaponProfileFailsFastInsteadOfFallingBackToCatalog()
    {
        var profile = new MeleeWeaponProfile { Kind = WeaponKind.SkeletonAxe };
        AssertThrown(() => profile.CreateWeapon()).IsInstanceOf<InvalidOperationException>();
    }

    [TestCase]
    public void RangedWeaponProfileWithoutEmitterOrProjectileSceneFailsFast()
    {
        var missingEmitter = new RangedWeaponProfile
        {
            Kind = WeaponKind.Crossbow,
            PrimaryMoves =
            [
                new AttackMoveProfile
                {
                    DurationSeconds = 0.4,
                    Effect = new ProjectileShotProfile(),
                },
            ],
        };
        AssertThrown(() => missingEmitter.CreateWeapon()).IsInstanceOf<InvalidOperationException>();

        var missingScene = new RangedWeaponProfile
        {
            Kind = WeaponKind.Crossbow,
            PrimaryMoves = missingEmitter.PrimaryMoves,
            ProjectileEmitter = new CardinalMuzzleEmitter(),
        };
        AssertThrown(() => missingScene.CreateWeapon()).IsInstanceOf<InvalidOperationException>();
    }

    [TestCase]
    public void RadialEmitterSpawnsAtConfiguredDistanceAlongAimDirection()
    {
        var shooter = new Node2D();
        var bodyCenter = new Vector2(10.0f, -10.0f);
        var emitter = new RadialProjectileEmitter { SpawnDistance = 12.0f };
        var aim = new System.Numerics.Vector2(3.0f, 4.0f);

        (Vector2 spawnPos, System.Numerics.Vector2 dir) = emitter.ResolveLaunch(shooter, bodyCenter, FacingDirection.Right, aim);
        AssertBool(spawnPos.IsEqualApprox(bodyCenter + new Vector2(0.6f, 0.8f) * 12.0f)).IsTrue();
        AssertFloat(dir.X).IsEqualApprox(0.6f, 0.0001f);
        AssertFloat(dir.Y).IsEqualApprox(0.8f, 0.0001f);
        shooter.Free();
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
            var meleeProfile = authoredProfile.Effect as MeleeAttackEffectProfile;
            AssertObject(meleeProfile).IsNotNull();
            AssertFloat(meleeProfile!.Radius).IsGreater(0.0f);
            AssertInt(meleeProfile.Damage).IsGreater(0);
            AssertFloat((float)meleeProfile.TriggerTimeSeconds).IsLess((float)authoredProfile.DurationSeconds);
            if (meleeProfile is SweptMeleeProfile swept)
            {
                AssertFloat((float)swept.ActiveDurationSeconds).IsGreater(0.0f);
                AssertFloat((float)(swept.TriggerTimeSeconds + swept.ActiveDurationSeconds))
                    .IsLessEqual((float)authoredProfile.DurationSeconds + 0.0001f);
            }
            else if (meleeProfile is GrabMeleeProfile grab)
            {
                AssertFloat((float)grab.HoldDurationSeconds).IsGreater(0.0f);
            }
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

        if (expected.Effect is MeleeAttackEffect expectedMelee)
        {
            AssertObject(actual.Effect?.GetType()).IsEqual(expectedMelee.GetType());
            var actualMelee = (MeleeAttackEffect)actual.Effect!;
            AssertFloat((float)actualMelee.TriggerTimeSeconds).IsEqualApprox((float)expectedMelee.TriggerTimeSeconds, 0.0001f);
            AssertThat(actualMelee.Origin).IsEqual(expectedMelee.Origin);
            AssertFloat(actualMelee.ForwardOffset).IsEqualApprox(expectedMelee.ForwardOffset, 0.0001f);
            AssertFloat(actualMelee.Radius).IsEqualApprox(expectedMelee.Radius, 0.0001f);
            AssertInt(actualMelee.Damage).IsEqual(expectedMelee.Damage);
            AssertFloat(actualMelee.Knockback).IsEqualApprox(expectedMelee.Knockback, 0.0001f);

            if (expectedMelee is IContinuousMeleeEffect expectedContinuous)
            {
                var actualContinuous = (IContinuousMeleeEffect)actualMelee;
                AssertFloat((float)actualContinuous.ActiveDurationSeconds)
                    .IsEqualApprox((float)expectedContinuous.ActiveDurationSeconds, 0.0001f);
            }

            if (expectedMelee is IGrabMeleeEffect expectedGrab)
            {
                var actualGrab = (IGrabMeleeEffect)actualMelee;
                AssertFloat((float)actualGrab.HoldDurationSeconds)
                    .IsEqualApprox((float)expectedGrab.HoldDurationSeconds, 0.0001f);
                AssertBool(actualGrab.AbortOnMiss).IsEqual(expectedGrab.AbortOnMiss);
            }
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
