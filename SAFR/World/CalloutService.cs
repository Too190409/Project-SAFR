using System;
using GTA;
using GTA.Math;
using GTA.Native;
using SAFR.Core;

namespace SAFR.World
{
    internal sealed class CalloutService
    {
        private enum CalloutStage
        {
            Inactive,
            Searching,
            Compliant
        }

        private readonly Random _random = new Random();
        private Ped _suspect;
        private int _blip;
        private CalloutStage _stage;
        private bool _approachPromptShown;

        public bool IsActive { get { return _stage != CalloutStage.Inactive; } }

        public string ActiveCalloutName
        {
            get { return IsActive ? "Suspicious Person" : null; }
        }

        public void StartSuspiciousPerson(Ped player)
        {
            if (IsActive)
                throw new InvalidOperationException("A callout is already active.");
            if (player == null || !player.Exists() || player.IsDead)
                throw new InvalidOperationException("A living player ped is required to start a callout.");

            string[] models = { "a_m_y_roadcyc_01", "a_m_y_hipster_01", "a_m_m_beach_01" };
            string modelName = models[_random.Next(models.Length)];
            var model = new Model(Game.GenerateHash(modelName));
            if (!model.IsInCdImage || !model.IsValid || !model.IsPed)
                throw new InvalidOperationException("Callout ped model '" + modelName + "' is not a valid GTA ped.");

            if (!model.Request(10000) || !model.IsLoaded)
            {
                model.MarkAsNoLongerNeeded();
                throw new InvalidOperationException("Callout ped model '" + modelName + "' could not be loaded.");
            }

            Vector3 spawn = Function.Call<Vector3>((Hash)0x1899F328B0E12848,
                player.Handle, 0f, 18f, 0f);
            Ped created = null;
            try
            {
                created = GTA.World.CreatePed(model, spawn);
            }
            finally
            {
                model.MarkAsNoLongerNeeded();
            }

            if (created == null || !created.Exists())
                throw new InvalidOperationException("GTA could not create the callout suspect.");

            _suspect = created;
            _stage = CalloutStage.Searching;
            try
            {
                _suspect.IsPersistent = true;
                Function.Call((Hash)0x58A850EAEE20FAA3, _suspect.Handle); // PLACE_ENTITY_ON_GROUND_PROPERLY
                Function.Call((Hash)0x9F8AA94D6D97DBF4, _suspect.Handle, true); // SET_BLOCKING_OF_NON_TEMPORARY_EVENTS
                Function.Call((Hash)0xBB9CE077274F6A1B, _suspect.Handle, 8f, 10); // TASK_WANDER_STANDARD

                _blip = Function.Call<int>((Hash)0x23F74C2FDA6E7C61, _suspect.Handle); // ADD_BLIP_FOR_ENTITY
                if (_blip == 0)
                    throw new InvalidOperationException("GTA could not create a map blip for the callout suspect.");

                Function.Call((Hash)0xDF735600A4696DAF, _blip, 280); // SET_BLIP_SPRITE
                Function.Call((Hash)0x03D7FB09E75D6B7E, _blip, 1); // SET_BLIP_COLOUR
                Function.Call((Hash)0xBE8BE4FE60E27B72, _blip, false); // SET_BLIP_AS_SHORT_RANGE
                Function.Call((Hash)0xF9113A30DE5C6670, "STRING");
                Function.Call((Hash)0x6C188BE134E074AA, "SAFR - Suspicious Person");
                Function.Call((Hash)0xBC38B49BCB83BC9B, _blip);

                _approachPromptShown = false;
                SAFRLogger.Info("Started test callout: Suspicious Person (" + modelName + ").");
            }
            catch
            {
                Cancel(null);
                throw;
            }
        }

        public void Update(Ped player)
        {
            if (!IsActive)
                return;

            if (_suspect == null || !_suspect.Exists() || _suspect.IsDead)
            {
                Cancel("Callout ended: suspect is no longer available.");
                return;
            }

            if (player == null || !player.Exists() || player.IsDead)
                return;

            float distance = Distance(player.Position, _suspect.Position);
            if (distance <= 3.0f && !_approachPromptShown)
            {
                _approachPromptShown = true;
                GTA.UI.Screen.ShowSubtitle("~b~SAFR DISPATCH~s~: Press E to detain the suspect.", 5000);
            }
            else if (distance > 5.0f)
            {
                _approachPromptShown = false;
            }
        }

        public bool HandleKeyDown(Ped player, System.Windows.Forms.Keys key)
        {
            if (!IsActive)
                return false;

            if (key == System.Windows.Forms.Keys.F8)
            {
                Cancel("~y~SAFR DISPATCH~s~: Callout cancelled.");
                return true;
            }

            if (key != System.Windows.Forms.Keys.E || _suspect == null || !_suspect.Exists() ||
                player == null || !player.Exists())
                return false;

            if (Distance(player.Position, _suspect.Position) > 3.0f)
                return false;

            if (_stage == CalloutStage.Searching)
            {
                Function.Call((Hash)0xF2EAB31979A7F910, _suspect.Handle, 60000, player.Handle, -1, true); // TASK_HANDS_UP
                _stage = CalloutStage.Compliant;
                GTA.UI.Screen.ShowSubtitle("~b~SAFR DISPATCH~s~: Suspect is complying. Press E again to complete detention.", 5000);
                SAFRLogger.Info("Callout suspect complied with detention.");
                return true;
            }

            if (_stage == CalloutStage.Compliant)
            {
                Function.Call((Hash)0xDF1AF8B5D56542FA, _suspect.Handle, true); // SET_ENABLE_HANDCUFFS
                Complete();
                return true;
            }

            return false;
        }

        public void Shutdown()
        {
            Cancel(null);
        }

        private void Complete()
        {
            SAFRLogger.Info("Completed callout: Suspicious Person.");
            Cancel("~g~SAFR DISPATCH~s~: Callout completed.");
        }

        private void Cancel(string message)
        {
            if (_blip != 0)
            {
                try
                {
                    if (Function.Call<bool>((Hash)0xA6DB27D19ECBB7DA, _blip))
                        Function.Call((Hash)0x86A652570E5F25DD, _blip);
                }
                catch (Exception ex)
                {
                    SAFRLogger.Warn("Could not remove callout blip: " + ex.Message);
                }
                _blip = 0;
            }

            if (_suspect != null && _suspect.Exists())
            {
                try { _suspect.Delete(); }
                catch (Exception ex) { SAFRLogger.Warn("Could not remove callout suspect: " + ex.Message); }
            }

            _suspect = null;
            _stage = CalloutStage.Inactive;
            _approachPromptShown = false;
            if (!string.IsNullOrWhiteSpace(message))
                GTA.UI.Screen.ShowSubtitle(message, 4000);
        }

        private static float Distance(Vector3 first, Vector3 second)
        {
            float x = first.X - second.X;
            float y = first.Y - second.Y;
            float z = first.Z - second.Z;
            return (float)Math.Sqrt(x * x + y * y + z * z);
        }
    }
}
