# Custom data

Custom data is loaded from this directory and takes precedence over matching base data entries where an override rule is defined.

## Agency blips

Create `agency.xml` in this folder to add or override agency map locations without editing the base `Data/agency.xml`.

```xml
<Agencies>
  <Agency id="lspd_mission_row" name="Mission Row Police Department" x="441.2" y="-981.9" z="30.7" />
  <Agency id="bcso_sandy" name="Blaine County Sheriff's Office" x="1853.2" y="3689.5" z="34.2" />
</Agencies>
```

- Coordinates must be GTA world X/Y/Z values.
- Each entry requires a name and valid x, y, and z coordinates.
- The `id` identifies an agency. A custom entry with the same ID replaces the base entry.
- You can use attributes or child elements for `id`, `name`, `x`, `y`, and `z`.
- Invalid entries are ignored and written to `Logs/SAFR.log`.

Agency blips are generated when SAFR starts. Restart the script/game after editing the XML.
