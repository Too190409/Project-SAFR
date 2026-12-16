# Custom data

SAFR reads LSPDFR-compatible XML files from this directory. Keep the normal LSPDFR element names and structure. Suffixed filenames are supported, for example `agency_addons.xml`, `agency_eupfr.xml`, and `stations_eupfr.xml`.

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
