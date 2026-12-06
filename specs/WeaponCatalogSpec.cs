using System;
using System.Collections.Generic;
using System.Linq;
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
using GdTesting.Simulation.Equipment;
using GdTesting.Simulation.Weapons;
using static GdUnit4.Assertions;

namespace GdTesting.Specs;

[TestSuite]
[RequireGodotRuntime]
public sealed class WeaponCatalogSpec
{
    [TestCase]
    public async Task AllCatalogWeaponsAndCombinedSpritesLoadValidAnimations()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Hub, autoFree: true);
        await runner.AwaitIdleFrame();

        Weapon unarmed = WeaponCatalog.CreateWeapon(WeaponId.None);
        AssertObject(unarmed).IsInstanceOf<UnarmedWeapon>();
        AssertBool(unarmed.CanAttack).IsFalse();

        foreach (WeaponId id in Enum.GetValues<WeaponId>())
        {
            if (id == WeaponId.None)
            {
                continue;
            }

            WeaponDefinition definition = WeaponCatalog.Get(id);
            AssertThat(definition.Id).IsEqual(id);

            if (definition.ProjectileEmitter is { } emitter)
            {
                PackedScene? projectileScene = ResourceLoader.Load<PackedScene>(emitter.ProjectileScenePath);
                AssertObject(projectileScene).IsNotNull();
                var projectile = projectileScene!.Instantiate<Projectile>();
                runner.Scene().AddChild(projectile);
                AssertDirectionalAnimations(projectile.SpriteFrames, projectile.AnimationPrefix);
            }

            if (definition.Position == WeaponPosition.OFF)
            {
                AssertObject(definition.CreateWeapon()).IsInstanceOf<UnarmedWeapon>();
                continue;
            }

            SpriteFrames? frames = ResourceLoader.Load<SpriteFrames>(definition.SpriteFramesPath!);
            AssertObject(frames).IsNotNull();
            AssertDirectionalAnimations(frames!, AnimationNames.Idle);
            AssertDirectionalAnimations(frames!, AnimationNames.Walk);

            var configured = definition.CreateWeapon() as ConfiguredWeapon;
            AssertObject(configured).IsNotNull();
            AssertThat(configured!.Kind).IsEqual(definition.Kind);
            AssertFloat((float)configured.CooldownSeconds).IsEqualApprox((float)definition.CooldownSeconds, 0.0001f);
            AssertFloat(configured.EngagementRange).IsEqualApprox(definition.EngagementRange, 0.0001f);
            AssertBool(configured.CanAttack).IsTrue();

            IReadOnlyList<AttackMove> primaryMoves = configured.GetPrimaryMoves();
            IReadOnlyList<AttackMove> secondaryMoves = configured.GetSecondaryMoves();
            AssertInt(primaryMoves.Count).IsEqual(definition.PrimaryMoves.Count);
            AssertInt(secondaryMoves.Count).IsEqual(definition.SecondaryMoves.Count);

            foreach (AttackMove move in primaryMoves.Concat(secondaryMoves))
            {
                AssertDirectionalAnimations(frames!, move.AnimationPrefix);
            }
        }

        foreach (((WeaponId mainId, WeaponId offId), string spritePath) in WeaponSpriteCatalog.AllCombined)
        {
            WeaponLoadout loadout = WeaponCatalog.ResolveLoadout(mainId, offId);
            AssertString(loadout.SpriteFramesPath!).IsEqual(spritePath);

            SpriteFrames? combinedFrames = ResourceLoader.Load<SpriteFrames>(spritePath);
            AssertObject(combinedFrames).IsNotNull();
            AssertDirectionalAnimations(combinedFrames!, AnimationNames.Idle);
            AssertDirectionalAnimations(combinedFrames!, AnimationNames.Walk);

            foreach (AttackMove move in loadout.Weapon.GetPrimaryMoves().Concat(loadout.Weapon.GetSecondaryMoves()))
            {
                AssertDirectionalAnimations(combinedFrames!, move.AnimationPrefix);
            }

            if (loadout.ProjectileEmitter is { } combinedEmitter)
            {
                PackedScene? projectileScene = ResourceLoader.Load<PackedScene>(combinedEmitter.ProjectileScenePath);
                AssertObject(projectileScene).IsNotNull();
                var projectile = projectileScene!.Instantiate<Projectile>();
                runner.Scene().AddChild(projectile);
                AssertDirectionalAnimations(projectile.SpriteFrames, projectile.AnimationPrefix);
            }
        }
    }

    [TestCase]
    public async Task CustomWeaponDefinitionOverridesRuntimePawnCombatStats()
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.ZombieArena, autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>(SceneNodeNames.Player);
        var zombie = world.GetNode<Pawn>(SceneNodeNames.Zombie);

        WeaponDefinition original = zombie.Equipment.ActiveLoadout.Main!;
        var editedDefinition = new WeaponDefinition(
            original.Id,
            original.Name,
            original.Type,
            original.Kind,
            original.Position,
            cooldownSeconds: 0.25,
            engagementRange: original.EngagementRange,
            primaryMoves:
            [
                new AttackMove(
                    AnimationNames.Attack,
                    0.60,
                    AttackMotion.None,
                    new MeleeStrikeEffect(0.15, 10.0f, 18.0f, Damage: 2)),
            ],
            secondaryMoves: null,
            spriteFramesPath: original.SpriteFramesPath!);

        zombie.Equipment.Equip(editedDefinition);

        AssertFloat((float)zombie.EquippedWeapon.CooldownSeconds).IsEqualApprox(0.25f, 0.0001f);
        var strike = (MeleeStrikeEffect)zombie.EquippedWeapon.PrimaryAttack!.Effect!;
        AssertFloat(strike.ForwardOffset).IsEqual(10.0f);
        AssertFloat(strike.Radius).IsEqual(18.0f);
        AssertInt(strike.Damage).IsEqual(2);

        // With extended melee range, zombie hits from 28 px away even without hold.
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
        var skeletonEquipment = (MainWeaponEquipment)skeleton.Equipment;

        // ~11 px surface gap (27 px center offset) is inside Longsword (14 px) but outside SkeletonAxe (4 px).
        Vector2 startPos = player.Position + Vector2.Right * 27;
        skeleton.Position = startPos;
        AssertBool(skeletonEquipment.Equip(WeaponId.Longsword)).IsTrue();

        await runner.AwaitMillis(350);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertFloat(skeleton.Position.X).IsEqualApprox(startPos.X, 1.0f);

        Vector2 engagedPlayerPos = player.Position;
        player.Position += Vector2.Left * 200;
        for (int i = 0; i < 60 && !skeleton.CanChangeWeapon; i++)
        {
            await runner.AwaitMillis(25);
        }

        AssertBool(skeletonEquipment.Unequip()).IsTrue();
        AssertBool(skeleton.TryTriggerAttack()).IsFalse();
        AssertBool(skeletonEquipment.Equip(WeaponId.SpiderVenom)).IsTrue();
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
        var spiderEquipment = (MainWeaponEquipment)spider.Equipment;
        WeaponDefinition spiderVenom = WeaponCatalog.Get(WeaponId.SpiderVenom);
        var longRangeVenom = new WeaponDefinition(
            spiderVenom.Id,
            spiderVenom.Name,
            spiderVenom.Type,
            spiderVenom.Kind,
            WeaponPosition.MAIN,
            cooldownSeconds: 0.35,
            engagementRange: 110.0f,
            primaryMoves:
            [
                new AttackMove(
                    AnimationNames.Attack,
                    0.35,
                    AttackMotion.None,
                    new ProjectileShotEffect(0.10, new ProjectileSpec(180.0f, 2.0, Damage: 1, Knockback: 0.0f))),
            ],
            secondaryMoves: null,
            spriteFramesPath: spiderVenom.SpriteFramesPath,
            projectileEmitter: spiderVenom.ProjectileEmitter);

        // ~100 px gap is outside SpiderVenom (90 px) but inside extended range (110 px).
        Vector2 startPos = player.Position + Vector2.Right * 116;
        spider.Position = startPos;
        AssertBool(spiderEquipment.Equip(longRangeVenom)).IsTrue();

        await runner.AwaitMillis(850);

        AssertInt(player.Health).IsEqual(player.MaxHealth - 1);
        AssertFloat(spider.Position.X).IsEqualApprox(startPos.X, 1.0f);

        Vector2 engagedPlayerPos = player.Position;
        player.Position += Vector2.Left * 300;
        for (int i = 0; i < 60 && !spider.CanChangeWeapon; i++)
        {
            await runner.AwaitMillis(25);
        }

        AssertBool(spiderEquipment.Equip(WeaponId.SkeletonAxe)).IsTrue();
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
        spider.Equipment.Equip(WeaponId.SpiderVenom);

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
    public void RadialLauncherSpawnsAtConfiguredDistanceAlongAimDirection()
    {
        var shooter = new Node2D();
        var bodyCenter = new Vector2(10.0f, -10.0f);
        var emitter = new RadialProjectileEmitterSpec("res://scenes/projectiles/venom_glob.tscn", spawnDistance: 12.0f);
        var aim = new System.Numerics.Vector2(3.0f, 4.0f);

        (Vector2 spawnPos, System.Numerics.Vector2 dir) =
            ProjectileLauncher.ResolveLaunch(emitter, shooter, bodyCenter, FacingDirection.Right, aim);
        AssertBool(spawnPos.IsEqualApprox(bodyCenter + new Vector2(0.6f, 0.8f) * 12.0f)).IsTrue();
        AssertFloat(dir.X).IsEqualApprox(0.6f, 0.0001f);
        AssertFloat(dir.Y).IsEqualApprox(0.8f, 0.0001f);
        shooter.Free();
    }

    [TestCase(WeaponId.Axe, "axe", AnimationNames.OverheadSlam)]
    [TestCase(WeaponId.Longsword, "longsword", AnimationNames.Thrust)]
    [TestCase(WeaponId.Mace, "mace", AnimationNames.OverheadSlam)]
    public async Task OneHandedWeaponsEquipWithEitherShield(
        WeaponId mainId,
        string weapon,
        string secondaryAnimation)
    {
        ISceneRunner runner = ISceneRunner.Load(SpecScenes.Player, autoFree: true);
        await runner.AwaitIdleFrame();
        var player = (Pawn)runner.Scene();
        var equipment = (HumanEquipment)player.Equipment;
        var sprite = player.GetNode<AnimatedSprite2D>(nameof(AnimatedSprite2D));
        WeaponDefinition baseDef = WeaponCatalog.Get(mainId);
        AssertBool(equipment.Equip(mainId)).IsTrue();

        foreach ((WeaponId offId, string suffix) in new[]
        {
            (WeaponId.None, ""),
            (WeaponId.OakShield, "_oak_shield"),
            (WeaponId.KiteShield, "_kite_shield"),
        })
        {
            if (offId == WeaponId.None)
            {
                AssertBool(equipment.Unequip(WeaponPosition.OFF)).IsTrue();
            }
            else
            {
                AssertBool(equipment.Equip(offId)).IsTrue();
            }

            Weapon equipped = player.Simulation.EquippedWeapon;
            AssertString(sprite.SpriteFrames.ResourcePath).IsEqual($"res://assets/sprites/character_1h_{weapon}{suffix}_frames.tres");
            AssertDirectionalAnimations(sprite.SpriteFrames, AnimationNames.Idle);
            AssertDirectionalAnimations(sprite.SpriteFrames, AnimationNames.Walk);
            AssertDirectionalAnimations(sprite.SpriteFrames, AnimationNames.Attack);
            AssertDirectionalAnimations(sprite.SpriteFrames, secondaryAnimation);
            AssertString(equipped.PrimaryAttack!.AnimationPrefix).IsEqual(AnimationNames.Attack);
            AssertString(equipped.SecondaryAttack!.AnimationPrefix).IsEqual(secondaryAnimation);
            AssertObject(equipped.PrimaryAttack).IsEqual(baseDef.PrimaryMoves[0]);
            AssertObject(equipped.SecondaryAttack).IsEqual(baseDef.SecondaryMoves[0]);
        }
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
}
