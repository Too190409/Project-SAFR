# SAFR — Standalone Advanced First Response

**Author:** TooXMorph  
**Target:** Grand Theft Auto V Legacy  
**Runtime:** ScriptHookVDotNet 3 (SHVDN3), .NET Framework 4.8  
**UI:** LemonUI SHVDN3 (external runtime dependency)

SAFR is a standalone first-response framework for GTA V Legacy. It is designed to provide an LSPDFR-style gameplay framework without depending on Rage Plugin Hook or FiveM.

## Development status

SAFR is under active development and is **not a release build**.

- [x] SHVDN3 project targeting .NET Framework 4.8
- [x] LemonUI SHVDN3 package reference for compilation
- [x] LemonUI configured as an external runtime dependency
- [x] Initial SAFR menu and script lifecycle
- [x] Runtime data-folder bootstrap and file logger
- [x] Character XML model, validation, normalization and persistence repository
- [x] Four-character hard limit in the character service
- [x] Basic character menu with create/select flow and keyboard name input
- [x] Freemode appearance application layer for saved face, hair, overlay and clothing data
- [x] Character creator menu integrated with character create/select flow
- [x] Character creator organized into Heritage, Face & Overlays, Hair & Eyes, and Clothing & Props submenus
- [x] Live freemode ped preview camera
- [x] Heritage, facial features, head overlays, hair, eye color, clothing and prop editing
- [x] Immediate appearance preview and XML save/cancel flow
- [x] Drawable/texture selection bounded by the current ped variation counts
- [ ] GTA Online-style visual heritage/face panels, fine-grained left/right sliders and creator polish
- [ ] LSPDFR-compatible data readers (schemas must be verified against real source files)
- [ ] Duty, stations, uniforms, inventory, backup and callout systems
- [ ] Traffic stops, pursuits, arrests, dispatch and MDT
- [ ] Build verification and in-game testing

## Build

1. Install Visual Studio with the **.NET desktop development** workload.
2. Open `SAFR/SAFR.csproj`.
3. Restore NuGet packages.
4. Build using **Release | x64**.
5. Copy both `SAFR.dll` and `LemonUI.SHVDN3.dll` from `SAFR/bin/Release/` into `GTA V/scripts/`.

The build references LemonUI as a compile-time package and copies its runtime assembly beside `SAFR.dll`. Install `LemonUI.SHVDN3.dll` in `GTA V/scripts/` alongside `SAFR.dll`. SHVDN3 itself remains a required game runtime and must be installed normally. SAFR does not bundle or embed LemonUI.

## Install layout

```text
GTA V/
├── ScriptHookV.dll
└── scripts/
    ├── SAFR.dll
    ├── LemonUI.SHVDN3.dll
    └── SAFR/
        ├── settings.ini
        ├── chars/
        ├── callouts/
        ├── audio/
        ├── Data/
        │   └── Custom/
        └── Logs/
```

The SAFR data directories are created automatically on first launch. Character data is stored as one XML file per character, named using the character's name plus a unique suffix. The character service enforces a maximum of four saved characters.

## Character data

See [SAFR/Characters/README.md](SAFR/Characters/README.md) for the current SAFR-owned XML data model and persistence behavior. This schema is not claimed to be identical to LSPDFR's private/internal data formats; compatibility will be implemented only after the target source schemas are verified.

## Third-party notices

SAFR uses [LemonUI](https://github.com/LemonUIbyLemon/LemonUI), licensed under MIT. See `THIRD-PARTY-NOTICES.md`.

## Validation status

The repository changes have been committed, but the project has not yet been compiled with the target Visual Studio/SHVDN toolchain or tested in GTA V. The creator is an early functional editor: values are changed through forward/backward menu actions rather than continuous analog sliders, and camera framing/appearance ranges still require in-game validation. A Windows GitHub Actions build workflow has been added, but no successful build result has been confirmed yet. Treat the current branch as development source, not a playable release.
