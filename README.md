# Stationeers Lock and Nudge Mod

Lock the construction hologram in place, then nudge it exactly where you want it. Written in C# using Harmony.

## Requirements
* BepInEx 5
* StationeersLaunchPad

## Installation
Subscribe to [Lock And Nudge Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=3680849815) on Steam.

## How to Use
While placing something:

* **Lock or unlock:** `H`
* **Nudge horizontally:** arrow keys
* **Nudge vertically:** `Left Shift` + `Up`/`Down`
* **Rotate:** the game's rotation keys keep working while locked

## Settings
Edit `BepInEx/config/com.LockAndNudge.mod.cfg`:

| Setting | What it does |
| --- | --- |
| Keybinds | All lock and nudge keys |
| `VerticalModifier` | Key held for vertical nudging. If set to `None`, give `NudgeUp` and `NudgeDown` their own keys. |
| `UseDynamicGrid` | Step by the item's grid size (default), or always 0.5 m |
| `MaxNudgeDistance(Meters)` | Default 3. `0` disables nudging, `-1` removes the limit. |

## Building from Source
Set `GamePath` in the `.csproj` to your Stationeers folder, then run `dotnet build`.
