# SAFR Clothing Stores

The clothing system is separate from Character Creator. New characters use the default freemode outfit, and players change clothing and props at in-world shops.

## Store interaction

- Walk within the interaction radius of a supported vanilla clothing shop.
- Press **E** to open the store menu.
- The menu provides **Buy Clothing**, **Save Clothing**, **Delete Clothing**, and **Update Clothing**.

The current catalog contains the 14 standard vanilla Binco, Discount Store, Suburban and Ponsonbys branches. Shops are available to an active SAFR character both on duty and off duty; duty status does not gate clothing-store interaction. The interaction coordinates are approximate shop-floor points and should be validated in-game.

## Purchase and wallet

The values are configurable in `scripts/SAFR/settings.ini` under `[Clothing]`:

```ini
[Clothing]
StartingCash=5000
ComponentPrice=50
PropPrice=25
InteractionRadius=2.0
```

`StartingCash` applies to newly created characters. `ComponentPrice` and `PropPrice` are charged for each changed component or prop when the player confirms a purchase. `InteractionRadius` controls how close the player must be to a shop interaction point.

The initial implementation charges **$50 for each changed clothing component and $25 for each changed prop**. Each SAFR character has a separate persistent wallet; newly created characters start with **$5,000**. This is intentionally independent of SHVDN's built-in `Player.Money`, which only supports Michael, Franklin and Trevor rather than SAFR's freemode player models.

The editor previews all 12 ped clothing components and 8 prop slots. The player can cancel to restore the original look, or purchase to save the new look as the character's persistent civilian/off-duty clothing. This is the last worn off-duty outfit and is kept separate from the optional agency duty uniform.

## Outfit presets

Presets are stored inside the character XML document:

- **Save Clothing** captures the currently worn components and props under a unique name.
- **Update Clothing** opens the saved preset list. Select a preset to either wear it or replace it with the currently worn outfit. Recommended update flow: buy the replacement outfit first, then update the preset.
- **Delete Clothing** requires typing DELETE to confirm removal.

## Current limitations

- The editor uses a category-based LemonUI menu: each clothing component and prop slot has its own submenu with previous/next style and texture controls. Each clothing component also has a reset action, and accessory slots can be cleared individually.
- The editor previews changes live on the player ped and opens a dedicated scripted showroom camera focused on the character. The player ped is frozen while previewing; the camera and freeze state are cleaned up after purchase, cancel, or script shutdown. Purchase commits the result, while cancel restores the captured outfit.
- Pricing is not yet tied to individual garment categories, brands, or store tiers.
- Saved outfit selection is available under Update Clothing; a dedicated wardrobe screen and visual thumbnails remain future polish work.
- A dedicated showroom camera, item thumbnails, and a visual grid/catalog are not implemented yet; these require a separate presentation layer beyond the current native menu.
- Store interaction points and camera presentation still need in-game validation.

## Coordinate references

The initial store coordinates were compiled from the community business-location database and the GTA V clothing-store index:
- https://gtatools.net/tools/maps/business-location-db
- https://gtapro.io/gta5/clothing-stores
