# Configuration and event behaviour

The plugin creates or updates
`<LethalFantasy>\BepInEx\config\simhubhaptics.cfg` on
start. Edit it while the game is closed, then restart the game.

Up to 1.3.1 the file was called `com.epicopy.copilot.simhubtelemetry.cfg`. It is
renamed at the first start, with your settings.

## Settings

```ini
[Logging]
EnableDebugLogging = false

[Haptics - Footsteps]
IntensityMultiplier = 2      # 0..5
SeatGain = 1                 # 0..2
LowerBackGain = 1.35         # 0..2
MidBackGain = 1              # 0..2
UpperBackGain = 0.9          # 0..2
BassGain = 0.85              # 0..2

[Haptics - Growth]
ScaleRateForFullResponse = 0.05
IntensityAt30Meters = 0.01   # 0..1
IntensityAt90Meters = 0.05   # 0..1
IntensityAt1440Meters = 0.5  # 0..1
IntensityAt23040Meters = 1   # 0..1
BassGain = 0.18              # 0..1
PlayerSizeTingleIntensity = 0.6 # 0..1, you shrinking or growing back

[Haptics - Heartbeat]
MotorIntensity = 0.28        # 0..1, normal heartbeat
ElevatedMotorIntensity = 0.3 # 0..1, flustered heartbeat
PulseDurationMs = 180        # 30..300, see "SimHub edition"

[Haptics - Impacts]
TrapExplosionIntensity = 0.4
StompHitIntensity = 0.55
PlayerDamageIntensity = 0.3
FlyingStunIntensity = 0.42
StunKnockupIntensity = 0.36
KnockupIntensity = 0.3
JumpPadIntensity = 1
FallIntensity = 0.8

[Haptics - Interactions]
PetIntensity = 0.5                     # 0..1
PetMotorFloor = 0.25                   # 0..0.8, minimum drive of a real stroke
LapCaressIntensity = 0.25              # 0..1
LapCaressWaveDelaySeconds = 0.12       # 0..0.4
LapIdleLevel = 0.45                    # 0..1, resting swell (relative), 0 = off
LapIdleBreathSeconds = 4               # 1..10
FootMassagePressureIntensity = 0.38    # 0..1
FootMassageContrast = 1.6              # 1..3, higher = deeper valleys
FootMassageBassGain = 0.3              # 0..1
FootMassageStepIntensity = 0.75        # 0..1, scaled up by the step level
FootMassageCrushIntensity = 0.9        # 0..1
GrabIntensity = 0.45                   # 0..1
PokeIntensity = 0.75                   # 0..1
PokeMinimumDipRatio = 0.35             # 0.05..0.9
ProximityFalloffRatio = 2.5            # 1.2..10
LiftIntensity = 0.6                    # 0..1
LiftBassGain = 0.5                     # 0..1
LiftAccelerationForFullResponse = 4    # m/s^2
LiftMaxPlausibleAcceleration = 20      # m/s^2, above = scene transition
LiftTeleportDistance = 1.5             # m per frame, above = camera cut
WindLiftIntensity = 0.5                # 0..1

[Haptics - Handle With Care]
# only used with that mod, all 0..1, 0 = off
BounceIntensity = 0.6                  # hardest landing
JoltIntensity = 0.6                    # stamps and jolts
SqueezeIntensity = 0.55                # short squeezes
PressIntensity = 0.35                  # slow pressure from one or both sides
CrushIntensity = 1.0                   # the most intense moments
GrowlIntensity = 0.4                   # growling

[Haptics - Propagation]
DelayBetweenZonesSeconds = 0.06  # 0..0.2
```

All outputs are clamped to `0..1` before they are sent. Growth reference points
are kept monotonic, so intensity never decreases as height increases.

## Channels and packet

The packet (91 bytes, little-endian, packed) carries the SimHub header followed
by nine `float` channels in this order: `BassShaker`, `HapticUpperBackLeft`,
`HapticUpperBackRight`, `HapticMidBackLeft`, `HapticMidBackRight`,
`HapticLowerBackLeft`, `HapticLowerBackRight`, `HapticSeatLeft`,
`HapticSeatRight`.

