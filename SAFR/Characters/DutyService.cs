using System;
using GTA;
using SAFR.Core;

namespace SAFR.Characters
{
    /// <summary>
    /// Runtime duty state for the currently selected SAFR profile.
    /// Duty state is intentionally session-scoped; a game/script restart returns
    /// the profile to its saved civilian outfit instead of restoring an ambiguous shift.
    /// </summary>
    internal sealed class DutyService
    {
        private readonly CharacterService _characters;
        private readonly OutfitService _outfits;
        private string _onDutyCharacterId;

        public DutyService(CharacterService characters)
        {
            _characters = characters ?? throw new ArgumentNullException(nameof(characters));
            _outfits = new OutfitService(characters);
        }

        public bool IsOnDuty
        {
            get { return !string.IsNullOrWhiteSpace(_onDutyCharacterId); }
        }

        public bool IsOnDutyFor(CharacterData character)
        {
            return character != null && IsOnDuty &&
                string.Equals(_onDutyCharacterId, character.Id, StringComparison.OrdinalIgnoreCase);
        }

        public bool StartDuty(CharacterData character, Ped ped, out string message)
        {
            message = null;
            if (character == null || ped == null || !ped.Exists())
            {
                message = "Select a valid character before starting duty.";
                return false;
            }

            if (IsOnDuty)
            {
                message = IsOnDutyFor(character)
                    ? character.DisplayName + " is already on duty."
                    : "Another SAFR character is currently on duty.";
                return false;
            }

            CharacterClothing previousCivilian = DutyProfileState.Clone(character.Clothing);
            CharacterClothing previousUniform = character.DutyUniform == null
                ? null : DutyProfileState.Clone(character.DutyUniform);

            try
            {
                // Snapshot the worn civilian outfit before any duty clothing is applied.
                character.Clothing = _outfits.CaptureCurrent(ped);
                DutyProfileState.EnsureDutyUniform(character);
                _characters.Save(character);

                _outfits.Apply(ped, character.DutyUniform);
                _onDutyCharacterId = character.Id;
                message = character.DisplayName + " is now on duty.";
                SAFRLogger.Info("Started duty for " + character.DisplayName);
                return true;
            }
            catch (Exception ex)
            {
                character.Clothing = previousCivilian;
                character.DutyUniform = previousUniform;
                try { _characters.Save(character); } catch (Exception saveEx) { SAFRLogger.Error("Duty start rollback save failed: " + saveEx); }
                try { _outfits.Apply(ped, character.Clothing); } catch (Exception applyEx) { SAFRLogger.Error("Duty start outfit rollback failed: " + applyEx); }
                SAFRLogger.Error("Could not start duty: " + ex);
                message = "Could not start duty. Check SAFR.log.";
                return false;
            }
        }

        public bool EndDuty(CharacterData character, Ped ped, out string message)
        {
            message = null;
            if (character == null || ped == null || !ped.Exists())
            {
                message = "The active character or player ped is unavailable.";
                return false;
            }

            if (!IsOnDutyFor(character))
            {
                message = "This character is not on duty.";
                return false;
            }

            CharacterClothing previousUniform = character.DutyUniform == null
                ? null : DutyProfileState.Clone(character.DutyUniform);
            CharacterClothing previousWorn = _outfits.CaptureCurrent(ped);

            try
            {
                // Preserve the final duty outfit independently, then restore civilian clothing.
                character.DutyUniform = _outfits.CaptureCurrent(ped);
                _characters.Save(character);
                _outfits.Apply(ped, character.Clothing);
                _onDutyCharacterId = null;
                message = character.DisplayName + " is now off duty.";
                SAFRLogger.Info("Ended duty for " + character.DisplayName);
                return true;
            }
            catch (Exception ex)
            {
                character.DutyUniform = previousUniform;
                try { _characters.Save(character); } catch (Exception saveEx) { SAFRLogger.Error("Duty end rollback save failed: " + saveEx); }
                try { _outfits.Apply(ped, previousWorn); } catch (Exception applyEx) { SAFRLogger.Error("Duty end outfit rollback failed: " + applyEx); }
                SAFRLogger.Error("Could not end duty: " + ex);
                message = "Could not end duty. Check SAFR.log.";
                return false;
            }
        }

        public bool ApplyUniform(CharacterData character, Ped ped, CharacterClothing uniform, out string message)
        {
            message = null;
            if (character == null || ped == null || !ped.Exists() || uniform == null)
            {
                message = "A valid character, player ped and uniform are required.";
                return false;
            }
            if (!IsOnDutyFor(character))
            {
                message = "Go on duty before changing into an agency uniform.";
                return false;
            }

            CharacterClothing previousUniform = character.DutyUniform == null
                ? null : DutyProfileState.Clone(character.DutyUniform);
            CharacterClothing previousWorn = _outfits.CaptureCurrent(ped);
            try
            {
                _outfits.Apply(ped, uniform);
                character.DutyUniform = DutyProfileState.Clone(uniform);
                _characters.Save(character);
                message = "Duty uniform updated for " + character.DisplayName + ".";
                SAFRLogger.Info("Applied agency uniform to " + character.DisplayName);
                return true;
            }
            catch (Exception ex)
            {
                character.DutyUniform = previousUniform;
                try { _characters.Save(character); } catch (Exception saveEx) { SAFRLogger.Error("Uniform rollback save failed: " + saveEx); }
                try { _outfits.Apply(ped, previousWorn); } catch (Exception applyEx) { SAFRLogger.Error("Uniform rollback apply failed: " + applyEx); }
                SAFRLogger.Error("Could not apply agency uniform: " + ex);
                message = "Could not apply uniform. Check SAFR.log.";
                return false;
            }
        }

        public void Shutdown()
        {
            CharacterData character = _characters.ActiveCharacter;
            if (IsOnDutyFor(character))
            {
                string message;
                EndDuty(character, Game.Player.Character, out message);
            }
            _onDutyCharacterId = null;
        }
    }
}