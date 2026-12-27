# Changelog

## 1.3.1 – Compatibility with Handle With Care and RealityCheck

For **LethalFantasy beta 1.0.3** (1.0.2 also works). Tested with SimHub 9.13.15.
No SimHub profile or `.simdef` change is needed; existing config files keep
working (new keys are added with defaults).

- Optional support for the **Handle With Care** mod (0.10.0 or 0.11.0): its own
  scenes are now felt as well. Newer versions of the mod report them through signals
  made for haptics plugins; for 0.10.0 they are read directly. Without the mod nothing
  changes. New section `[Haptics - Handle With Care]` with one strength per group.
- Fixed: with the *RealityCheck* mod and its `QuakeDelay` on, far steps were felt twice,
  when the foot landed and again when the shake arrived. Now they are felt once, with the
  shake. Steps that another mod keeps from shaking the ground are no longer felt either.
- Docs: what SimHub's free and licensed editions make of the effects.

## 1.3.0

For **LethalFantasy beta 1.0.3** (1.0.2 also works). Tested with SimHub 9.13.8.
No SimHub profile or `.simdef` change is needed; existing config files keep
working (new keys are added with defaults).

- Bass Shaker: the heartbeat (while held in a hug) and impacts (stomp hit, trap explosion, damage,
  knockback) now also drive the Bass Shaker channel. New settings `[Haptics - Heartbeat] BassGain`
  (default 0.45) and `[Haptics - Impacts] BassGain` (default 0.70). Not tested on hardware yet.
- New `[Haptics - Bass Shaker]` section: one on/off switch per event (`Footsteps`, `Growth`, `Lift`,
  `FootMassage`, `Heartbeat`, `Impacts`, all on by default), e.g. to feel only footsteps on the shaker.
  The motors are not affected.
- Fixed: motors kept vibrating at their last value while the ESC pause menu was
  open. They are now held at zero while paused, and pulses, waves and timers
  continue where they stopped when the game resumes.
- Docs: new troubleshooting section in INSTALL.md for when SimHub shows the
  game as running but no signal arrives (moved, deleted or regenerated
  `.simdef`).

## 1.2.0

For **LethalFantasy beta 1.0.2**. No SimHub profile or `.simdef` change is
needed; existing config files keep working (new keys are added with defaults).

- New: **Pet** – head stroking on the two upper-back motors, following the
  stroking hand and gliding between the left and right shoulder.
- New: **Lap** – the caressing hand becomes a gentle top-to-bottom wave over the
  whole body; while resting in the lap (e.g. during dialogue) a soft breathing
  swell keeps the presence noticeable.
- New: **Foot massage** – whole-body pressure that swells and fades with the
  foot's motion; foot-massage steps hit harder with the requested level, and the
  crush gives a strong hit.
- New: **Menu pickup** (Akipo and the Twins) – a short squeeze when picked up,
  and pokes from the other hand while held.
- New: **Lift / set-down** – a G-force feel, mostly on the seat, when an
  interaction lifts or lowers you (lap, hug, menu pickup, foot massage).
  Scene-fade jumps and menu camera moves are filtered out.
- New: all motors are zeroed immediately on game exit and on every scene change
  (restart, return to lobby, main menu).
- New: `[Haptics - Interactions]` settings section.

## 1.1.0

Updated for **LethalFantasy beta 1.0.2**.

- Fixed: build/runtime compatibility with beta 1.0.2 – stomp hits now read the
  giantess position through the new `IArmature` interface.
- Fixed: heartbeat never fired – the game renamed `heartbeatLupDup` to
  `_heartbeatLupDup` (both names are now supported).
- New: heartbeat for the **Animation** hug (no dialogue). It starts when you are
  close to the giantess' heartbeat, not while you are still on the ground.
- Changed: heartbeat start delay is 4 s for the Interaction hug and 1 s for the
  Animation hug; it stops about 1 s after release (was 10 s).
- New: support for several giantesses at once (Twins) – growth uses the
  strongest current growth and only the nearest active heartbeat drives beats.
- Build: game path is configured via `GamePath.props`; no game binaries are
  referenced by absolute path or copied to the output.

## 1.0.0

Initial release for LethalFantasy Alpha v9.1.0: footsteps, growth, heartbeat
(Interaction hug), stomp, trap, damage and knockback haptics for an 8-motor
layout plus a bass shaker channel.
