# Weapons & Combat Design

Current weapon stances, player controls, animation timings, and agreed combat design direction.

## Implemented Stances (`WeaponStance`)

Managed in pure simulation by [PlayerControllerState.cs](../simulation/GdTesting.Simulation/PlayerControllerState.cs) and wired to `SpriteFrames` in [Player.cs](../scenes/player/Player.cs):

| Key | Stance | Resource | Attack Frames | Notes |
| --- | --- | --- | --- | --- |
| `1` | `Unarmed` | `res://assets/sprites/character_sprite_frames.tres` | — | `HasWeapon = false`; attack input ignored |
| `2` | `Longsword1H` | `res://assets/sprites/character_1h_longsword_frames.tres` | 5 @ `12.0` fps | One-handed longsword slash |
| `3` | `Crossbow` | `res://assets/sprites/character_xbow_frames.tres` | 5 @ `12.0` fps | Aim, fire/snap, recoil vibration, settle, re-cock |
| `4` | `Greatsword2H` *(default)* | `res://assets/sprites/character_2h_greatsword_frames.tres` | 6 @ `12.0` fps | Two-handed grip; `+20%`–`40%` reach target vs 1H |

## Input & Attack Behavior

- **Movement:** `ui_left` / `ui_right` / `ui_up` / `ui_down` with WASD fallback (`DefaultMoveSpeed = 90.0f`), normalized diagonals, cardinal facing lock.
- **Primary attack.** `Space`, `J`, or Left Mouse Button when `HasWeapon && !IsAttacking`.
- **Secondary attack.** Right-click with the 2H greatsword equipped to play `whirlwind_{facing}`, a 360-degree spin. With the 1H longsword, right-click plays `thrust_{facing}`: a 0.30 s thrust with an 8 px forward step in open space.
- **Movement lock.** While `IsAttacking == true`, movement input is ignored and facing stays locked until `AnimatedSprite2D.AnimationFinished` completes the active attack animation and returns to `idle_{facing}`. Switching stances (`1`–`4`) cancels any ongoing attack.

## Agreed Combat Design Direction (Upcoming Mechanics)

- **Melee hitboxes (`Longsword1H` & `Greatsword2H`):**
  - Use a single standardized sweep check per swing (swings are fast enough that multi-stage active hitboxes are unnecessary).
  - Prefer a semicircle or circle overlap shape (a circle works cleanly because the back overlap largely intersects the player's own body capsule).
- **Crossbow projectile (`Crossbow`):**
  - Bolts are detached projectiles rather than baked into character frames, using [bolt_xbow_frames.tres](../assets/sprites/bolt_xbow_frames.tres) (`bolt_xbow_16x16.png`).
  - Once projectile spawning and motion are implemented in `GdTesting.Simulation` + scenes, evaluate the bolt's visual size in-scene against a `8–12` px target scale.
