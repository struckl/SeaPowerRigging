# R.A.T.S. Rigging: the public API (`Rats.Rigging`)

The public parts only grow: one Rigging update reaches every R.A.T.S. mod of every player at once.

| Type | What it is |
|---|---|
| `RigInfo` | a mod's id, name, version, log source and its DLL, made once in the mod's start |
| `RigMod` | one mod's object: `Log`, `Settings`, `Hooks`, `Mission`, `Options`, `Messages`, `Radio`, `Host`, `Quitting`; `Create(info)`, `Start<THost>(bind, declare, steps)` and `StandDown(reason)` (log and Keel's report) |
| `RigLog` | `Info`, `Warn`, `Error`, `Debug` (Debug only with "Verbose log" on) under the mod's log source |
| `RigSettings` | the mod's config file (`File`, `Existed`, `Verbose`, `Enabled`); `Migrate(counter, steps)` for one-time changes; `ImportOnce(file, other cfg, from whom, entries)` takes over another mod's values on the first start |
| `ChangeCounter` | counts changes of a group of entries, `Of(file, ...)` and `AllBut(file, ...)` |
| `RigHooks`, `HookFeature`, `HookStage` | the mod's hooks by feature: `Add`, `IsActive`, `Summary`; `HookFeature.Hook` names a game method and a patch |
| `RigMission` | `Started` and `Ended` events, `InMission`; `Declare(optional)` stands for the two hooks |
| `RigMessages` | a message bottom right the game's way, with links: `Raise(tag, unit, about, text)`, `RaiseLogged(...)` |
| `RigRadio` | the link to R.A.T.S. Radio: `Say(unit, phrase, number)` through Radio Net, `Announce(feature)`, `Runs` (false under Radio 1.x, which stands the mod down), `ImportSettings(file, entries)` from Radio 1.x's config |
| `RatsBus` | the AppDomain keys R.A.T.S. mods meet at: `AddFeature`, `HasFeature`, `ListenOrderCleared`, `TellOrderCleared` |
| `PlayerUnits`, `GameDistance`, `OrderText` | game facts reports need: the player's units, `CommandUnit`, `IsAir`, `IsRtb`; km, nm and bearing; an attack order's weapon and target |
| `RigOptions`, `OptionsBuilder` | a tab in the game's Options menu: `Declare(title, rows)`; header, note, check, choice, slider |
| `Notice.MenuBox`, `Notice.WorkshopItem` | a game message box on the main menu under the mod's name, one at a time over all mods; `WorkshopItem.Get` subscribes, waits for the download with the progress in the box and switches the item on |
| `RigHost` | base of the mod's per-frame object: `Tick`, `OnMissionReady`, `OnMissionEnded`, `Teardown`, `StageTwoReady`, `ReportError` |
| `LayerEntry` | an entry in the map's Layers menu, kept in step with a config entry |
| `GameReflection`, `GameBuild` | facts about the game: `IsDark(palette)`, `NoesisUp()` |
| `RigCore`, `RiggingPlugin` | Rigging itself: its id and version, and its plugin entry |

## One object per mod

Each mod compiles nothing of this in any more. Its start makes one `RigMod`:

```csharp
Mod = RigMod.Create(new RigInfo(Plugin.Guid, Plugin.Name, Plugin.Version, "SeaPowerX", typeof(Plugin).Assembly));
Mod.Start<Host>(Settings.Bind, Hooks.Declare, steps);
```

- The mod keeps the object in a small static class (`Rig`), so code that is not handed it can reach `Rig.Log`, `Rig.Settings` and so on.
- Rigging holds no per-mod state in a static; the registry of mods and the facts about the game are the only statics.
- `RigInfo.ModAssembly` is how the Mod Manager's tick is found: the folder of the mod's DLL, not of Rigging's.

## What Rigging does once for every mod

- Mission start (`MainGameViewModel.OnStart`) and end (`GameMain.OnDestroy`) and the Options menu page's constructor are patched once,
  under Rigging's own Harmony id, and passed on to every mod's object. Each mod's own hooks stay under the mod's Harmony id.
- The notice (a game message box) shows on the main menu while the Rigging Workshop item is not there or not switched on.
