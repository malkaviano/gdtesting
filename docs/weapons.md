# Weapons & Combat Design

Current weapon archetypes, pawn controls, simulation-driven attack timings, and combat rules.

## Implemented Weapons (`Weapon` & `WeaponProfile`)

Weapons are defined as concrete subclasses of [Weapon.cs](../simulation/GdTesting.Simulation/Weapons/Weapon.cs) in `GdTesting.Simulation`, executed by [PawnState.cs](../simulation/GdTesting.Simulation/Pawns/PawnState.cs), and paired with assets via [WeaponProfile.cs](../scenes/weapons/WeaponProfile.cs) resources in `assets/weapons/`:

| Key | Weapon | Profile Resource | Primary / Secondary Timing | Notes |
| --- | --- | --- | --- | --- |
| `1` | `UnarmedWeapon` | [unarmed.tres](../assets/weapons/unarmed.tres) | — | `CanAttack = false`; attack input ignored |
| `2` | `LongswordWeapon` | [longsword_1h.tres](../assets/weapons/longsword_1h.tres) | `0.367 s` slash (`0.092 s` hit) / `0.300 s` thrust (`0.100 s` hit) | Quick slash + 8 px lunging thrust |
| `3` | `CrossbowWeapon` | [crossbow.tres](../assets/weapons/crossbow.tres) | `0.383 s` shot (`0.092 s` fire) / `0.475 s` backstep (`0.250 s` fire) | Fires `ProjectileSpec(180 px/s, 3 s, 1 dmg)` |
| `4` | `GreatswordWeapon` *(player default)* | [greatsword_2h.tres](../assets/weapons/greatsword_2h.tres) | `0.533 s` sweep (`0.208 s` hit) / `0.458 s` whirlwind (`0.192 s` hit) | Wide reach + 360° spin |
| — | `BearClawsWeapon` *(bear default)* | [bear_claws.tres](../assets/weapons/bear_claws.tres) | `1.100 s` swipe (`0.400 s` hit) | Deals `1` damage + `12 px` knockback |
| — | `WolfBiteWeapon` *(wolf default)* | [wolf_bite.tres](../assets/weapons/wolf_bite.tres) | `0.800 s` bite (`0.360 s` hit) | `0.24 s` crouch, `16 px` forward pounce, `1` damage + `6 px` knockback |
| — | `SpiderVenomWeapon` *(spider default)* | [spider_venom.tres](../assets/weapons/spider_venom.tres) | `1.200 s` spit (`0.350 s` fire) | Fires aimed `ProjectileSpec(135 px/s, 2 s, 1 dmg)` |

## Pawn & Controller Architecture

- **Generic combatant ([Pawn.cs](../scenes/pawns/Pawn.cs)):** Owns `Faction`, `MoveSpeed`, `MaxHealth`, `AnimatedSprite2D` playback, weapon switching, melee overlap queries (`MeleeStrikeEffect` projected from the real front collider surface via [SurfaceTrace.cs](../scenes/combat/SurfaceTrace.cs) or `BodyCenter` for 360° spins), projectile spawning (`ProjectileShotEffect`), and `IDamageable.ReceiveHit` (damage, knockback, hit flash, and `QueueFree()` at `0` HP).
- **Player input & loadout ([PlayerController.cs](../scenes/player/PlayerController.cs)):** Child controller on [player.tscn](../scenes/player/player.tscn) (`MaxHealth = 5`, `DefaultMoveSpeed = 90.0f`). Reads `ui_left`/`ui_right`/`ui_up`/`ui_down` (with WASD fallback), `1`–`4` loadout slots, Primary (`Space`, `J`, Left Mouse Button), and Secondary (Right Mouse Button).
- **Simulation-driven attack clock:** Attack durations, root-motion curves (`AttackMotion`), and single-shot effect triggers (`TriggerTimeSeconds`) advance deterministically inside `PawnState.Step(...)`. Switching weapons cancels any active attack before its effect triggers.
- **Projectiles ([Projectile.cs](../scenes/projectiles/Projectile.cs)):** Driven by [ProjectileFlight.cs](../simulation/GdTesting.Simulation/Combat/ProjectileFlight.cs) and [bolt_xbow_frames.tres](../assets/sprites/bolt_xbow_frames.tres). Raycasts against the hostile faction mask (`PhysicsLayers`) and delivers `HitInfo` to any `IDamageable` target.

## Brown Bear (`ChaseAndStrikeController`)

The demo starts with one brown bear (`Faction = Enemy`, `MaxHealth = 3`, `MoveSpeed = 30.0f`, `BearClawsWeapon`) driven by [ChaseAndStrikeController.cs](../scenes/enemies/ChaseAndStrikeController.cs) and [ChaseAndStrikeBrain.cs](../simulation/GdTesting.Simulation/AI/ChaseAndStrikeBrain.cs). It automatically locates the nearest alive hostile `Pawn`, measures the real collider surface-to-surface clearance via forward trace + traceback (`SurfaceTrace.MeasureSurfaceGap`), approaches until within `10 px` surface gap, and triggers `BearClawsWeapon` (`1` damage + `12 px` knockback at `0.40 s`, projected from its front collider surface).

## Wolf (`ChaseAndStrikeController`)

The demo also includes one grey wolf (`Faction = Enemy`, `MaxHealth = 2`, `MoveSpeed = 52.0f`, `WolfBiteWeapon`) in [wolf.tscn](../scenes/enemies/wolf.tscn). Smaller and faster than the bear, it engages at `18 px` surface clearance, crouches for `0.24 s`, pounces `16 px` forward (`0.24..0.38 s`), and delivers a bite (`1` damage + `6 px` knockback at `0.36 s`).

## Spider (`ChaseAndStrikeController`)

The demo includes one top-down venom-spitting spider (`Faction = Enemy`, `MaxHealth = 2`, `MoveSpeed = 42.0f`, `SpiderVenomWeapon`) in [spider.tscn](../scenes/enemies/spider.tscn). It approaches until within `90 px` surface clearance, charges for `0.35 s`, and spits an aimed [venom_glob.tscn](../scenes/projectiles/venom_glob.tscn) projectile (`135 px/s`, `2 s` lifetime, `1` damage) directly along the vector from `BodyCenter` to its target.