- Definition unique ID: `530205f6-c531-4c7a-b079-4e73679e2910`
- Game signature: `0x5B503624`
- Telemetry signature: `0x1AD4446F`

When several events overlap, each channel takes the **strongest** value rather
than the sum, so nothing clips by accident.

## How each event is calculated

### Footsteps

Patch: `Armature.PlayFootstepScreenShake`. Uses the game's shake power and
radius, falloff curve, player distance, giantess scale and shockwave range to
compute intensity and pulse duration. The step position relative to the camera
direction biases left vs. right. The pulse starts at the seat and travels up
through the four zones, `DelayBetweenZonesSeconds` apart. Every giantess' steps
are handled independently, so with two giantesses you feel steps from both
directions.

The pulse belongs to the ground shake, not to the sound. With the *RealityCheck*
mod and its `QuakeDelay` on, a far step is therefore felt when its ground wave
reaches you: after you see the foot land, and before you hear it. A step that
another mod keeps from shaking the ground is not felt.

### Growth

Patch: `Giantess.UpdateScale`. Follows the actual positive scale change per
frame: intensity = growth-rate response × size target (interpolated between the
30 m / 90 m / 1440 m / 23040 m reference points). Growth bursts and pauses come
through as separate waves travelling from the seat upward; the bass channel
gets a subtle rumble. With several giantesses growing at once, the strongest
current growth is used.

### Heartbeat

Follows the game's own heartbeat (`GiantessExpressionManager`: Normal = 60 BPM,
Flustered = 100 BPM and its alternating "lup-dup" beats). Beats alternate
left/right on the upper and mid back motors.

The heartbeat runs only while you are actually held:

| Situation | Starts | Stops |
| --- | --- | --- |
| Interaction hug (with dialogue) | 4 s after the hug reaches `HowHug1` | ~1 s after release / leaving range |
| Animation hug (no dialogue) | 1 s after you are within 2.5 m of her heartbeat source | ~1 s after the game heartbeat stops or you are more than 3.5 m away |

The game already turns its heartbeat on at the start of the animation, while you
are still on the ground and cannot hear it – the distance check prevents the
haptics from starting there. During the Interaction hug intro (`Intro1-3`) the
distance trigger is ignored so the 4 s delay is respected. If several
giantesses have an active heartbeat, only the nearest one drives the beats.

### Impacts

Patches in `ImpactHaptics.cs`:

- Trap explosion – moderate pulse toward the trap's side.
- Successful stomp hit – stronger pulse toward the giantess' foot.
- Player damage – directionless pulse.
- Whirlwind carrying you up (`WindLiftHaptics.cs`) – waves running from the seat to the
  shoulders for as long as it lifts you.
- You shrinking or growing back (`PlayerSizeHaptics.cs`) – a light tingle over the
  whole body while your size changes, down the back when shrinking, up when growing.
- Shrink house jump pad (`JumpPadHaptics.cs`) – a push from below, then a landing
  as hard as the fall.
- Falling and landing (`FallHaptics.cs`) – air rushing past and the landing, by fall speed
  compared with your own jump. Hops at normal size stay silent, shrunk you feel them lightly.
- Flying stun, stun knockup, knockup – pulse in the direction of the launch vector.

### Interactions (Akipo events and menu pickup)

Patches in `InteractionHaptics.cs`. Hand and foot motion is self-normalised:
speed is compared with the recent peak of the same event and proximity with the
closest distance seen, so the feel does not depend on giantess size or shoe type.

