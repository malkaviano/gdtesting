using System.Threading.Tasks;
using GdUnit4;
using Godot;
using GdTesting.Scenes.Pawns;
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
    private static readonly string[] AuthoredProfiles =
    [
        "res://assets/weapons/unarmed.tres",
        "res://assets/weapons/longsword_1h.tres",
        "res://assets/weapons/crossbow.tres",
        "res://assets/weapons/greatsword_2h.tres",
        "res://assets/weapons/bear_claws.tres",
        "res://assets/weapons/wolf_bite.tres",
        "res://assets/weapons/spider_venom.tres",
        "res://assets/weapons/zombie_bite.tres",
        "res://assets/weapons/skeleton_axe.tres",
        "res://assets/weapons/werewolf_claws.tres",
    ];

    [TestCase]
    public async Task AllAuthoredWeaponProfilesLoadAndMatchSimulationDefaults()
    {
        ISceneRunner runner = ISceneRunner.Load("res://scenes/demo_world.tscn", autoFree: true);
        await runner.AwaitIdleFrame();

        foreach (string path in AuthoredProfiles)
        {
            var profile = ResourceLoader.Load<WeaponProfile>(path);
            AssertObject(profile).IsNotNull();

            Weapon authored = profile.CreateWeapon();
            Weapon reference = WeaponCatalog.Create(profile.Kind);

            AssertObject(authored).IsInstanceOf<ConfiguredWeapon>();
            AssertThat(authored.Kind).IsEqual(reference.Kind);
            AssertFloat((float)authored.CooldownSeconds).IsEqualApprox((float)reference.CooldownSeconds, 0.0001f);
            AssertMoveMatches(authored.PrimaryAttack, reference.PrimaryAttack);
            AssertMoveMatches(authored.SecondaryAttack, reference.SecondaryAttack);

            bool expectsEmitter = profile.Kind is WeaponKind.Crossbow or WeaponKind.SpiderVenom;
            if (expectsEmitter)
            {
                AssertObject(profile.ProjectileEmitter).IsNotNull();
            }
            else
            {
                AssertObject(profile.ProjectileEmitter).IsNull();
            }

            if (profile.PrimaryMoves.Length > 0 && reference.PrimaryAttack!.Motion == AttackMotion.None)
            {
                AssertObject(profile.PrimaryMoves[0].Motion).IsNull();
            }
            else if (profile.PrimaryMoves.Length > 0)
            {
                AssertObject(profile.PrimaryMoves[0].Motion).IsNotNull();
            }

            if (reference is WerewolfClawsWeapon)
            {
                var configured = (ConfiguredWeapon)authored;
                AssertInt(configured.PrimaryMoves.Count).IsEqual(WerewolfClawsWeapon.PrimaryMoves.Count);
                for (int i = 0; i < WerewolfClawsWeapon.PrimaryMoves.Count; i++)
                {
                    AssertMoveMatches(configured.PrimaryMoves[i], WerewolfClawsWeapon.PrimaryMoves[i]);
                }
            }
        }
    }

    [TestCase]
    public async Task EditingWeaponProfileValuesOverridesRuntimePawnCombatStats()
    {
        ISceneRunner runner = ISceneRunner.Load("res://scenes/arenas/zombie_arena.tscn", autoFree: true);
        await runner.AwaitIdleFrame();

        var world = runner.Scene();
        var player = world.GetNode<Pawn>("Player");
        var zombie = world.GetNode<Pawn>("Zombie");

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
                    AnimationPrefix = "attack",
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
