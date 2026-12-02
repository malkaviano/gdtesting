# Weapons & Combat Design

Current weapon archetypes, pawn controls, simulation-driven attack timings, and combat rules.

## Implemented Weapons (`Weapon`, `WeaponProfile` & Compositional Move Resources)

Weapons are defined in `GdTesting.Simulation` via [Weapon.cs](../simulation/GdTesting.Simulation/Weapons/Weapon.cs) and [ConfiguredWeapon.cs](../simulation/GdTesting.Simulation/Weapons/ConfiguredWeapon.cs), executed by [PawnState.cs](../simulation/GdTesting.Simulation/Pawns/PawnState.cs), and authored in the Godot Inspector under `assets/weapons/` using lean, compositional resources matching `GdTesting.Simulation.Combat`:
- [WeaponProfile.cs](../scenes/weapons/WeaponProfile.cs) (`Kind`, `CooldownSeconds`, `EngagementRange`, `Frames`, `PrimaryMoves`, `SecondaryMoves`, and optional [ProjectileEmitterProfile.cs](../scenes/weapons/ProjectileEmitterProfile.cs) omitted on melee/unarmed weapons)
- [AttackMoveProfile.cs](../scenes/weapons/AttackMoveProfile.cs) (`AnimationPrefix`, `DurationSeconds`, optional [AttackMotionProfile.cs](../scenes/weapons/AttackMotionProfile.cs), and typed [AttackEffectProfile.cs](../scenes/weapons/AttackEffectProfile.cs) subclass: either [MeleeStrikeProfile.cs](../scenes/weapons/MeleeStrikeProfile.cs) or [ProjectileShotProfile.cs](../scenes/weapons/ProjectileShotProfile.cs)):

| Key | Weapon | Profile Resource | Primary / Secondary Timing | Cooldown | Notes |
| --- | --- | --- | --- | --- | --- |
| `1` | `UnarmedWeapon` | [unarmed.tres](../assets/weapons/unarmed.tres) | — | `0.00 s` | `CanAttack = false`; attack input ignored |
| `2` | `LongswordWeapon` | [longsword_1h.tres](../assets/weapons/longsword_1h.tres) | `0.367 s` slash (`0.092 s` hit) / `0.300 s` thrust (`0.05–0.15 s` sweep) | `0.15 s` | Quick slash + 8 px lunging thrust (continuous swept hitbox) |
| `3` | `CrossbowWeapon` | [crossbow.tres](../assets/weapons/crossbow.tres) | `0.383 s` shot (`0.092 s` fire) / `0.475 s` backstep (`0.250 s` fire) | `0.35 s` | Fires `ProjectileSpec(180 px/s, 3 s, 1 dmg)` |
| `4` | `GreatswordWeapon` *(player default)* | [greatsword_2h.tres](../assets/weapons/greatsword_2h.tres) | `0.533 s` sweep (`0.208 s` hit) / `0.458 s` whirlwind (`0.192 s` hit) | `0.20 s` | Wide reach + 360° spin |
| — | `BearClawsWeapon` *(bear default)* | [bear_claws.tres](../assets/weapons/bear_claws.tres) | `1.100 s` swipe (`0.400 s` hit) | `0.60 s` | Deals `1` damage + `12 px` knockback |
| — | `WolfBiteWeapon` *(wolf default)* | [wolf_bite.tres](../assets/weapons/wolf_bite.tres) | `0.800 s` bite (`0.24–0.38 s` sweep) | `0.50 s` | `0.24 s` crouch, `16 px` forward pounce (continuous swept bite), `1` damage + `6 px` knockback |
| — | `SpiderVenomWeapon` *(spider default)* | [spider_venom.tres](../assets/weapons/spider_venom.tres) | `1.200 s` spit (`0.350 s` fire) | `0.80 s` | Fires aimed `ProjectileSpec(135 px/s, 2 s, 1 dmg)` |
| — | `ZombieBiteWeapon` *(zombie default)* | [zombie_bite.tres](../assets/weapons/zombie_bite.tres) | `2.000 s` bite (`0.000 s` grab) | `1.50 s` | Immediate grab + `2.0 s` root hold (aborts into cooldown if it misses), then `1.50 s` recovery window |
| — | `SkeletonAxeWeapon` *(skeleton default)* | [skeleton_axe.tres](../assets/weapons/skeleton_axe.tres) | `0.700 s` chop (`0.250 s` hit) | `0.45 s` | Deals `1` damage + `6 px` knockback |
| — | `WerewolfClawsWeapon` *(werewolf default)* | [werewolf_claws.tres](../assets/weapons/werewolf_claws.tres) | Randomized sweeps (`0.65 s` / `0.85 s` / `0.75 s`) | `0.40 s` | Randomly selects swept lateral slash (`1 dmg`), heavy rend (`2 dmg`), or forward pounce (`20 px`, `1 dmg`) |

## Pawn & Controller Architecture

