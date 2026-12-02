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
- **Crossbow backstep shot.** Right-click to crouch, dash up to 24 px backward, then fire one bolt along the original facing from the landing position. The crouch is visual.
- **Movement lock.** While `IsAttacking == true`, movement input is ignored and facing stays locked until `AnimatedSprite2D.AnimationFinished` completes the active attack animation and returns to `idle_{facing}`. Switching stances (`1`–`4`) cancels any ongoing attack.
- **Crossbow shot.** The second primary attack frame releases one bolt in the locked facing direction. It travels at 180 px/s for 3 s, independently of the player. The player uses a capsule collider. A bolt disappears on contact with the bear or when its lifetime expires.

## Brown Bear

The demo starts with one brown bear. It follows the player at 30 px/s and raises a paw for 0.40 s before swiping. A player still in reach in front of it is pushed back 12 px. Its 34 px tall body capsule covers the crossbow firing lane. Each sword contact or bolt removes one of its three hit points. Each melee attack checks once when the blade reaches its active pose.
