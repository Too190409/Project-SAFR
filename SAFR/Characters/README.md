# SAFR Character System

SAFR supports up to **four** saved characters. Each character is stored in an individual XML file named from the character's first and last name, with a short unique ID suffix to avoid filename collisions.

## Data model

- Identity: first name, last name, gender, date of birth, model and agency.
- Heritage: mother, father, third parent and blend values.
- Appearance: 20 face-feature values, 13 head-overlay records, hair and eye color.
- Clothing: current component and prop variations.
- Economy: per-character SAFR wallet balance (new characters start with $5,000).
- Outfit presets: named clothing/prop snapshots stored in the same character XML.

The repository normalizes missing arrays and values when loading older/incomplete files, rejects invalid identity data, disables XML DTD processing, and writes through a temporary file with a backup to reduce the risk of corrupting a character save.

This is SAFR's own character schema. It is not claimed to be an LSPDFR XML schema.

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
