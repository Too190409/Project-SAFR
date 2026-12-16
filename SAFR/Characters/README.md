# SAFR Character System

SAFR supports up to **four** saved characters. Each character is stored in an individual XML file named from the character's first and last name, with a short unique ID suffix to avoid filename collisions.

## Data model

- Identity: first name, last name, gender, date of birth, model and agency.
- Heritage: mother, father, third parent and blend values.
- Appearance: 20 face-feature values, 13 head-overlay records, hair and eye color.
- Clothing: component variations and prop variations.

The repository normalizes missing arrays and values when loading older/incomplete files, rejects invalid identity data, disables XML DTD processing, and writes through a temporary file with a backup to reduce the risk of corrupting a character save.

This is SAFR's own character schema. It is not claimed to be an LSPDFR XML schema.

## In-game character creator

The current editor opens after a character is created or selected. It switches the player to the gender-appropriate GTA freemode model, starts a scripted preview camera, and applies edits immediately.

The root creator menu is split into four LemonUI native submenus: **Heritage**, **Face & Overlays**, **Hair & Eyes**, and **Clothing & Props**. Save and Cancel remain on the root menu.

The editor currently exposes:
- Heritage parent presets and shape/skin blend values.
- All 20 facial feature indices.
- Head-overlay style and opacity.
- Hair drawable, hair color, highlight and eye color.
- Clothing component drawable/texture and prop drawable.

Controls are menu actions that cycle values forward or backward; continuous analog sliders and dedicated visual category panels are not implemented yet. Clothing components that have not been edited use a `Drawable` value of `-1`, preserving the default freemode outfit. Prop slots also use `-1` to mean no prop.

Changes are written only when **Save Character** is selected. **Cancel** reloads the last saved XML appearance. The creator camera and player freeze state are cleaned up when the creator closes or SAFR aborts.
