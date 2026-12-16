# Custom data

This folder is retained only as a legacy fallback for older SAFR installs. The active compatibility data is the existing repository folder `lspdfr/data`, especially `lspdfr/data/custom`. SAFR now prefers an installed `GTA V/LSPDFR/data`, then the bundled `GTA V/scripts/LSPDFR/data`. Keep original LSPDFR filenames and XML structure there; do not duplicate the same files into this legacy folder.

## Agency definitions

Agency definitions use the LSPDFR `agency.xml` schema. SAFR reads `ScriptName`, `Name`, and `ShortName` to associate stations with their agency.

```xml
<Agencies>
  <Agency>
    <Name>Blaine County Sheriff's Office</Name>
    <ShortName>BCSO</ShortName>
    <ScriptName>bcso</ScriptName>
    <Inventory>default</Inventory>
    <Loadout>
      <Name>Patrol Unit</Name>
      <Vehicles>
        <Vehicle>sheriff</Vehicle>
      </Vehicles>
      <Peds>
        <Ped>s_m_y_sheriff_01</Ped>
      </Peds>
      <NumPeds min="1" max="1" />
    </Loadout>
  </Agency>
</Agencies>
```

## Agency station map blips

Station coordinates follow the LSPDFR `stations.xml` schema, not the agency definition schema. Put stations in `stations.xml` or in suffixed files such as `stations_eupfr.xml`. SAFR reads each station's `Name`, `Agency`, `ScriptName`, and `Position`, then creates a map blip at the XYZ position.

```xml
<Stations>
  <Station>
    <Name>Sandy Shores Sheriff's Office</Name>
    <Agency>bcso</Agency>
    <ScriptName>sandy_bcso</ScriptName>
    <Position>1853.2f, 3689.5f, 34.2f</Position>
    <Heading>180</Heading>
  </Station>
</Stations>
```

- Coordinates are GTA world X/Y/Z values in the LSPDFR `Position` element.
- The optional trailing `f` suffix used by LSPDFR files is accepted.
- A custom station with the same `ScriptName` overrides the base station.
- Custom agency definitions with the same `ScriptName` override the base agency definition.
- Agency references are matched using `ScriptName`.
- Invalid station positions are skipped and written to `Logs/SAFR.log`.

Blips are generated at SAFR startup. Restart the script/game after editing XML files.


## Agency uniforms (LSPDFR / EUP)

SAFR reads the official LSPDFR 0.4 Outfit XML structure from `lspdfr/data/outfits.xml` and `lspdfr/data/custom/outfits*.xml`. The repository already contains the EUP files, including LSPD, LSSD, BCSO, FIB and other agency outfits. SAFR consumes these files in place; no manual copying into this legacy folder is required.

```xml
<Outfits>
  <Outfit>
    <Name>LSPD Patrol</Name>
    <ScriptName>lspd_patrol</ScriptName>
    <Variations>
      <Variation>
        <Name>Officer</Name>
        <ScriptName>m_base</ScriptName>
        <Gender>male</Gender>
        <Components>
          <Component id="1" drawable="0" texture="0" />
          <Component id="3" drawable="20" texture="0" />
          <Component id="4" drawable="32" texture="0" />
          <Component id="6" drawable="25" texture="0" />
          <Component id="8" drawable="39" texture="0" />
          <Component id="11" drawable="75" texture="0" />
        </Components>
        <Props><Prop id="0" drawable="0" texture="0" /></Props>
      </Variation>
      <Variation>
        <Name>Sergeant</Name>
        <ScriptName>m_sergeant</ScriptName>
        <Gender>male</Gender>
        <Base>m_base</Base>
        <Components><Component id="11" drawable="76" texture="0" /></Components>
      </Variation>
    </Variations>
  </Outfit>
</Outfits>
```

The drawable values above illustrate the XML shape; they are not guaranteed to exist in your installed EUP pack. Use the IDs supplied by your own uniform files.

- Filename prefix scopes a custom file to an agency: outfits_lspd_eup.xml is for character agency lspd/LSPD; outfits_bcso_eup.xml is for bcso/BCSO.
- Entries in the unsuffixed Data/outfits.xml are shared across agencies.
- Only variations matching the active character gender are listed.
- A variation can inherit another variation with a Base element; child components and props override inherited slots.
- At a configured station Locker point, an on-duty character can choose a uniform. SAFR applies it and saves it to DutyUniform without changing civilian Clothing.
- SAFR does not install EUP assets. The matching clothing pack must already be installed in GTA V Legacy.
- The catalog is loaded at script startup; restart SAFR after editing outfit XML files.
