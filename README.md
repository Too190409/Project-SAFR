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
- [x] LSPDFR-compatible agency and station XML readers with metadata/loadout parsing
- [x] Clothing-store proximity interaction at the 14 standard vanilla shops
- [x] Clothing/prop preview, purchase, character wallet and XML outfit presets
- [x] Save, update and delete outfit presets per character
- [x] Clothing-store map blips for all 14 vanilla stores
- [x] LSPDFR-compatible agency and station XML readers for agency map blips
- [ ] Clothing thumbnail previews, branded item catalogs and store-tier pricing
- [x] Stage 1 station On Duty, Locker and Armory proximity-point recognition
- [x] Stage 2 duty start/end flow at configured station On Duty points
- [x] Session-scoped duty state with character-switch protection
- [x] Independent civilian and duty outfit application and persistence
- [x] Clothing-store purchases and outfit presets routed to the active duty/off-duty outfit
- [x] Per-character agency selection from LSPDFR agency XML
- [x] LSPDFR/EUP uniform catalog loading, gender and agency filtering, Base inheritance, and station locker selection
- [x] Initial LSPDFR inventory catalog and station armory loadout issuing/persistence
- [x] Initial agency garage vehicle spawning from configured station garage coordinates
- [x] On-demand agency backup unit spawning from `RespondsAsBackup` loadouts (initial implementation)
- [x] Initial playable Suspicious Person callout with dispatch notification, suspect blip, compliance/detention stages and cancellation
- [ ] Full callout pool, dispatch queue, varied scenarios and persistent incident records
- [ ] Traffic stops, pursuits, arrests, dispatch and MDT
- [x] CI regression tests for agency/station XML, character persistence, duty profiles, uniforms and inventory catalogs
- [x] .NET Framework 4.8 Release build in GitHub Actions
- [ ] GTA V runtime testing

## Build

1. Install Visual Studio with the **.NET desktop development** workload.
2. Open `SAFR/SAFR.csproj`.
3. Restore NuGet packages.
4. Build using **Release | x64**.
5. Copy `SAFR.dll` and `LemonUI.SHVDN3.dll` from `SAFR/bin/Release/net48/` into `GTA V/scripts/`.
6. Copy the generated `LSPDFR/` data folder from the same build output into `GTA V/scripts/` if you do not already have `GTA V/LSPDFR/data/`. The real installed LSPDFR data directory takes precedence.

The build references LemonUI as a compile-time package and copies its runtime assembly beside `SAFR.dll`. It also packages the repository's LSPDFR XML compatibility data under `LSPDFR/data`. Install `LemonUI.SHVDN3.dll` in `GTA V/scripts/` alongside `SAFR.dll`. SHVDN3 itself remains a required game runtime and must be installed normally. SAFR does not bundle or embed LemonUI. Use a clean GTA V Legacy Story Mode session for the first test; this development build is not intended for GTA Online.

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
        ├── Data/                 (legacy fallback only)
        └── Logs/
    └── LSPDFR/
        └── data/                 (bundled LSPDFR compatibility XML)
            ├── agency.xml
            ├── stations.xml
            ├── outfits.xml
            ├── inventory.xml
            └── custom/
                └── *.xml
