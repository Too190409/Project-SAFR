using System;
using System.IO;
using System.Linq;
using SAFR.Core;
using SAFR.World;
using SAFR.Characters;

internal static class Program
{
    private static int Main()
    {
        string root = Path.Combine(Path.GetTempPath(), "SAFR-StationTests-" + Guid.NewGuid().ToString("N"));
        try
        {
            SAFRPaths.Data = Path.Combine(root, "Data");
            SAFRPaths.CustomData = Path.Combine(SAFRPaths.Data, "Custom");
            Directory.CreateDirectory(SAFRPaths.CustomData);

            File.WriteAllText(Path.Combine(SAFRPaths.Data, "agency.xml"),
                @"<Agencies>
                    <Agency>
                      <Name>Los Santos Police Department</Name>
                      <ShortName>LSPD</ShortName>
                      <ScriptName>lspd</ScriptName>
                      <Inventory>default</Inventory>
                      <Loadout>
                        <Name>Patrol</Name>
                        <Vehicles><Vehicle>police</Vehicle></Vehicles>
                        <Peds><Ped outfit=""patrol.male"">mp_m_freemode_01</Ped></Peds>
                        <NumPeds min=""1"" max=""2"" />
                      </Loadout>
                    </Agency>
                  </Agencies>");

            File.WriteAllText(Path.Combine(SAFRPaths.CustomData, "agency_addons.xml"),
                @"<Agencies>
                    <Agency>
                      <Name>Blaine County Sheriff's Office</Name>
                      <ShortName>BCSO</ShortName>
                      <ScriptName>bcso</ScriptName>
                      <Parent>lspd</Parent>
                      <TextureDictionary>CHAR_BCSO</TextureDictionary>
                      <TextureName>CHAR_BCSO</TextureName>
                      <Inventory>bcso_inventory</Inventory>
                      <ExcludeFromBackupMenu>true</ExcludeFromBackupMenu>
                      <BadgeModel>prop_badge_01</BadgeModel>
                      <ShieldModel>prop_shield_01</ShieldModel>
                      <EvidenceMarkerModel>prop_evidence_marker</EvidenceMarkerModel>
                      <Loadout>
                        <Name>County Patrol</Name>
                        <Vehicles><Vehicle>sheriff</Vehicle><Vehicle>sheriff2</Vehicle></Vehicles>
                        <Peds><Ped chance=""75"" outfit=""bcso.deputy"" inventory=""standard"">mp_m_freemode_01</Ped></Peds>
                        <NumPeds min=""2"" max=""4"" />
                        <Flags><Flag>RespondsAsBackup</Flag></Flags>
                      </Loadout>
                    </Agency>
                  </Agencies>");

            File.WriteAllText(Path.Combine(SAFRPaths.Data, "stations.xml"),
                @"<Stations>
                    <Station>
                      <Name>Base Full Station</Name>
                      <Agency>lspd</Agency>
                      <ScriptName>base_full</ScriptName>
                      <Position>100.0f, 200.0f, 30.0f</Position>
                      <Heading>90</Heading>
                      <GaragePosition>101, 201, 31; 180f</GaragePosition>
                      <GarageSpawnPosition>102, 202, 32; 270</GarageSpawnPosition>
                      <DropOffPosition>103, 203, 33</DropOffPosition>
                      <CamStartOffset>1, 2, 3</CamStartOffset>
                      <CamEndOffset>4, 5, 6</CamEndOffset>
                      <CamPointOffset>7, 8, 9</CamPointOffset>
                      <PrisonBusPosition>10, 11, 12</PrisonBusPosition>
                      <PrisonBusHeading>45</PrisonBusHeading>
                      <LockerPosition>110, 210, 30</LockerPosition>
                      <ArmoryPosition>120, 220, 30</ArmoryPosition>
                      <AmbientSpawns>
                        <SpawnPoint chance=""150"" position=""130, 230, 30"" heading=""90"" type=""vehicle"" />
                        <SpawnPoint chance=""70"" position=""131, 231, 31"" heading=""180"">
                          <Vehicle>POLICE2</Vehicle>
                        </SpawnPoint>
                        <SpawnPoint chance=""50"" position=""132, 232, 32"" heading=""270"">
                          <Ped outfit=""patrol.male"" inventory=""default"">mp_m_freemode_01</Ped>
                        </SpawnPoint>
                        <SpawnPoint chance=""50"" position=""invalid"" heading=""270"" />
                      </AmbientSpawns>
                    </Station>
                    <Station>
                      <Name>Original Name</Name>
                      <Agency>lspd</Agency>
                      <ScriptName>override_me</ScriptName>
                      <Position>1, 2, 3</Position>
                      <Heading>0</Heading>
                    </Station>
                  </Stations>");

            File.WriteAllText(Path.Combine(SAFRPaths.CustomData, "stations_addons.xml"),
                @"<Stations>
                    <Station>
                      <Name>Custom Override</Name>
                      <Agency>lspd</Agency>
                      <Scriptname>override_me</Scriptname>
                      <Position>9, 8, 7</Position>
                      <Heading>180</Heading>
                      <GaragePosition>8, 7, 6; 90</GaragePosition>
                    </Station>
                    <Station>
                      <Name>Custom Outpost</Name>
                      <Agency>lspd</Agency>
                      <ScriptName>custom_outpost</ScriptName>
                      <Position>50, 60, 70</Position>
                      <Heading>270</Heading>
                      <LockerPosition>NaN, 2, 3</LockerPosition>
                    </Station>
                    <Station>
                      <Name>Invalid Missing Agency</Name>
                      <ScriptName>invalid_station</ScriptName>
                      <Position>1, 1, 1</Position>
                      <Heading>0</Heading>
                    </Station>
                  </Stations>");
            File.WriteAllText(Path.Combine(SAFRPaths.CustomData, "stations_broken.xml"), "<Stations><Station>");

            var stations = LspdfrStationCatalog.Load();
            Assert(stations.Count == 3, "Expected two base/custom stations plus one override; invalid coordinates must be rejected.");
            var agencies = LspdfrStationCatalog.Agencies;
            Assert(agencies.Count == 2, "Base and custom agency definitions were not both loaded.");
            var lspd = agencies.Single(a => a.ScriptName == "lspd");
            Assert(lspd.Name == "Los Santos Police Department" && lspd.ShortName == "LSPD",
                "Base agency identity metadata parsing failed.");
            Assert(lspd.Inventory == "default" && lspd.Loadouts.Count == 1 &&
                   lspd.Loadouts[0].Name == "Patrol" && lspd.Loadouts[0].Vehicles.Single() == "police" &&
                   lspd.Loadouts[0].MinimumPeds == 1 && lspd.Loadouts[0].MaximumPeds == 2,
                "Base agency loadout metadata parsing failed.");
            Assert(lspd.Loadouts[0].Peds.Single().Model == "mp_m_freemode_01" &&
                   lspd.Loadouts[0].Peds.Single().Outfit == "patrol.male",
                "Base agency ped/outfit parsing failed.");
            var bcso = agencies.Single(a => a.ScriptName == "bcso");
            Assert(bcso.Parent == "lspd" && bcso.TextureDictionary == "CHAR_BCSO" &&
                   bcso.TextureName == "CHAR_BCSO" && bcso.ExcludeFromBackupMenu &&
                   bcso.BadgeModel == "prop_badge_01" && bcso.ShieldModel == "prop_shield_01" &&
                   bcso.EvidenceMarkerModel == "prop_evidence_marker",
                "Custom agency metadata parsing failed.");
            Assert(bcso.Loadouts.Single().Vehicles.Count == 2 &&
                   bcso.Loadouts.Single().Peds.Single().Attributes["inventory"] == "standard" &&
                   bcso.Loadouts.Single().Peds.Single().Chance == 75 &&
                   bcso.Loadouts.Single().MinimumPeds == 2 && bcso.Loadouts.Single().MaximumPeds == 4 &&
                   bcso.Loadouts.Single().RespondsAsBackup,
                "Custom agency loadout, ped attributes, population bounds or RespondsAsBackup flag parsing failed.");
            var full = stations.Single(s => s.ScriptName == "base_full");
            Assert(full.AgencyScriptName == "lspd" && full.Label == "Base Full Station (LSPD)", "Agency reference or agency short-name label was not preserved.");
            Assert(full.Position.X == 100f && full.Position.Y == 200f && full.Position.Z == 30f, "Position parsing failed.");
            Assert(full.Heading == 90f, "Heading parsing failed.");
            Assert(full.GaragePosition.Position.X == 101f && full.GaragePosition.Heading == 180f, "GaragePosition parsing failed.");
            Assert(full.GarageSpawnPosition.Position.X == 102f && full.GarageSpawnPosition.Heading == 270f, "GarageSpawnPosition parsing failed.");
            Assert(full.DropOffPosition.Position.Z == 33f && full.DropOffPosition.Heading == null, "DropOffPosition XYZ parsing failed.");
            Assert(full.CamStartOffset.X == 1f && full.CamEndOffset.Y == 5f && full.CamPointOffset.Z == 9f, "Camera offset parsing failed.");
            Assert(full.PrisonBusPosition.X == 10f && full.PrisonBusHeading == 45f, "Prison bus parsing failed.");
            Assert(full.LockerPosition.X == 110f && full.ArmoryPosition.X == 120f, "SAFR interaction extension parsing failed.");
            Assert(full.AmbientSpawns.Count == 3, "Invalid ambient spawn entries must be skipped without discarding valid entries.");
            Assert(full.AmbientSpawns[0].Type == "vehicle" && full.AmbientSpawns[0].Chance == 100, "Random ambient spawn parsing failed.");
            Assert(full.AmbientSpawns[1].Vehicle == "POLICE2" && full.AmbientSpawns[1].Chance == 70, "Vehicle ambient spawn parsing failed.");
            Assert(full.AmbientSpawns[2].PedModel == "mp_m_freemode_01" &&
                   full.AmbientSpawns[2].PedOutfit == "patrol.male" &&
                   full.AmbientSpawns[2].PedAttributes["inventory"] == "default", "Ped ambient spawn parsing failed.");

            var overridden = stations.Single(s => s.ScriptName == "override_me");
            Assert(overridden.Name == "Custom Override" && overridden.Position.X == 9f, "Custom station override failed.");
            Assert(overridden.GaragePosition.Position.X == 8f, "Custom GaragePosition was not preserved.");
            var custom = stations.Single(s => s.ScriptName == "custom_outpost");
            Assert(custom.Position.X == 50f && custom.LockerPosition == null && custom.ArmoryPosition == null,
                "Optional SAFR interaction points must remain absent when omitted.");

            TestCharacterSchemaMigration(root);
            TestDutyProfileIsolation();
            TestLspdfrUniformCatalog(root);
            TestBundledLspdfrUniformData();
            TestInventoryCatalog(root);
            TestBundledLspdfrInventoryData();
            Console.WriteLine("PASS: station XML, character persistence, duty profile, uniform and inventory catalog regression tests.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("FAIL: " + ex);
            return 1;
        }
        finally
        {
            try { if (Directory.Exists(root)) Directory.Delete(root, true); }
            catch { }
        }
    }

    private static void TestDutyProfileIsolation()
    {
        var character = new CharacterData
        {
            FirstName = "Duty",
            LastName = "Isolation",
            Clothing = new CharacterClothing()
        };
        character.Clothing.Components[11] = new VariationData { Id = 11, Drawable = 12, Texture = 1 };

        Assert(DutyProfileState.EnsureDutyUniform(character), "First duty activation should create a uniform snapshot.");
        Assert(!DutyProfileState.EnsureDutyUniform(character), "Existing duty uniform must not be overwritten.");
        Assert(character.DutyUniform.Components[11].Drawable == 12, "Initial duty uniform should clone the civilian outfit.");
        Assert(!ReferenceEquals(character.Clothing, character.DutyUniform), "Civilian and duty outfits must be separate objects.");

        var dutyOutfit = DutyProfileState.Clone(character.DutyUniform);
        dutyOutfit.Components[11].Drawable = 4;
        DutyProfileState.SetOutfit(character, true, dutyOutfit);
        Assert(character.DutyUniform.Components[11].Drawable == 4, "On-duty outfit changes must update DutyUniform.");
        Assert(character.Clothing.Components[11].Drawable == 12, "On-duty outfit changes must not overwrite civilian clothing.");

        var civilianOutfit = DutyProfileState.Clone(character.Clothing);
        civilianOutfit.Components[11].Drawable = 9;
        DutyProfileState.SetOutfit(character, false, civilianOutfit);
        Assert(character.Clothing.Components[11].Drawable == 9, "Off-duty outfit changes must update Clothing.");
        Assert(character.DutyUniform.Components[11].Drawable == 4, "Off-duty outfit changes must not overwrite DutyUniform.");
        Assert(DutyProfileState.GetOutfit(character, true).Components[11].Drawable == 4 &&
               DutyProfileState.GetOutfit(character, false).Components[11].Drawable == 9,
            "Active outfit resolution returned the wrong profile outfit.");
    }

    private static void TestLspdfrUniformCatalog(string root)
    {
        string data = Path.Combine(root, "UniformData");
        string custom = Path.Combine(data, "Custom");
        Directory.CreateDirectory(custom);

        File.WriteAllText(Path.Combine(custom, "outfits_lspd_eup.xml"),
            @"<Outfits>
                <Outfit>
                  <Name>LSPD Patrol</Name>
                  <ScriptName>lspd_patrol</ScriptName>
                  <Variations>
                    <Variation>
                      <Name>Male Base</Name>
                      <ScriptName>m_base</ScriptName>
                      <Gender>male</Gender>
                      <Components>
                        <Component id=""3"" drawable=""10"" texture=""2"" />
                        <Component id=""11"" drawable=""20"" texture=""0"" />
                      </Components>
                      <Props><Prop id=""0"" drawable=""5"" texture=""1"" /></Props>
                    </Variation>
                    <Variation>
                      <Name>Male Sergeant</Name>
                      <ScriptName>m_sergeant</ScriptName>
                      <Gender>male</Gender>
                      <Base>m_base</Base>
                      <Components><Component id=""11"" drawable=""21"" texture=""1"" /></Components>
                    </Variation>
                  </Variations>
                  <Variations>
                    <Variation>
                      <Name>Female Patrol</Name>
                      <ScriptName>f_base</ScriptName>
                      <Gender>female</Gender>
                      <Components><Component id=""11"" drawable=""31"" texture=""0"" /></Components>
                    </Variation>
                  </Variations>
                </Outfit>
                <Outfit>
                  <Name>Circular Base Test</Name>
                  <ScriptName>cycle</ScriptName>
                  <Variations>
                    <Variation><Name>A</Name><ScriptName>cycle_a</ScriptName><Gender>male</Gender><Base>cycle_b</Base></Variation>
                    <Variation><Name>B</Name><ScriptName>cycle_b</ScriptName><Gender>male</Gender><Base>cycle_a</Base></Variation>
                  </Variations>
                </Outfit>
              </Outfits>");

        File.WriteAllText(Path.Combine(custom, "outfits_bcso_eup.xml"),
            @"<Outfits>
                <Outfit>
                  <Name>BCSO Deputy</Name>
                  <ScriptName>bcso_deputy</ScriptName>
                  <Variations>
                    <Variation><Name>Deputy</Name><ScriptName>m_base</ScriptName><Gender>male</Gender>
                      <Components><Component id=""11"" drawable=""44"" texture=""0"" /></Components>
                    </Variation>
                  </Variations>
                </Outfit>
              </Outfits>");
        File.WriteAllText(Path.Combine(custom, "outfits_broken.xml"), "<Outfits><Outfit>");

        var definitions = UniformCatalog.Load(data, custom);
        Assert(definitions.Count == 2, "Malformed uniform XML must not block valid agency uniform files.");

        var male = new CharacterData { Agency = "LSPD", Gender = CharacterGender.Male };
        var maleUniforms = UniformCatalog.GetAvailable(definitions, male);
        Assert(maleUniforms.Count == 2, "Male LSPD should receive only the two valid male LSPD uniform variations.");
        UniformSelection sergeant = maleUniforms.Single(x => x.VariationScriptName == "m_sergeant");
        Assert(sergeant.Clothing.Components[3].Drawable == 10,
            "LSPDFR Base variation did not inherit its parent's component.");
        Assert(sergeant.Clothing.Components[11].Drawable == 21,
            "Child variation did not override the inherited component.");
        Assert(sergeant.Clothing.Props[0].Drawable == 5,
            "LSPDFR Base variation did not inherit its parent's prop.");

        var female = new CharacterData { Agency = "lspd", Gender = CharacterGender.Female };
        var femaleUniforms = UniformCatalog.GetAvailable(definitions, female);
        Assert(femaleUniforms.Count == 1 && femaleUniforms[0].VariationScriptName == "f_base",
            "Female LSPD profile received an incorrect uniform variation.");
        Assert(femaleUniforms[0].Clothing.Components[11].Drawable == 31,
            "Female variation stored in a second LSPDFR Variations block was not parsed.");

        var bcso = new CharacterData { Agency = "BCSO", Gender = CharacterGender.Male };
        var bcsoUniforms = UniformCatalog.GetAvailable(definitions, bcso);
        Assert(bcsoUniforms.Count == 1 && bcsoUniforms[0].OutfitScriptName == "bcso_deputy",
            "Agency-specific uniform files were not filtered by character agency.");

        Assert(!maleUniforms.Any(x => x.OutfitScriptName == "cycle"),
            "Circular Base references must be rejected instead of producing a partial uniform.");
    }



    private static void TestInventoryCatalog(string root)
    {
        string data = Path.Combine(root, "InventoryData");
        string custom = Path.Combine(data, "custom");
        Directory.CreateDirectory(custom);
        File.WriteAllText(Path.Combine(data, "inventory.xml"),
            @"<Inventories>
                <Inventory><Name>Patrol</Name><ScriptName>patrol</ScriptName>
                    <Weapon chance=""45"">WEAPON_COMBATPISTOL</Weapon>
                    <StunWeapon>WEAPON_STUNGUN</StunWeapon>
                </Inventory>
                <Inventory><Name>SWAT</Name><ScriptName>swat</ScriptName>
                    <Weapon chance=""70""><Model>WEAPON_CARBINERIFLE</Model>
                        <Component>COMPONENT_AT_AR_FLSH</Component>
                        <Component>COMPONENT_AT_AR_AFGRIP</Component>
                    </Weapon><Armor>100</Armor>
                </Inventory>
            </Inventories>");
        File.WriteAllText(Path.Combine(custom, "inventory_eupfr.xml"),
            @"<Inventories><Inventory><Name>Patrol EUP</Name><ScriptName>patrol</ScriptName>
                <Weapon>WEAPON_PISTOL</Weapon><Armor>25</Armor>
            </Inventory></Inventories>");

        var catalog = InventoryCatalog.Load(data, custom);
        Assert(catalog.Count == 2, "Custom inventory should override base inventory by ScriptName.");
        var patrol = InventoryCatalog.Find(catalog, "PATROL");
        Assert(patrol != null && patrol.Name == "Patrol EUP" && patrol.Armor == 25 &&
               patrol.Weapons.Count == 1 && patrol.Weapons[0].Model == "WEAPON_PISTOL",
            "Custom inventory override or case-insensitive lookup failed.");
        var swat = InventoryCatalog.Find(catalog, "swat");
        Assert(swat != null && swat.Armor == 100 && swat.Weapons.Single().Chance == 70 &&
               swat.Weapons.Single().Components.Count == 2 &&
               swat.Weapons.Single().Components[1] == "COMPONENT_AT_AR_AFGRIP",
            "Nested LSPDFR weapon model, chance, component or armor parsing failed.");
        Assert(patrol.Weapons.All(x => x.Chance >= 0 && x.Chance <= 100),
            "Inventory parser returned an invalid weapon chance.");
    }

    private static void TestBundledLspdfrInventoryData()
    {
        string data = Path.Combine(AppContext.BaseDirectory, "LSPDFR", "data");
        string custom = Path.Combine(data, "custom");
        var catalog = InventoryCatalog.Load(data, custom);
        Assert(catalog.Count > 0, "Bundled LSPDFR inventory.xml did not load.");
        var swat = InventoryCatalog.Find(catalog, "swat");
        Assert(swat != null && swat.Armor == 100 &&
               swat.Weapons.Any(x => x.Model == "WEAPON_CARBINERIFLE" &&
                                     x.Components.Contains("COMPONENT_AT_AR_FLSH")),
            "Bundled SWAT inventory attachments and armor were not parsed.");
        var patrol = InventoryCatalog.Find(catalog, "patrol");
        Assert(patrol != null && patrol.Weapons.Any(x => x.IsStunWeapon && x.Model == "WEAPON_STUNGUN"),
            "Bundled patrol stun weapon was not parsed.");
    }

    private static void TestBundledLspdfrUniformData()
    {
        string data = Path.Combine(AppContext.BaseDirectory, "LSPDFR", "data");
        string custom = Path.Combine(data, "custom");
        Assert(File.Exists(Path.Combine(data, "outfits.xml")),
            "Bundled LSPDFR outfits.xml was not copied to the test output.");
        Assert(File.Exists(Path.Combine(custom, "outfits_lspd_eup.xml")) &&
               File.Exists(Path.Combine(custom, "outfits_fib_eup.xml")),
            "Bundled LSPDFR/EUP custom outfit files are missing from the test output.");

        var catalog = UniformCatalog.Load(data, custom);
        Assert(catalog.Count > 0, "The real bundled LSPDFR outfit catalog did not load.");

        var lspdMale = UniformCatalog.GetAvailable(catalog,
            new CharacterData { Agency = "lspd", Gender = CharacterGender.Male });
        var lspdFemale = UniformCatalog.GetAvailable(catalog,
            new CharacterData { Agency = "lspd", Gender = CharacterGender.Female });
        var fibFemale = UniformCatalog.GetAvailable(catalog,
            new CharacterData { Agency = "fib", Gender = CharacterGender.Female });

        Assert(lspdMale.Count > 0 && lspdFemale.Count > 0,
            "Bundled LSPD EUP data must expose male and female uniforms.");
        Assert(fibFemale.Count > 0,
            "Bundled FIB EUP data must expose female uniforms, including later Variations groups.");
    }

    private static void TestCharacterSchemaMigration(string root)
    {
        string directory = Path.Combine(root, "Characters");
        Directory.CreateDirectory(directory);
        string legacyId = Guid.NewGuid().ToString("N");
        File.WriteAllText(Path.Combine(directory, "legacy.xml"),
            "<Character schemaVersion=\"1\"><Id>" + legacyId +
            "</Id><FirstName>Legacy</FirstName><LastName>Officer</LastName><Gender>Male</Gender>" +
            "<DateOfBirth>1995-01-01T00:00:00</DateOfBirth><Model>mp_m_freemode_01</Model>" +
            "<Agency>LSPD</Agency><Cash>2500</Cash></Character>");

        File.WriteAllText(Path.Combine(directory, "malicious.xml"),
            "<!DOCTYPE Character [<!ENTITY xxe SYSTEM \"file:///etc/passwd\">]>" +
            "<Character><FirstName>&xxe;</FirstName></Character>");

        var repository = new CharacterRepository(directory);
        var loaded = repository.LoadAll();
        Assert(loaded.Count == 1, "Invalid or DTD-based character XML must be rejected without blocking valid saves.");
        CharacterData legacy = loaded.Single();
        Assert(legacy.SchemaVersion == 3, "Legacy character schema was not migrated to v3.");
        Assert(legacy.DutyUniform == null, "Legacy character should not receive a fabricated duty uniform.");
        Assert(legacy.Clothing != null && legacy.ProfileState != null, "Legacy profile defaults were not initialized.");

        var current = new CharacterData
        {
            FirstName = "Uniform",
            LastName = "Test",
            DutyUniform = new CharacterClothing(),
            ProfileState = new CharacterProfileState
            {
                InventoryPreset = "swat",
                Weapons = new System.Collections.Generic.List<OwnedWeaponData>
                {
                    new OwnedWeaponData { WeaponHash = "WEAPON_CARBINERIFLE", Ammo = 120, Equipped = true }
                }
            }
        };
        current.Clothing.Components[11] = new VariationData { Id = 11, Drawable = 7, Texture = 2, Palette = 0 };
        current.DutyUniform.Components[11] = new VariationData { Id = 11, Drawable = 3, Texture = 1, Palette = 0 };
        repository.Save(current);

        var roundTrip = repository.LoadAll().Single(c => c.Id == current.Id);
        Assert(roundTrip.SchemaVersion == 3, "New character was not saved with schema v3.");
        Assert(roundTrip.Clothing.Components[11].Drawable == 7, "Off-duty clothing did not survive XML round-trip.");
        Assert(roundTrip.DutyUniform.Components[11].Drawable == 3, "Duty uniform did not survive XML round-trip.");
        Assert(roundTrip.Clothing.Components[11].Drawable != roundTrip.DutyUniform.Components[11].Drawable,
            "Duty uniform must remain separate from off-duty clothing.");
        Assert(roundTrip.ProfileState.InventoryPreset == "swat" &&
               roundTrip.ProfileState.Weapons.Count == 1 &&
               roundTrip.ProfileState.Weapons[0].WeaponHash == "WEAPON_CARBINERIFLE" &&
               roundTrip.ProfileState.Weapons[0].Ammo == 120 &&
               roundTrip.ProfileState.Weapons[0].Equipped,
            "Selected inventory and SAFR-owned weapon state did not survive XML round-trip.");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
