# Changelog

## 1.1.1 - 2026-12-28 - messages one after the other, sliders

### For players

- **Two messages of R.A.T.S. mods on the main menu never cover each other**: the next one comes when you close the first
- **Get Rigging says at once when Steam is offline**: before, it waited for a download that could not come
- **Sliders on a mod's Options tab show their handle at full**: the slider was wider than its place, so its right end was cut off

### Under the hood

- `MenuBox` and `WorkshopItem`: a mod's own message on the main menu, and getting a Workshop item from it with one click
  - why: Radio Net tells its players about its new voice item the way Rigging tells about itself; one copy for both
- Parts for the eight mods that came out of R.A.T.S. Radio (Order Queue, Message Links, Unit Roles, RTB Highlight, Why Not, Contact Reports, Fuel Calls, Rescue Calls)
  - why: they share this code; one copy here instead of one in each mod
  - `RigMod.Messages`: messages bottom right with links, raised and logged the same way
  - `RigMod.Radio`: speaks through R.A.T.S. Radio Net, tells it which features run, stands the mod down under Radio 1.x, takes over Radio 1.x settings once
  - `RigMod.StandDown(reason)`: a mod that does nothing for now says why in the log and in Keel's report
  - `RigMission.InMission`, `RigSettings.ImportOnce`, `RatsBus`, `PlayerUnits`, `GameDistance`, `OrderText`
- 1.1.0 was never an item of its own: it came inside Radio Net 2.0.0, without the fix for two messages at once
- `Test-RatsCompat` takes further folders with DLLs a mod uses (`-Also`)
  - why: Radio Net calls Keel Audio, and its package stopped at types the check did not know
- `build/Rats.Reproducible.props`: every mod and Rigging build the same bytes from the same source, SDK and game files
  - why: players can rebuild a release and compare its SHA-256 with the published list
- `global.json` pins the .NET SDK (8.0.423)

## 1.0.1 - 2026-11-22 - shorter notice

- The notice about the Workshop item is shorter: one sentence and three bullets; it says Rigging is just a code library, and the buttons explain themselves.

## 1.0.0 - 2026-11-21 - the shared part of the R.A.T.S. mods as a library of its own

- First version: the skeleton every R.A.T.S. mod used to compile into its own DLL is now one DLL, `SeaPowerRigging.dll`, for the game's current main version.
- One object per mod (`RigMod`) holds a mod's log, settings, hooks, mission events, Options tab and host; nothing of a mod is shared with another.
- Mission start and end and the Options menu page are hooked once for every mod, not once per mod.
- A mod stays off when it is unticked in the game's Mod Manager, as before; the check now reads the mod's own folder.
- The map layer entry keeps only the 3D-globe path.
- A game message box tells players who run the mods on a built-in copy that the Workshop item exists, with "Get Rigging", "Not now" and a tick that keeps it quiet until the next Rigging update.