```

The SAFR data directories are created automatically on first launch. Character data is stored as one XML file per character, named using the character's name plus a unique suffix. The character service enforces a maximum of four saved characters.

## Clothing stores

SAFR registers interaction points at the 14 standard vanilla Binco, Discount Store, Suburban and Ponsonbys locations. Walk to a store counter and press **E**. The store menu contains **Buy Clothing**, **Save Clothing**, **Delete Clothing** and **Update Clothing**. Clothing and props preview on the freemode ped, and the initial implementation charges **$50 for each changed clothing component and $25 for each changed prop** from the SAFR character wallet (new characters start with $5,000). This is a SAFR-owned wallet because SHVDN's built-in `Player.Money` only supports the three story protagonists, not the freemode character models used by SAFR.

Store prices and interaction range can be adjusted in `scripts/SAFR/settings.ini` under `[Clothing]`: `StartingCash`, `ComponentPrice`, `PropPrice`, and `InteractionRadius`. SAFR creates a default settings file automatically if one is missing.

Outfit presets are stored inside each character XML file. Buy Clothing previews components and props; Purchase Outfit commits the current appearance and charges $50 for each changed clothing component and $25 for each changed prop. Save Clothing stores a named preset. Update Clothing opens saved presets with **Wear Outfit** and **Update From Current Outfit** actions. Delete Clothing removes the selected preset. Clothing editing has intentionally been moved out of Character Creator so new officers begin in the default freemode outfit.

Store interaction coordinates are based on [GTATools' business location database](https://gtatools.net/tools/maps/business-location-db) and [GTA PRO's clothing-store list](https://gtapro.io/gta5/clothing-stores); locations are approximate interaction points and need in-game positioning validation.


## LSPDFR agency and station data

SAFR uses the repository's bundled `lspdfr/data` XML as its compatibility source. It first prefers `GTA V/LSPDFR/data` when a local LSPDFR installation exists, then `GTA V/scripts/LSPDFR/data` shipped beside SAFR, and finally the legacy `GTA V/scripts/SAFR/Data` fallback. The build copies the repository's XML data into its output. Agency, station, uniform and inventory catalogs therefore consume the existing LSPDFR base and `custom/*.xml` files instead of requiring a second hand-maintained SAFR copy. Agency references use `ScriptName`; custom agency/station definitions with the same `ScriptName` override base entries in deterministic filename order.

The station parser retains LSPDFR fields including GaragePosition, GarageSpawnPosition, DropOffPosition, AmbientSpawns, camera offsets and prison-bus coordinates. SAFR extensions `LockerPosition` and `ArmoryPosition` define optional interaction points. `Position` is always the SAFR On Duty point. Missing optional fields remain absent; SAFR never guesses coordinates. The bundled LSPDFR station XML remains the source of truth. SAFR-specific Locker and Armory points are optional extensions; absent coordinates are not fabricated.

## Character data

See [SAFR/Characters/README.md](SAFR/Characters/README.md) for the current SAFR-owned XML data model and persistence behavior. This schema is not claimed to be identical to LSPDFR's private/internal data formats; compatibility will be implemented only after the target source schemas are verified.

## Third-party notices

SAFR uses [LemonUI](https://github.com/LemonUIbyLemon/LemonUI), licensed under MIT. See `THIRD-PARTY-NOTICES.md`.

## First in-game test

1. Install Script Hook V and a compatible ScriptHookVDotNet 3 nightly build for your GTA V Legacy version.
2. Copy `SAFR.dll` and `LemonUI.SHVDN3.dll` into `GTA V/scripts/`. Keep the bundled `LSPDFR/data/` folder beside the scripts folder as shown above, unless you already have a complete installed `GTA V/LSPDFR/data/`.
3. Start Story Mode and wait for the SAFR initialization message/log. Press **F10** to open SAFR.
4. Create or select a character, assign an agency, then visit one of that agency's configured station On Duty points and press **E**.
5. While on duty, press **F7** (or select **Start Test Callout**) to start the initial **Suspicious Person** scenario. Follow the suspect blip. Within 3 metres, press **E** once to make the suspect comply, then press **E** again to complete detention. Press **F8** to cancel the active callout.
6. Press **F9** to request the agency backup unit. Visit configured station Armory/Garage points to test those systems.

For the first pass, test in Story Mode with no other police framework active. This callout is a controlled smoke-test scenario, not a finished dispatch/callout library. Report the exact point of failure and attach `scripts/SAFR/Logs/SAFR.log` if an interaction does not work. Never treat a successful CI build as proof that GTA runtime behavior has been validated.

## Regression tests and CI

Every code change must pass the .NET 8 regression test executable in `SAFR.Tests` and the .NET Framework 4.8 Release build before it is considered complete. GitHub Actions also uploads the compiled SAFR and LemonUI assemblies. A successful CI build verifies tests and compilation, not in-game behavior; GTA V runtime testing remains a separate validation step.

Stage 1 covers LSPDFR agency/station data parsing, agency map blips, clothing-store blips and station proximity-point recognition. Stage 2 adds station-based On Duty/Off Duty transitions, session-scoped duty state, separate persistent civilian/duty outfits, clothing-store routing by duty status, and LSPDFR/EUP uniform selection at station Locker points. The uniform catalog reads outfits.xml and outfits*.xml, filters by agency and gender, and resolves LSPDFR Base inheritance. If a character has no DutyUniform yet, the first shift initializes it from the current civilian outfit; the player can then select an agency uniform in the locker or customize and purchase a duty outfit at a clothing store. Stage 3 currently includes initial armory inventory issuing, garage vehicle spawning and an on-demand backup unit request (F9 or the SAFR main menu). Backup uses the active agency's first loadout marked `RespondsAsBackup`, applies the referenced LSPDFR/EUP clothing variation when it can be resolved, and issues the inventory named on each ped (falling back to the agency inventory). It remains an initial gameplay implementation and still needs in-game validation and refinement for road-aware pathfinding, spawn safety and more advanced backup behavior. Callout generation, dispatch lifecycle, traffic stops, pursuits, arrests and MDT remain future work. SAFR remains a development project, not a release build.
