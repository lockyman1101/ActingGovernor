# Acting Governor

[中文说明](README.zh-CN.md)

A single-player mod for Mount & Blade II: Bannerlord 1.5.7.125802. An ungoverned player-clan town or castle receives a clanless wanderer with 75–100 Steward skill, paid 25 denars per day. Deputies use the vanilla governor slot and do not occupy a clan member or companion slot.

Dismiss a deputy in the vanilla governor menu to retire them. A new deputy can arrive at the next hourly check if the fief still qualifies. A siege or a travelling official governor blocks recruitment. Losing a fief ends its deputy's employment. Regaining it makes it eligible again.

## Install and roll back

1. Keep a separate save from before enabling the mod. Exit the game.
2. Extract the release ZIP into the game directory. Check that `Modules/ActingGovernor/SubModule.xml` exists. Load Bannerlord.Harmony (tested library version 2.4.2) before Acting Governor.
3. To roll back, disable Acting Governor, remove its module folder, and load your pre-mod save. Upgrade from 0.2 on a copy. For campaigns that used the first release, use a pre-mod backup or a new campaign. Its older records cannot identify all generated heroes.

## Build and test

With the .NET 8 SDK, run these commands from the repository root:

```sh
dotnet build ActingGovernor -c Release
dotnet run --project Tests
```

The DLL is under `ActingGovernor/bin/Release/net472/`. The project restores exact-version metadata-only Bannerlord references and Harmony from NuGet. The release contains only the module DLL, manifest and instructions. Improved Garrisons is optional.

The owner reported 0.3 working in game. The automated suite uses campaign doubles and the real Harmony library. It covers 25 repeated dismissals, hourly replacements, wages, fief loss and recovery, travelling governors and save-state restoration. Full War Sails and Improved Garrisons compatibility has not been independently tested.
