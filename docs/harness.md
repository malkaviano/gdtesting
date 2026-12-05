# Reviewing gameplay changes with a harness

The mage's Firebolt once hit the player and dealt the right amount of damage, yet its splash looked brown against the arena floor. The hit test passed. Watching the impact at gameplay scale revealed the problem and led to sparks that start pale yellow and fade through orange. [Firebolt impact palette](../scenes/effects/firebolt_impact.tscn)

A **test harness** sets up a known encounter and observes what happens. Here, the same mage arena can answer two different review questions. A test can tell you whether moving during the cast lets the player escape. Playing the encounter tells you whether the gesture gives you enough warning to move. The **agent harness** includes the guides, generators, tests, and capture tools an agent uses to bring that evidence back for review.

## What the Firebolt evidence tells you

| Review question | Evidence |
| --- | --- |
| Can the mage equip a different spell and keep the gesture? | The staff determines when and where the cast is released. The mage passes that release to its equipped spell. Firebolt owns the projectile's speed, lifetime, and damage, so another spell can reuse the gesture. [Mage scene](../scenes/enemies/mage.tscn) · [Firebolt spell](../scenes/spells/firebolt.tscn) |
| Would a miss on the diagonal be caught? | One arena test puts the player 60 pixels right and 40 up from the mage. The mage faces right. The test checks that the bolt aims from the staff tip toward the player's center and that the player loses one health point. [Mage scene tests](../specs/MageSceneSpec.cs) |
| What shows whether the impact reads as fire? | A short clip from windup through impact, with the target and floor visible at normal gameplay scale. For a palette change, compare the same hit with the same framing before and after. [Mage arena](../scenes/arenas/mage_arena.tscn) |

## How much confidence to place in a passing test

The suite checks aim, damage, and whether the bolt expires after a dodge. It has no visual regression check for the impact. A passing run also says nothing about whether the checked-in sprites still match their generator. That comparison is a separate check.

Timing failures need interpretation, too. The dodge test looks for the bolt 350 ms after the player moves, then checks expiry after another 1250 ms. On a slow run it can miss the moment when the bolt is visible. Reproducing the dodge in the arena helps resolve whether its behavior changed. [Mage scene tests](../specs/MageSceneSpec.cs)

## Gameplay review checklist

**Decisions for the designer**

- [ ] Play the dodge. Is the staff gesture readable early enough to react, and does escaping feel fair?
- [ ] Watch the hit. Can you recognize the spell against the floor at gameplay scale?
- [ ] Decide which behavior a variant should inherit. An ice bolt can keep Firebolt's dodge window. Should a homing spell follow a player who moved during windup?

**Evidence to expect from the agent**

- [ ] A build and test result covering the agreed behavior, including release timing, staff-tip origin, diagonal aim, damage, and expiry.
- [ ] For an art change, a comparison of the generated assets and a clip showing the effect in context.
- [ ] For a dodge change, a successful hit and a dodge from the same starting positions, so the effect of moving is visible.

The commands for reproducing these checks and captures are in the [testing guide](../agents/testing.md#firebolt-verification).