- [Pawn](../scenes/pawns/Pawn.cs) publishes `AttackEffectNotification` (effect, `AttackId`, facing, locked aim, and per-tick `StepTravel` / window fractions) after applying movement. It plays the resulting animation and receives damage, knockback, and holds.
- The [WeaponEffects](../scenes/weapons/WeaponEffects.cs) child listens for those notifications and resolves them in the same physics tick. Stationary melee attacks (`ActiveDurationSeconds = 0`) use single-snapshot disks, while movement melee attacks (`ActiveDurationSeconds > 0`) sweep a capsule corridor along `StepTravel` across every active tick and deduplicate targets per `AttackId` so targets anywhere along the lunge path take damage once per attack. [MeleeCombat](../scenes/combat/MeleeCombat.cs) shares that exact geometry for AI `CanReach` prediction. The simulation chooses how to align when a cardinal swing would miss and applies cooldown when a grab misses.
- [ProjectileEmitterProfile](../scenes/weapons/ProjectileEmitterProfile.cs) launches the configured projectile as a sibling of the shooter. Cardinal shots use the authored muzzle. Aimed shots use the locked direction at the same distance from the body center.
- The optional [PawnPreview](../scenes/debug/PawnPreview.cs) child exposes an editor-only, non-serialized `Facing` property synced with `Pawn.InitialFacing` / `InitialWeapon` (and restored cleanly on save) to render the selected cardinal idle pose at design time without runtime overhead.
- The optional [CombatGizmos](../scenes/debug/CombatGizmos.cs) child draws engagement ranges, strike disks (or stadium capsules for continuous swept attacks), attack motion, muzzles, and live strike flashes, emphasizing `PawnPreview.Facing` at design time. The pawn's Inspector settings control editor and runtime visibility. Godot's **Visible Collision Shapes** also enables runtime drawing.
- **Player input & loadout ([PlayerController.cs](../scenes/player/PlayerController.cs)):** Child controller on [player.tscn](../scenes/player/player.tscn) (`MaxHealth = 5`, `DefaultMoveSpeed = 90.0f`). Reads `ui_left`/`ui_right`/`ui_up`/`ui_down` (with WASD fallback), `1`–`4` loadout slots (ignoring re-selection of the already-active slot so cooldown cannot be bypassed), Primary (`Space`, `J`, Left Mouse Button), and Secondary (Right Mouse Button).
- **Simulation-driven attack clock & cooldowns:** Attack durations, post-attack recovery cooldowns (`Weapon.CooldownSeconds`), root-motion curves (`AttackMotion`), and single-shot effect triggers (`TriggerTimeSeconds`) advance deterministically inside `PawnState.Step(...)`. Switching to a different weapon cancels any active attack and resets cooldown.
- **Projectiles ([Projectile.cs](../scenes/projectiles/Projectile.cs)):** Driven by [ProjectileFlight.cs](../simulation/GdTesting.Simulation/Combat/ProjectileFlight.cs) and [bolt_xbow_frames.tres](../assets/sprites/bolt_xbow_frames.tres). Raycasts against the hostile faction mask (`PhysicsLayers`) and delivers `HitInfo` to any `IDamageable` target.

## Hub & Enemy Arenas (`TeleportPad`)

[demo_world.tscn](../scenes/demo_world.tscn) serves as an enemy-free Hub containing six two-way [TeleportPad.cs](../scenes/world/TeleportPad.cs) portals leading to dedicated arenas under `scenes/arenas/`, each with a return `Hub` pad:

- **Brown Bear ([brown_bear_arena.tscn](../scenes/arenas/brown_bear_arena.tscn)):** `MaxHealth = 3`, `MoveSpeed = 30.0f`, `BearClawsWeapon` (`10 px` surface engagement, `1` damage + `12 px` knockback at `0.40 s`, `0.60 s` cooldown).
- **Wolf ([wolf_arena.tscn](../scenes/arenas/wolf_arena.tscn)):** `MaxHealth = 2`, `MoveSpeed = 52.0f`, `WolfBiteWeapon` (`18 px` surface engagement, `0.24 s` crouch, `16 px` forward pounce, `1` damage + `6 px` knockback at `0.36 s`, `0.50 s` cooldown).
- **Spider ([spider_arena.tscn](../scenes/arenas/spider_arena.tscn)):** Top-down `MaxHealth = 2`, `MoveSpeed = 42.0f`, `SpiderVenomWeapon` (`90 px` surface engagement, `0.35 s` charge, aimed [venom_glob.tscn](../scenes/projectiles/venom_glob.tscn) at `135 px/s`, `1` damage, `0.80 s` cooldown).
- **Zombie ([zombie_arena.tscn](../scenes/arenas/zombie_arena.tscn)):** `MaxHealth = 3`, `MoveSpeed = 24.0f`, `ZombieBiteWeapon` (`3 px` surface engagement, arms-forward shamble, immediate `0.00 s` grab + `1` damage + `2.0 s` root hold across the `2.00 s` attack followed by a `1.50 s` cooldown; missed grabs abort into cooldown and a defeated zombie releases hold immediately).
- **Skeleton ([skeleton_arena.tscn](../scenes/arenas/skeleton_arena.tscn)):** `MaxHealth = 2`, `MoveSpeed = 48.0f`, `SkeletonAxeWeapon` (`12 px` surface engagement, hand-axe chop for `1` damage + `6 px` knockback, `0.45 s` cooldown).
- **Werewolf ([werewolf_arena.tscn](../scenes/arenas/werewolf_arena.tscn)):** `MaxHealth = 4`, `MoveSpeed = 68.0f`, ~25% larger than the player, `WerewolfClawsWeapon` (`18 px` surface engagement, `0.40 s` cooldown, randomizes per attack between lateral slash, heavy `2`-damage rend, and `20 px` forward pounce).
