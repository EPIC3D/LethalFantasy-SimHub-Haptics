<p align="center">
  <img src="docs/images/logo/simhub_haptics_banner.svg" alt="LethalFantasy SimHub Haptics" width="600">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FEPIC3D%2FLethal-Fantasy-Projects%2Fmain%2Fdownloads.json&query=%24.repos.SimHubHaptics.total&color=green&label=Total%20Downloads" alt="Total Downloads">
  <img src="https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FEPIC3D%2FLethal-Fantasy-Projects%2Fmain%2Fdownloads.json&query=%24.repos.SimHubHaptics.latest&color=blue&label=Latest%20Release" alt="Latest Release Downloads">
</p>

<br>

# LethalFantasy SimHub Haptics

A BepInEx plugin for **LethalFantasy** that turns in-game events into haptic
feedback through **SimHub**. It is built for an 8-motor haptic vest/seat layout
(e.g. HF8) plus one optional bass shaker channel.

The plugin listens to game events with Harmony patches, mixes them into nine
normalized `0..1` channels and streams them to SimHub over UDP
(`127.0.0.1:5000`, 91-byte packet, every 15 ms). SimHub's ShakeIt Motors then
drive the physical motors.

### How it works

```mermaid
flowchart TB
    subgraph GAME["LethalFantasy (game)"]
        EV["Game events<br/>footsteps, growth, hug, pet, lap, impacts..."]
        PL["SimHubTelemetry.dll (BepInEx plugin)<br/>mixes 9 channels, 0..1"]
        EV --> PL
    end
    subgraph SH["SimHub"]
        DEF["LethalFantasy.simdef (game definition)<br/>listens on UDP 5000"]
        FX["ShakeIt Motors Custom Effects<br/>100 * Custom_Haptic..."]
        DEF -- "GameRawData.Custom_*" --> FX
    end
    HW["Haptic vest / seat<br/>8 motors + optional bass shaker"]
    PL -- "UDP 127.0.0.1:5000, every 15 ms" --> DEF
    FX -- "USB" --> HW

    classDef box fill:transparent,stroke:#8b949e,stroke-width:1px
    classDef group fill:transparent,stroke:#8b949e,stroke-width:1px,stroke-dasharray:4 3
    class EV,PL,DEF,FX,HW box
    class GAME,SH group
```

1. **The plugin** runs inside the game and turns game events into nine
   vibration channels (four zones on each side and a bass shaker).
2. **SimHub** receives them through the `LethalFantasy.simdef` game
   definition. Without that definition SimHub may still show the game as
   running, but no signal arrives.
3. **ShakeIt Motors** maps each channel to a physical motor, so you set the
   strength and routing in SimHub.

| Event | What you feel |
| --- | --- |
| Footsteps | A pulse that travels from the seat up the back, biased toward the side the step came from, scaled by size and distance |
| Growth | A rising wave that follows the giantess' actual growth rate and size |
| Heartbeat | Alternating left/right beats while you are held in a hug, following the game's own normal / flustered rhythm |
| Stomp hit, trap explosion, damage, knockback | Directional impact pulses |
| Shrinking and growing back yourself | A light tingle over the whole body |
| Whirlwind lifting you | Waves running up the back, again and again |
| Jump pads in the shrink house | A push from below, and the landing after the flight |
| Falling | Air rushing past, and a landing as hard as the fall |
| Pet (head stroking) | Upper-back motors following the stroking hand between the shoulders |
| Lap | A gentle top-to-bottom caress wave, and a soft breathing swell while resting |
| Foot massage | Whole-body pressure swells; step and crush hits |
| Menu pickup (Akipo, Twins) | A squeeze when picked up and pokes while held |
| Lift / set-down | A G-force feel on the seat when you are lifted or lowered |

Supports **LethalFantasy beta 1.0.2-1.0.3** (and multiple giantesses at once,
e.g. the Twins). Version 1.0.0 targeted Alpha v9.1.0.

