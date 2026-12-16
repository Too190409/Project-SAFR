# SAFR Character System

SAFR supports up to **four** saved characters. Each character is stored in an individual XML file named from the character's first and last name, with a short unique ID suffix to avoid filename collisions.

## Data model

- Identity: first name, last name, gender, date of birth, model and agency.
- Heritage: mother, father, third parent and blend values.
- Appearance: 20 face-feature values, 13 head-overlay records, hair and eye color.
- Off-duty clothing: the character's last saved civilian look (the existing Clothing XML element), including all component and prop variations. It is not reset when the player goes off duty.
- Duty uniform: optional agency uniform snapshot in DutyUniform, stored separately so changing or restoring a duty uniform cannot overwrite the civilian outfit.
- Economy: per-character SAFR wallet balance (new characters start with $5,000).
- Profile state (schema v2 data model, within character schema v3): character-owned health, armor, stamina, strength, lung capacity, driving, flying, shooting and wanted-level fields, plus structured inventory item and owned-weapon records.
- Outfit presets: named clothing/prop snapshots stored in the same character XML.

The repository normalizes missing arrays and values when loading older/incomplete files, upgrades older profile documents to schema v3 in memory, validates profile-state ranges and collection limits, rejects invalid identity data, disables XML DTD processing, and writes through a temporary file with a backup to reduce the risk of corrupting a character save. Schema v2 adds independent data containers; it does not yet capture or apply GTA gameplay stats, inventory or weapons in-game. Those runtime adapters are a later implementation stage.

This is SAFR's own character schema. It is not claimed to be an LSPDFR XML schema.

## Player identity model

SAFR characters are **standalone offline freemode characters**, not GTA Online network characters. Each profile has its own SAFR identity, appearance, clothing, wallet, agency and outfit presets in SAFR XML storage. The game ped is changed to `mp_m_freemode_01` or `mp_f_freemode_01`, rather than keeping Michael, Franklin or Trevor's visible model.

Because SAFR runs in GTA V Legacy Story Mode through SHVDN, the active ped still occupies the single-player player slot. GTA's Online session, Rockstar cloud character, multiplayer inventory and online progression are not created or accessed. This is the same broad modding approach used by single-player character frameworks: a freemode player ped plus a separate persistent profile managed by the mod. SAFR must keep its own wallet and profile-owned data instead of relying on protagonist-specific Story Mode values.

The intended behavior is therefore: switch to a freemode ped, load the selected SAFR profile, and apply that profile's saved data. Switching SAFR profiles must never be treated as switching between Franklin, Michael and Trevor.


## In-game character creator

The current editor opens after a character is created or selected. It switches the player to the gender-appropriate GTA freemode model, starts a scripted preview camera, and applies edits immediately.

The root creator menu is split into three LemonUI native submenus: **Heritage**, **Face & Overlays**, and **Hair & Eyes**. Save and Cancel remain on the root menu. New characters keep the default freemode outfit; clothing and props are changed at the in-world clothing stores.

The editor currently exposes:
- Heritage parent presets and shape/skin blend values.
- All 20 facial feature indices.
- Head-overlay style and opacity.
- Hair drawable, hair color, highlight and eye color.

Controls are menu actions that cycle values forward or backward; continuous analog sliders and dedicated visual category panels are not implemented yet. The clothing-store system is separate from the character creator. It captures all 12 clothing components and 8 prop slots for outfit purchases and presets.

Changes are written only when **Save Character** is selected. **Cancel** reloads the last saved XML appearance. The creator camera and player freeze state are cleaned up when the creator closes or SAFR aborts.

## Clothing stores and outfit presets

The 14 standard vanilla clothing stores are active interaction points. Approach a store and press **E** to open its LemonUI menu:

- **Buy Clothing** opens the preview editor. Clothing components and props are edited in separate submenus, with live preview. Purchase commits the current look for $50 per changed clothing component and $25 per changed prop and deducts the amount from the selected character's SAFR wallet.
- **Save Clothing** stores the current worn outfit under a unique name.
- **Update Clothing** opens the saved preset list. Choose **Wear Outfit** to apply one, or **Update From Current Outfit** to replace it. Buy the replacement look first, then update the preset.
- **Delete Clothing** asks for the literal confirmation DELETE before removing a preset.

Presets are character-specific and persist in the character XML. The shop editor restores the previous look if the user cancels or closes the preview menu without purchasing. The editor currently uses native menu actions to cycle drawable and texture indices; visual thumbnails, branded item catalogs and store-tier pricing remain future polish work. Saved presets can be worn from the Update Clothing preset actions.

## Duty and off-duty clothing separation

Each character's Agency field can be assigned from the loaded LSPDFR agency definitions through Character Management. Changing agency clears the saved duty uniform so an old agency uniform is not carried into the new agency. The character XML element Clothing is the persistent off-duty/civilian outfit. DutyUniform stores the separate duty outfit. On the first shift, if DutyUniform is absent, SAFR initializes it as a copy of the currently worn civilian outfit; this is a safe fallback, not an agency-issued uniform catalog. On Duty applies DutyUniform, while Off Duty restores Clothing. Clothing-store purchases and Wear Outfit preset actions write only to the currently active outfit slot, so on-duty edits cannot overwrite civilian clothing and off-duty edits cannot overwrite the duty uniform. Ending a shift snapshots the final duty outfit. Duty status itself is session-scoped and resets on script/game restart; the saved outfits persist. Older character XML files without DutyUniform remain valid and receive the initial copy only when the first duty shift starts. Agency uniforms are loaded from LSPDFR Outfit XML files in Data/outfits.xml and Data/Custom/outfits*.xml. The Locker point lists only the active character's agency-compatible variations for their gender, supports LSPDFR Base inheritance, and saves a selected uniform into DutyUniform. SAFR does not install EUP assets; the clothing pack and its drawable IDs must already exist in GTA V Legacy.
