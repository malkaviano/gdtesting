using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Combat;
using GdTesting.Scenes.Equipment;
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
        [WeaponKind.MageStaff] = "res://assets/weapons/mage_staff.tres",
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
            else if (kind == WeaponKind.MageStaff)
            {
                AssertObject(armedProfile).IsInstanceOf<StaffWeaponProfile>();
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
                    Effects =
                    [
                        new MeleeStrikeProfile
                        {
                            TriggerTimeSeconds = 0.15,
                            ForwardOffset = 10.0f,
                            Radius = 18.0f,
                            Damage = 2,
                        },
                    ],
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
            pawn.Hurtbox.SetFacing(facing);
            // Allow the physics server to step with the newly selected shapes before casting.
            await pawn.ToSignal(pawn.GetTree(), SceneTree.SignalName.PhysicsFrame);
            await pawn.ToSignal(pawn.GetTree(), SceneTree.SignalName.PhysicsFrame);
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
            using var query = PhysicsRayQueryParameters2D.Create(worldCenter + unit * 256.0f, worldCenter, PhysicsLayers.EnemyHurtbox);
            query.CollideWithAreas = true;
            query.CollideWithBodies = false;
            query.HitFromInside = true;
            var hit = space.IntersectRay(query);
            AssertBool(hit.TryGetValue(PhysicsHitKeys.Position, out Variant posVar))
                .OverrideFailureMessage($"Ray missed the {facing} hurtbox in {scenePath}.")
                .IsTrue();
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
        skeleton.Equipment.AddChild(new WeaponSlot { SlotName = "off", DisplayName = "Off Hand", Position = WeaponPosition.OFF });
        skeleton.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.Greatsword2H]));

        await runner.AwaitMillis(350);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertFloat(skeleton.Position.X).IsEqualApprox(startPos.X, 1.0f);

        Vector2 engagedPlayerPos = player.Position;
        player.Position += Vector2.Left * 200;
        for (int i = 0; i < 60 && !skeleton.CanChangeWeapon; i++)
        {
            await runner.AwaitMillis(25);
        }

        AssertBool(skeleton.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.Unarmed]))).IsTrue();
        AssertBool(skeleton.TryTriggerAttack()).IsFalse();
        AssertBool(skeleton.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.Crossbow]))).IsTrue();
        player.Position = engagedPlayerPos;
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
        spider.Equipment.AddChild(new WeaponSlot { SlotName = "off", DisplayName = "Off Hand", Position = WeaponPosition.OFF });
        spider.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.Crossbow]));

        await runner.AwaitMillis(850);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertFloat(spider.Position.X).IsEqualApprox(startPos.X, 1.0f);

        Vector2 engagedPlayerPos = player.Position;
        player.Position += Vector2.Left * 300;
        for (int i = 0; i < 60 && !spider.CanChangeWeapon; i++)
        {
            await runner.AwaitMillis(25);
        }

        AssertBool(spider.EquipWeapon(ResourceLoader.Load<WeaponProfile>(AuthoredProfiles[WeaponKind.SkeletonAxe]))).IsTrue();
        player.Position = engagedPlayerPos;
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
            CollisionLayer = PhysicsLayers.Static,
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
                    Effects = [new ProjectileShotProfile()],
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

    [TestCase("axe", AnimationNames.OverheadSlam)]
    [TestCase("longsword", AnimationNames.Thrust)]
    [TestCase("mace", AnimationNames.OverheadSlam)]
    public async Task OneHandedWeaponsEquipWithEitherShield(string weapon, string secondaryAnimation)
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();
        var player = (Pawn)runner.Scene();
        var sprite = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        var baseProfile = ResourceLoader.Load<MeleeWeaponProfile>($"res://assets/weapons/{weapon}_1h.tres");
        var baseWeapon = baseProfile.CreateWeapon();

        foreach (string suffix in new[] { "", "_oak_shield", "_kite_shield" })
        {
            var profile = ResourceLoader.Load<MeleeWeaponProfile>($"res://assets/weapons/{weapon}_1h{suffix}.tres");
            player.EquipWeapon(profile);
            var equipped = player.Simulation.EquippedWeapon;
            AssertString(sprite.SpriteFrames.ResourcePath).IsEqual($"res://assets/sprites/character_1h_{weapon}{suffix}_frames.tres");
            AssertDirectionalAnimations(sprite.SpriteFrames, AnimationNames.Idle);
            AssertDirectionalAnimations(sprite.SpriteFrames, AnimationNames.Walk);
            AssertDirectionalAnimations(sprite.SpriteFrames, AnimationNames.Attack);
            AssertDirectionalAnimations(sprite.SpriteFrames, secondaryAnimation);
            AssertString(equipped.PrimaryAttack!.AnimationPrefix).IsEqual(AnimationNames.Attack);
            AssertString(equipped.SecondaryAttack!.AnimationPrefix).IsEqual(secondaryAnimation);
            AssertMoveMatches(equipped.PrimaryAttack, baseWeapon.PrimaryAttack);
            AssertMoveMatches(equipped.SecondaryAttack, baseWeapon.SecondaryAttack);
        }
    }

    [TestCase]
    public async Task AdditionalPlayerLoadoutProfilesValidateAndCreateConfiguredWeapons()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();

        var oakShield = ResourceLoader.Load<MeleeWeaponProfile>("res://assets/weapons/longsword_1h_oak_shield.tres");
        AssertObject(oakShield).IsNotNull();
        var shieldWeapon = (ConfiguredWeapon)oakShield.CreateWeapon();
        AssertDirectionalAnimations(oakShield.Frames!, AnimationNames.Attack);
        AssertDirectionalAnimations(oakShield.Frames!, AnimationNames.Thrust);
        AssertInt(shieldWeapon.GetSecondaryMoves().Count).IsEqual(1);

        var dualSwords = ResourceLoader.Load<MeleeWeaponProfile>("res://assets/weapons/longsword_1h_shortsword.tres");
        AssertObject(dualSwords).IsNotNull();
        var dualSwordsWeapon = (ConfiguredWeapon)dualSwords.CreateWeapon();
        AssertDirectionalAnimations(dualSwords.Frames!, AnimationNames.Attack);
        AssertDirectionalAnimations(dualSwords.Frames!, AnimationNames.PairedCut);
        AssertDirectionalAnimations(dualSwords.Frames!, AnimationNames.OffhandThrust);
        var pairedStrike = (MeleeStrikeEffect)dualSwordsWeapon.SecondaryAttack!.Effects.Single();
        AssertFloat(pairedStrike.ForwardOffset).IsEqual(7.0f);
        AssertFloat(pairedStrike.Radius).IsEqual(11.0f);
        AssertInt(pairedStrike.Damage).IsEqual(2);

        var swordDagger = ResourceLoader.Load<HybridWeaponProfile>("res://assets/weapons/longsword_1h_dagger.tres");
        AssertObject(swordDagger).IsNotNull();
        var swordDaggerWeapon = (ConfiguredWeapon)swordDagger.CreateWeapon();
        AssertDirectionalAnimations(swordDagger.Frames!, AnimationNames.Attack);
        AssertDirectionalAnimations(swordDagger.Frames!, AnimationNames.SwipeThrow);
        AssertDirectionalAnimations(swordDagger.Frames!, AnimationNames.OffhandThrust);
        AssertObject(swordDagger.ProjectileEmitter).IsInstanceOf<CardinalMuzzleEmitter>();
        AssertObject(swordDagger.ProjectileScene).IsNotNull();
        var thrown = swordDagger.ProjectileScene!.Instantiate<Projectile>();
        runner.Scene().AddChild(thrown);
        AssertDirectionalAnimations(thrown.SpriteFrames, thrown.AnimationPrefix);

        AttackMove swipeThrow = swordDaggerWeapon.SecondaryAttack!;
        AssertInt(swipeThrow.Effects.Count).IsEqual(2);
        AssertObject(swipeThrow.Effects[0]).IsInstanceOf<MeleeStrikeEffect>();
        AssertObject(swipeThrow.Effects[1]).IsInstanceOf<ProjectileShotEffect>();

        var maceProfile = ResourceLoader.Load<MeleeWeaponProfile>("res://assets/weapons/mace_1h.tres");
        AssertObject(maceProfile).IsNotNull();
        AssertObject(maceProfile.Frames).IsNotNull();
        AssertDirectionalAnimations(maceProfile.Frames!, AnimationNames.Idle);
        AssertDirectionalAnimations(maceProfile.Frames!, AnimationNames.Walk);
        AssertDirectionalAnimations(maceProfile.Frames!, AnimationNames.Attack);
        AssertDirectionalAnimations(maceProfile.Frames!, AnimationNames.OverheadSlam);
        AssertBool(maceProfile.Frames!.HasAnimation(AnimationNames.ForDirection(AnimationNames.Thrust, FacingDirection.Right))).IsFalse();
        var maceWeapon = (ConfiguredWeapon)maceProfile.CreateWeapon();
        var macePrimary = (MeleeStrikeEffect)maceWeapon.PrimaryAttack!.Effects.Single();
        AssertFloat(macePrimary.Knockback).IsEqual(6.0f);
        AssertString(maceWeapon.SecondaryAttack!.AnimationPrefix).IsEqual(AnimationNames.OverheadSlam);
        var maceSecondary = (MeleeStrikeEffect)maceWeapon.SecondaryAttack.Effects.Single();
        AssertInt(maceSecondary.Damage).IsEqual(2);
        AssertFloat(maceSecondary.Knockback).IsEqual(12.0f);

        var maceKiteProfile = ResourceLoader.Load<MeleeWeaponProfile>("res://assets/weapons/mace_1h_kite_shield.tres");
        AssertObject(maceKiteProfile).IsNotNull();
        AssertObject(maceKiteProfile.Frames).IsNotNull();
        AssertDirectionalAnimations(maceKiteProfile.Frames!, AnimationNames.Idle);
        AssertDirectionalAnimations(maceKiteProfile.Frames!, AnimationNames.Walk);
        AssertDirectionalAnimations(maceKiteProfile.Frames!, AnimationNames.Attack);
        AssertDirectionalAnimations(maceKiteProfile.Frames!, AnimationNames.OverheadSlam);
        AssertBool(maceKiteProfile.Frames!.HasAnimation(AnimationNames.ForDirection(AnimationNames.Thrust, FacingDirection.Right))).IsFalse();
        var maceKiteWeapon = (ConfiguredWeapon)maceKiteProfile.CreateWeapon();
        var maceKitePrimary = (MeleeStrikeEffect)maceKiteWeapon.PrimaryAttack!.Effects.Single();
        AssertFloat(maceKitePrimary.Knockback).IsEqual(6.0f);
        AssertString(maceKiteWeapon.SecondaryAttack!.AnimationPrefix).IsEqual(AnimationNames.OverheadSlam);
        var maceKiteSecondary = (MeleeStrikeEffect)maceKiteWeapon.SecondaryAttack.Effects.Single();
        AssertInt(maceKiteSecondary.Damage).IsEqual(2);
        AssertFloat(maceKiteSecondary.Knockback).IsEqual(12.0f);

        var warhammerProfile = ResourceLoader.Load<MeleeWeaponProfile>("res://assets/weapons/warhammer_2h.tres");
        AssertObject(warhammerProfile).IsNotNull();
        AssertObject(warhammerProfile.Frames).IsNotNull();
        AssertDirectionalAnimations(warhammerProfile.Frames!, AnimationNames.Idle);
        AssertDirectionalAnimations(warhammerProfile.Frames!, AnimationNames.Walk);
        AssertDirectionalAnimations(warhammerProfile.Frames!, AnimationNames.Attack);
        AssertDirectionalAnimations(warhammerProfile.Frames!, AnimationNames.GroundSlam);
        AssertBool(warhammerProfile.Frames!.HasAnimation(AnimationNames.ForDirection(AnimationNames.Whirlwind, FacingDirection.Right))).IsFalse();
        var warhammerWeapon = (ConfiguredWeapon)warhammerProfile.CreateWeapon();
        var warhammerPrimary = (MeleeStrikeEffect)warhammerWeapon.PrimaryAttack!.Effects.Single();
        AssertFloat(warhammerPrimary.Knockback).IsEqual(8.0f);
        AssertString(warhammerWeapon.SecondaryAttack!.AnimationPrefix).IsEqual(AnimationNames.GroundSlam);
        AssertInt(warhammerWeapon.SecondaryAttack.Effects.Count).IsEqual(2);
        var slamDirect = (MeleeStrikeEffect)warhammerWeapon.SecondaryAttack.Effects[0];
        var slamWave = (ShockwaveEffect)warhammerWeapon.SecondaryAttack.Effects[1];
        AssertInt(slamDirect.Damage).IsEqual(2);
        AssertFloat(slamDirect.Knockback).IsEqual(12.0f);
        AssertFloat(slamWave.Radius).IsEqual(24.0f);
        AssertInt(slamWave.Damage).IsEqual(1);
        AssertFloat(slamWave.Knockback).IsEqual(10.0f);

        var primaryWithShockwave = new MeleeWeaponProfile
        {
            Kind = WeaponKind.Longsword1H,
            Frames = maceProfile.Frames,
            PrimaryMoves =
            [
                new AttackMoveProfile
                {
                    DurationSeconds = 0.4,
                    Effects =
                    [
                        new MeleeStrikeProfile { TriggerTimeSeconds = 0.1 },
                        new ShockwaveProfile { TriggerTimeSeconds = 0.2, Radius = 20.0f, Knockback = 8.0f },
                    ],
                },
            ],
        };
        var primaryWaveWeapon = (ConfiguredWeapon)primaryWithShockwave.CreateWeapon();
        AssertObject(primaryWaveWeapon.PrimaryAttack!.Effects[1]).IsInstanceOf<ShockwaveEffect>();
    }

    [TestCase]
    public void HybridWeaponProfileValidatesEmitterAndMixedEffects()
    {
        var meleeMove = new AttackMoveProfile
        {
            DurationSeconds = 0.4,
            Effects = [new MeleeStrikeProfile { TriggerTimeSeconds = 0.1 }],
        };
        var shotMove = new AttackMoveProfile
        {
            DurationSeconds = 0.4,
            Effects = [new ProjectileShotProfile { TriggerTimeSeconds = 0.2 }],
        };

        var missingEmitter = new HybridWeaponProfile
        {
            Kind = WeaponKind.Longsword1H,
            PrimaryMoves = [meleeMove],
            SecondaryMoves = [shotMove],
        };
        AssertThrown(() => missingEmitter.CreateWeapon()).IsInstanceOf<InvalidOperationException>();

        var emitter = new CardinalMuzzleEmitter { ProjectileScene = ResourceLoader.Load<PackedScene>("res://scenes/projectiles/thrown_dagger.tscn") };
        var meleeOnly = new HybridWeaponProfile
        {
            Kind = WeaponKind.Longsword1H,
            PrimaryMoves = [meleeMove],
            ProjectileEmitter = emitter,
        };
        AssertThrown(() => meleeOnly.CreateWeapon()).IsInstanceOf<InvalidOperationException>();

        var rangedOnly = new HybridWeaponProfile
        {
            Kind = WeaponKind.Longsword1H,
            PrimaryMoves = [shotMove],
            ProjectileEmitter = emitter,
        };
        AssertThrown(() => rangedOnly.CreateWeapon()).IsInstanceOf<InvalidOperationException>();
    }

    [TestCase]
    public void MeleeWeaponProfileRejectsProjectileShotProfileViaSelfValidation()
    {
        var invalidProjectileOnMelee = new MeleeWeaponProfile
        {
            Kind = WeaponKind.Longsword1H,
            PrimaryMoves =
            [
                new AttackMoveProfile
                {
                    DurationSeconds = 0.4,
                    Effects = [new ProjectileShotProfile { TriggerTimeSeconds = 0.1 }],
                },
            ],
        };
        AssertThrown(() => invalidProjectileOnMelee.CreateWeapon()).IsInstanceOf<InvalidOperationException>();

        var lateTrigger = new MeleeWeaponProfile
        {
            Kind = WeaponKind.Longsword1H,
            PrimaryMoves =
            [
                new AttackMoveProfile
                {
                    DurationSeconds = 0.4,
                    Effects = [new MeleeStrikeProfile { TriggerTimeSeconds = 0.4, Radius = 12.0f }],
                },
            ],
        };
        AssertThrown(() => lateTrigger.CreateWeapon()).IsInstanceOf<InvalidOperationException>();

        var nonPositiveRadius = new MeleeWeaponProfile
        {
            Kind = WeaponKind.Longsword1H,
            PrimaryMoves =
            [
                new AttackMoveProfile
                {
                    DurationSeconds = 0.4,
                    Effects = [new ShockwaveProfile { TriggerTimeSeconds = 0.1, Radius = 0.0f }],
                },
            ],
        };
        AssertThrown(() => nonPositiveRadius.CreateWeapon()).IsInstanceOf<InvalidOperationException>();
    }

    [TestCase]
    public void RangedWeaponProfileAllowsDerivedShockwaveAndRejectsDirectMelee()
    {
        var emitter = new CardinalMuzzleEmitter { ProjectileScene = ResourceLoader.Load<PackedScene>("res://scenes/projectiles/crossbow_bolt.tscn") };

        var projectileWithShockwave = new RangedWeaponProfile
        {
            Kind = WeaponKind.Crossbow,
            ProjectileEmitter = emitter,
            PrimaryMoves =
            [
                new AttackMoveProfile
                {
                    DurationSeconds = 0.4,
                    Effects =
                    [
                        new ProjectileShotProfile { TriggerTimeSeconds = 0.1 },
                        new ShockwaveProfile { TriggerTimeSeconds = 0.1, Radius = 18.0f, Knockback = 8.0f },
                    ],
                },
            ],
        };
        var weapon = (ConfiguredWeapon)projectileWithShockwave.CreateWeapon();
        AssertInt(weapon.PrimaryAttack!.Effects.Count).IsEqual(2);
        AssertObject(weapon.PrimaryAttack.Effects[0]).IsInstanceOf<ProjectileShotEffect>();
        AssertObject(weapon.PrimaryAttack.Effects[1]).IsInstanceOf<ShockwaveEffect>();

        var rangedWithDirectMelee = new RangedWeaponProfile
        {
            Kind = WeaponKind.Crossbow,
            ProjectileEmitter = emitter,
            PrimaryMoves =
            [
                new AttackMoveProfile
                {
                    DurationSeconds = 0.4,
                    Effects =
                    [
                        new ProjectileShotProfile { TriggerTimeSeconds = 0.1 },
                        new MeleeStrikeProfile { TriggerTimeSeconds = 0.1 },
                    ],
                },
            ],
        };
        AssertThrown(() => rangedWithDirectMelee.CreateWeapon()).IsInstanceOf<InvalidOperationException>();

        var shockwaveOnlyOnRanged = new RangedWeaponProfile
        {
            Kind = WeaponKind.Crossbow,
            ProjectileEmitter = emitter,
            PrimaryMoves =
            [
                new AttackMoveProfile
                {
                    DurationSeconds = 0.4,
                    Effects = [new ShockwaveProfile { TriggerTimeSeconds = 0.1, Radius = 18.0f }],
                },
            ],
        };
        AssertThrown(() => shockwaveOnlyOnRanged.CreateWeapon()).IsInstanceOf<InvalidOperationException>();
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
        AssertInt(authoredProfile.Effects.Length).IsGreaterEqual(1);

        foreach (AttackEffectProfile authoredEffect in authoredProfile.Effects)
        {
            if (expectProjectile)
            {
                var shotProfile = authoredEffect as ProjectileShotProfile;
                AssertObject(shotProfile).IsNotNull();
                AssertFloat(shotProfile!.Speed).IsGreater(0.0f);
                AssertFloat((float)shotProfile.LifetimeSeconds).IsGreater(0.0f);
                AssertFloat((float)shotProfile.TriggerTimeSeconds).IsLess((float)authoredProfile.DurationSeconds);
            }
            else
            {
                AssertFloat((float)authoredEffect.TriggerTimeSeconds).IsLess((float)authoredProfile.DurationSeconds);
                if (authoredEffect is CastReleaseProfile cast)
                {
                    var release = (CastReleaseEffect)resolvedMove.Effect!;
                    AssertFloat((float)release.TriggerTimeSeconds).IsEqual((float)cast.TriggerTimeSeconds);
                    continue;
                }
                if (authoredEffect is ShockwaveProfile shockwaveProfile)
                {
                    AssertFloat(shockwaveProfile.Radius).IsGreater(0.0f);
                    AssertInt(shockwaveProfile.Damage).IsGreaterEqual(0);
                    continue;
                }

                var meleeProfile = authoredEffect as MeleeAttackEffectProfile;
                AssertObject(meleeProfile).IsNotNull();
                AssertFloat(meleeProfile!.Radius).IsGreater(0.0f);
                AssertInt(meleeProfile.Damage).IsGreater(0);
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
        AssertInt(actual.Effects.Count).IsEqual(expected.Effects.Count);

        for (int i = 0; i < expected.Effects.Count; i++)
        {
            AttackEffect expectedEffect = expected.Effects[i];
            AttackEffect actualEffect = actual.Effects[i];
            AssertObject(actualEffect.GetType()).IsEqual(expectedEffect.GetType());

            if (expectedEffect is MeleeAttackEffect expectedMelee)
            {
                var actualMelee = (MeleeAttackEffect)actualEffect;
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
            else if (expectedEffect is ShockwaveEffect expectedWave)
            {
                var actualWave = (ShockwaveEffect)actualEffect;
                AssertFloat((float)actualWave.TriggerTimeSeconds).IsEqualApprox((float)expectedWave.TriggerTimeSeconds, 0.0001f);
                AssertThat(actualWave.Origin).IsEqual(expectedWave.Origin);
                AssertFloat(actualWave.ForwardOffset).IsEqualApprox(expectedWave.ForwardOffset, 0.0001f);
                AssertFloat(actualWave.Radius).IsEqualApprox(expectedWave.Radius, 0.0001f);
                AssertInt(actualWave.Damage).IsEqual(expectedWave.Damage);
                AssertFloat(actualWave.Knockback).IsEqualApprox(expectedWave.Knockback, 0.0001f);
            }
            else if (expectedEffect is ProjectileShotEffect expectedShot)
            {
                var actualShot = (ProjectileShotEffect)actualEffect;
                AssertFloat((float)actualShot.TriggerTimeSeconds).IsEqualApprox((float)expectedShot.TriggerTimeSeconds, 0.0001f);
                AssertFloat(actualShot.Projectile.Speed).IsEqualApprox(expectedShot.Projectile.Speed, 0.0001f);
                AssertFloat((float)actualShot.Projectile.LifetimeSeconds).IsEqualApprox((float)expectedShot.Projectile.LifetimeSeconds, 0.0001f);
                AssertInt(actualShot.Projectile.Damage).IsEqual(expectedShot.Projectile.Damage);
                AssertFloat(actualShot.Projectile.Knockback).IsEqualApprox(expectedShot.Projectile.Knockback, 0.0001f);
            }
        }
    }
}
