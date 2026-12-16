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
- [x] Character creator organized into Heritage, Face & Overlays, and Hair & Eyes submenus
- [x] Character clothing editing separated into dedicated clothing stores
- [x] Live freemode ped preview camera
- [x] Heritage, facial features, head overlays, hair and eye color editing
- [x] Clothing and prop editing moved into dedicated in-world stores
- [x] Immediate appearance preview and XML save/cancel flow
- [x] Drawable/texture selection bounded by the current ped variation counts
- [ ] GTA Online-style visual heritage/face panels, fine-grained left/right sliders and creator polish
- [ ] LSPDFR-compatible data readers (schemas must be verified against real source files)
- [x] Clothing-store proximity interaction at the 14 standard vanilla shops
- [x] Clothing/prop preview, purchase, character wallet and XML outfit presets
- [x] Save, update and delete outfit presets per character
- [x] Clothing-store map blips for all 14 vanilla stores
- [x] LSPDFR-compatible agency and station XML readers for agency map blips
- [ ] Clothing thumbnail previews, branded item catalogs and store-tier pricing
- [ ] Duty, stations, uniforms, inventory, backup and callout systems
- [ ] Traffic stops, pursuits, arrests, dispatch and MDT
- [ ] Build verification and in-game testing

## Build

1. Install Visual Studio with the **.NET desktop development** workload.
2. Open `SAFR/SAFR.csproj`.
3. Restore NuGet packages.
4. Build using **Release | x64**.
5. Copy both `SAFR.dll` and `LemonUI.SHVDN3.dll` from `SAFR/bin/Release/net48/` into `GTA V/scripts/`.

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
        │   ├── agency.xml
        │   ├── stations.xml
        │   └── Custom/
        │       ├── agency_*.xml
        │       └── stations_*.xml
        └── Logs/
```

The SAFR data directories are created automatically on first launch. Character data is stored as one XML file per character, named using the character's name plus a unique suffix. The character service enforces a maximum of four saved characters.

## Clothing stores

SAFR registers interaction points at the 14 standard vanilla Binco, Discount Store, Suburban and Ponsonbys locations. Walk to a store counter and press **E**. The store menu contains **Buy Clothing**, **Save Clothing**, **Delete Clothing** and **Update Clothing**. Clothing and props preview on the freemode ped, and the initial implementation charges **$50 for each changed clothing component and $25 for each changed prop** from the SAFR character wallet (new characters start with $5,000). This is a SAFR-owned wallet because SHVDN's built-in `Player.Money` only supports the three story protagonists, not the freemode character models used by SAFR.

Store prices and interaction range can be adjusted in `scripts/SAFR/settings.ini` under `[Clothing]`: `StartingCash`, `ComponentPrice`, `PropPrice`, and `InteractionRadius`. SAFR creates a default settings file automatically if one is missing.

Outfit presets are stored inside each character XML file. Buy Clothing previews components and props; Purchase Outfit commits the current appearance and charges $50 for each changed clothing component and $25 for each changed prop. Save Clothing stores a named preset. Update Clothing opens saved presets with **Wear Outfit** and **Update From Current Outfit** actions. Delete Clothing removes the selected preset. Clothing editing has intentionally been moved out of Character Creator so new officers begin in the default freemode outfit.

Store interaction coordinates are based on [GTATools' business location database](https://gtatools.net/tools/maps/business-location-db) and [GTA PRO's clothing-store list](https://gtapro.io/gta5/clothing-stores); locations are approximate interaction points and need in-game positioning validation.


## Agency map blips

SAFR uses the LSPDFR 0.4 XML layout. Agency definitions are read from `Data/agency.xml` and matching `Data/Custom/agency*.xml` files. Station locations and coordinates are read from `Data/stations.xml` and matching `Data/Custom/stations*.xml` files. The station's `Agency` value is matched to the agency's `ScriptName`; each station blip uses the station's `Name` and `Position`. Custom entries with the same `ScriptName` override base entries.

This separation follows LSPDFR's schema: `agency.xml` defines the organization, while `stations.xml` defines station `Position` and `Heading`. SAFR accepts the standard comma-separated XYZ Position string, including LSPDFR's optional `f` suffix. See `SAFR/Data/Custom/README.md` for examples.

## Character data

See [SAFR/Characters/README.md](SAFR/Characters/README.md) for the current SAFR-owned XML data model and persistence behavior. This schema is not claimed to be identical to LSPDFR's private/internal data formats; compatibility will be implemented only after the target source schemas are verified.

## Third-party notices

SAFR uses [LemonUI](https://github.com/LemonUIbyLemon/LemonUI), licensed under MIT. See `THIRD-PARTY-NOTICES.md`.

## Validation status

The repository changes have been committed, but the project has not yet been compiled with the target Visual Studio/SHVDN toolchain or tested in GTA V. The creator is an early functional editor: values are changed through forward/backward menu actions rather than continuous analog sliders, and camera framing/appearance ranges still require in-game validation. A Windows GitHub Actions build workflow has been added, but no successful build result has been confirmed yet. Treat the current branch as development source, not a playable release.
