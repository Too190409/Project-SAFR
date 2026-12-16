# SAFR — Standalone Advanced First Response

**Author:** TooXMorph  
**Target:** Grand Theft Auto V Legacy  
**Runtime:** ScriptHookVDotNet 3 (SHVDN3), .NET Framework 4.8  
**UI:** LemonUI SHVDN3, embedded into the final SAFR assembly

SAFR is a standalone first-response framework for GTA V Legacy. It is designed to provide an LSPDFR-style gameplay framework without depending on Rage Plugin Hook or FiveM.

## Current development status

This repository currently contains the initial SHVDN3 bootstrap and UI integration scaffold. It is **not a playable LSPDFR replacement yet**.

- [x] SHVDN3 project targeting .NET Framework 4.8
- [x] LemonUI SHVDN3 package reference for compilation
- [x] Costura.Fody configuration to embed LemonUI into `SAFR.dll`
- [x] Initial SAFR menu and script lifecycle
- [x] Runtime data-folder bootstrap
- [ ] Character selection and creator (maximum 4 characters)
- [ ] LSPDFR-compatible data readers (schemas must be verified against real source files)
- [ ] Duty, stations, uniforms, inventory, backup and callout systems
- [ ] Traffic stops, pursuits, arrests, dispatch and MDT

## Build

1. Install Visual Studio with the **.NET desktop development** workload.
2. Open `SAFR/SAFR.csproj`.
3. Restore NuGet packages.
4. Build using **Release | x64**.
5. Copy only `SAFR.dll` from the build output into `GTA V/scripts/`.

The build uses LemonUI as a compile-time package and Costura.Fody to embed its managed assembly into `SAFR.dll`. The intention is that users do not need to install `LemonUI.SHVDN3.dll` separately. SHVDN3 itself remains a required game runtime and must be installed normally.

## Install layout

```text
GTA V/
├── ScriptHookV.dll
└── scripts/
    ├── SAFR.dll
    └── SAFR/
        ├── settings.ini
        ├── chars/
        ├── callouts/
        ├── audio/
        ├── Data/
        │   └── Custom/
        └── Logs/
```

The SAFR data directories are created automatically on first launch. Character data will be stored as one file per character, with a hard limit of four character slots.

## Third-party notices

SAFR uses [LemonUI](https://github.com/LemonUIbyLemon/LemonUI), licensed under MIT. See `THIRD-PARTY-NOTICES.md`.

## Important

The first scaffold has not yet been compiled or tested in the user's GTA V installation. Do not treat this initial commit as a release build.
