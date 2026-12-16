# SAFR Character System

SAFR supports up to **four** saved characters. Each character is stored in an individual XML file named from the character's first and last name, with a short unique ID suffix to avoid filename collisions.

## Data model

- Identity: first name, last name, gender, date of birth, model and agency.
- Heritage: mother, father, third parent and blend values.
- Appearance: 20 face-feature values, 13 head-overlay records, hair and eye color.
- Clothing: component variations and prop variations.

The repository normalizes missing arrays and values when loading older/incomplete files, rejects invalid identity data, disables XML DTD processing, and writes through a temporary file with a backup to reduce the risk of corrupting a character save.

This is SAFR's own character schema. It is not claimed to be an LSPDFR XML schema.