Optional: the scenes of the
[Handle With Care](https://github.com/EPIC3D/LethalFantasy-HandleWithCare) mod
(0.10.0 or 0.11.0) are felt as well, and far steps follow the delayed ground
shake of RealityCheck.

**LethalFantasy** is made by **LadyAlice** – support the original game on
[Patreon](https://www.patreon.com/cw/LadyAliceR18). This is an unofficial
fan-made mod and is not affiliated with or endorsed by the game's creator.

> **Disclaimer:** This software is provided "as is", without warranty of any
> kind. Use it at your own risk. The author accepts no responsibility for any
> damage, data loss, game issues or hardware problems (including haptic
> devices) resulting from its use. See [LICENSE](LICENSE) for details.

## Download

Get the ready-to-use package from the
[Releases](../../releases) page. It contains:

- `SimHubTelemetry.dll` – the BepInEx plugin
- `LethalFantasy.simdef` – the SimHub game definition
- `LethalFantasy-HF8.siprofile` – example ShakeIt Motors profile (8-motor effects)
- `simhubhaptics.cfg.example` – optional tuning template
- `INSTALL.md` – the installation guide
- `game-versions.txt` – the game versions the release was tested with

## Installation

See **[docs/INSTALL.md](docs/INSTALL.md)** for the full step-by-step guide,
including the SimHub ShakeIt setup.

Short version:

1. Install **[BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (x64, 5.4.x)** into the LethalFantasy folder and start the game once.
2. Copy `SimHubTelemetry.dll` into `<LethalFantasy>\BepInEx\plugins\`.
3. Import `LethalFantasy.simdef` in SimHub.
4. Import `LethalFantasy-HF8.siprofile` in ShakeIt Motors (or create the two
   Custom Effects by hand) and route the outputs to your motors.

## Free or licensed SimHub?

Both work, and there is nothing to set: the plugin always sends about 64 updates
a second, and SimHub passes on as many as its edition allows.

| | Free | [Licensed](https://www.simhubdash.com/get-a-license/) |
| --- | --- | --- |
| Motor updates a second | 10 | 60 |
| Strength of the effects | Full | Full |
| Average delay | About 60 ms | About 16 ms |

You notice it most in short and moving effects: with the licensed edition the
heartbeat, footsteps, impacts and the waves travelling up the back are sharper and
steadier. Slow ones such as growth, the lap or the foot massage change little.
More in [docs/CONFIGURATION.md](docs/CONFIGURATION.md#simhub-edition).

## Configuration

All strengths, zone gains and timings can be tuned in
`<LethalFantasy>\BepInEx\config\simhubhaptics.cfg`.
See **[docs/CONFIGURATION.md](docs/CONFIGURATION.md)** for every setting and
for a detailed description of how each event is calculated.

## Building from source

Requirements: .NET SDK (any version that can build `netstandard2.1`) and a local
LethalFantasy install **with BepInEx 5** – the build references the game's own
`Assembly-CSharp.dll`, Unity and BepInEx assemblies, which are not part of this
repository.

```powershell
# 1. Tell the build where your game is
Copy-Item GamePath.props.example GamePath.props
#    then edit GamePath.props -> <LethalFantasyDir>

# 2. Build
dotnet build src\SimHubTelemetry\SimHubTelemetry.csproj -c Release

# 3. (optional) Build the release zip into dist\
.\scripts\package.ps1
```

You can also pass the path directly:
`dotnet build src\SimHubTelemetry\SimHubTelemetry.csproj -c Release -p:LethalFantasyDir="D:\Games\LethalFantasy"`

### Repository layout

```
src/SimHubTelemetry/     Plugin source (Plugin.cs, Haptics/*.cs)
simhub/                  SimHub game definition + example ShakeIt profile
config/                  Example tuning config
docs/                    Installation and configuration guides
scripts/package.ps1      Builds the release zip
```

## Notes

- This is an unofficial fan mod and is not affiliated with the LethalFantasy developers.
- No game, Unity, BepInEx or Harmony binaries are included or redistributed;
  they come from your own installation.
- The plugin and the SimHub definition must use the same telemetry signature
  (`0x1AD4446F`). If you change packet fields, update both.

## License

[MIT](LICENSE)

## Support

If you enjoy the game, please support its author, LadyAlice, first:
<https://www.patreon.com/cw/LadyAliceR18>.

If you'd also like to support this mod:

[![ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/E6Z42AUOBQ)
