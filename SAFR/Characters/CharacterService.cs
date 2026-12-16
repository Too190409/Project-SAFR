using System;
using System.Collections.Generic;
using System.Linq;
using SAFR.Core;

namespace SAFR.Characters
{
    internal sealed class CharacterService
    {
        public const int MaximumCharacters = 4;
        private readonly CharacterRepository _repository;
        private CharacterData _active;

        public CharacterService(string directory)
        {
            _repository = new CharacterRepository(directory);
        }

        public CharacterData ActiveCharacter { get { return _active; } }

        public IReadOnlyList<CharacterData> GetCharacters()
        {
            return _repository.LoadAll();
        }

        public bool Select(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;

            _active = _repository.LoadAll().FirstOrDefault(c =>
                string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase));

            if (_active != null)
                SAFRLogger.Info("Selected character: " + _active.DisplayName);

            return _active != null;
        }

        public CharacterData Create(string firstName, string lastName, CharacterGender gender)
        {
            var existing = _repository.LoadAll();
            if (existing.Count >= MaximumCharacters)
                throw new InvalidOperationException("SAFR supports a maximum of four characters.");

            var character = new CharacterData
            {
                Id = Guid.NewGuid().ToString("N"),
                FirstName = firstName,
                LastName = lastName,
                Gender = gender,
                Model = gender == CharacterGender.Female ? "mp_f_freemode_01" : "mp_m_freemode_01",
                DateOfBirth = new DateTime(1995, 1, 1),
                Agency = "LSPD",
                Cash = Math.Max(0, SAFRConfiguration.GetInt("Clothing", "StartingCash", 5000))
            };

            _repository.Save(character);
            SAFRLogger.Info("Created character: " + character.DisplayName);
            return character;
        }

        public void Save(CharacterData character)
        {
            _repository.Save(character);
            if (_active != null && character != null && _active.Id == character.Id)
                _active = character;
        }

        public bool Delete(string id)
        {
            var character = _repository.LoadAll().FirstOrDefault(c =>
                string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase));

            if (character == null)
                return false;

            bool deleted = _repository.Delete(character);
            if (deleted && _active != null && _active.Id == character.Id)
                _active = null;

            if (deleted)
                SAFRLogger.Info("Deleted character: " + character.DisplayName);

            return deleted;
        }
    }
}
