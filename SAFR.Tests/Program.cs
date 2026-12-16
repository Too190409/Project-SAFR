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
                        <Peds><Ped outfit=""bcso.deputy"" inventory=""standard"">mp_m_freemode_01</Ped></Peds>
                        <NumPeds min=""2"" max=""4"" />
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
                   bcso.Loadouts.Single().MinimumPeds == 2 && bcso.Loadouts.Single().MaximumPeds == 4,
                "Custom agency loadout, ped attributes or population bounds parsing failed.");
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
            Console.WriteLine("PASS: station XML, character persistence and duty profile regression tests.");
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
            DutyUniform = new CharacterClothing()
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
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