| Interaction | Active during | Signal | Motors |
| --- | --- | --- | --- |
| Pet | `PetScratchIntro/Loop/Outro` | Hand motion relative to the player × proximity | Upper back, panned toward the hand; the far side keeps at least 40 % |
| Lap | `LapCaressLoop`; `LapLoop` (resting) | Caressing hand motion; resting = breathing swell | All zones, wave from upper back down to the seat |
| Foot massage | `FootMassageLoop`, `FootMassageCaressLoop` | Foot motion and flexing, shaped by `FootMassageContrast` | All zones together, plus bass |
| Foot massage hits | `step` / `crush` animation events | Step level 0–3 | Whole-body impact |
| Menu pickup | After the `grab` animation event until the behaviour ends | Squeeze on grab; pokes = a hand darting at least `PokeMinimumDipRatio` closer to the player | Whole body / mid back |
| Lift / set-down | Lap, hug, menu pickup, foot massage | Vertical acceleration of the camera and/or the carrying hand or foot | Seat strongest, fading toward the upper back; downward phase at 60 % |

The lift signal ignores per-frame jumps over `LiftTeleportDistance` and
accelerations over `LiftMaxPlausibleAcceleration` (scene fades), and stays quiet
for 0.4 s at the start of an interaction.

## Handle With Care (optional mod)

With the *Handle With Care* mod installed (0.10.0 or later), its own scenes are
felt as well. Without it this part stays off and nothing else changes. Which
scenes there are is for you to find out; this is how they are translated:

| The mod reports | What you feel | Zones | Setting |
| --- | --- | --- | --- |
| A stroke of her hand | One stroke, gliding from shoulder to shoulder | Upper back | `PetIntensity` |
| Her lap, a hug | A caress wave with each stroke, a breathing swell in between | All zones | `LapCaressIntensity`, `LapIdleLevel` |
| A heartbeat | Lub-dub, left and right, at her own pace | Same as the hug heartbeat | `[Haptics - Heartbeat]` |
| Being carried | Lift and set-down measured against her size; long rocking gets softer | Seat strongest | `LiftIntensity` |
| Pressure | Slow, wandering between left and right | Lower back and seat | `PressIntensity` |
| A squeeze, a single press | A short whole-body pulse by its strength | All zones | `SqueezeIntensity` |
| A stamp, a jolt | A hit by its strength; stamps strongest on the seat | All zones | `JoltIntensity` |
| A landing | A hit by its speed; the flight itself is silent | Seat strongest, fading upward | `BounceIntensity` |
| A growl | An uneven rumble, as loud as you hear it | Lower back, seat, bass | `GrowlIntensity` |
| The most intense moments | Whole sides or single zones in turn, at up to full strength | One part at a time | `CrushIntensity` |

Most of these scenes are only camera, sound and picture, so the mod's own signals
drive them instead of measured motion. For 0.10.0, which has no such signals, its
scene state is read directly.

## SimHub edition

The plugin sends about 64 packets a second, all the time. SimHub's free edition
updates its outputs 10 times a second and the
[licensed one](https://www.simhubdash.com/get-a-license/) up to 60 times. Its log
shows the same for ShakeIt Motors with an HF8: 10 and about 60 updates a second.
Nothing has to be set for either: SimHub simply takes the latest packet.

What that means for the effects, calculated with the default settings:

| | Free, 10 a second | Licensed, 60 a second |
| --- | --- | --- |
| Strength that arrives | Full | Full |
| Starts late by | About 60 ms, at most 115 | About 16 ms, at most 32 |
| A 180 ms heartbeat lasts | 100 to 200 ms, varying | 150 to 185 ms |

With the free edition, keep `[Haptics - Heartbeat] PulseDurationMs` at 120 or more:
shorter beats can fall between two updates and get lost. With the licensed one 60 is
enough.

## Zeroing

All outputs are reset to zero on every scene change (restart, return to lobby,
main menu). On game exit the plugin sends a few zeroed packets with the session
marked as ended, so SimHub stops the motors immediately instead of waiting for
its timeout.

## Debug logging

With `EnableDebugLogging = true` the log contains detected events, hug and
heartbeat state transitions, the distance to the heartbeat source, and every
5 s a status line with packet count, patch call counters and channel values.
Errors are always logged.
