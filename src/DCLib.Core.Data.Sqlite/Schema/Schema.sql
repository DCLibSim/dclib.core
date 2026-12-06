PRAGMA foreign_keys = ON;

-- CardName and AliasId are localization IDs; localized text is intentionally not stored here.
--
-- PlayCost, UseCost, Dp and Level are NULL when the card has no such value (a Tamer has no Dp, an Option has no Level,
-- a Digimon has no UseCost, and so on). NULL is the only way to say "no value": a stored 0 is a real value, and a
-- negative number is rejected. A CHECK constraint passes when its column is NULL, so the range checks need no IS NULL branch.
CREATE TABLE Cards (
    SetId TEXT PRIMARY KEY NOT NULL,
    CardType INTEGER NOT NULL CHECK (CardType BETWEEN -2147483648 AND 2147483647),
    CharacterColour INTEGER NOT NULL CHECK (CharacterColour BETWEEN -2147483648 AND 2147483647),
    OptionColour INTEGER NOT NULL CHECK (OptionColour BETWEEN -2147483648 AND 2147483647),
    CardName INTEGER NOT NULL CHECK (CardName BETWEEN -2147483648 AND 2147483647),
    PlayCost INTEGER NULL CHECK (PlayCost BETWEEN 0 AND 32767),
    UseCost INTEGER NULL CHECK (UseCost BETWEEN 0 AND 32767),
    Dp INTEGER NULL CHECK (Dp BETWEEN 0 AND 2147483647),
    Level INTEGER NULL CHECK (Level BETWEEN 0 AND 2147483647)
);

CREATE TABLE CardAliases (
    SetId TEXT NOT NULL,
    AliasId INTEGER NOT NULL CHECK (AliasId BETWEEN -2147483648 AND 2147483647),
    PRIMARY KEY (SetId, AliasId),
    FOREIGN KEY (SetId) REFERENCES Cards (SetId) ON DELETE CASCADE
);

CREATE TABLE CardTraits (
    SetId TEXT NOT NULL,
    Trait INTEGER NOT NULL CHECK (Trait BETWEEN 0 AND 65535),
    PRIMARY KEY (SetId, Trait),
    FOREIGN KEY (SetId) REFERENCES Cards (SetId) ON DELETE CASCADE
);

CREATE TABLE CardArchetypes (
    SetId TEXT NOT NULL,
    Archetype INTEGER NOT NULL CHECK (Archetype BETWEEN 0 AND 65535),
    PRIMARY KEY (SetId, Archetype),
    FOREIGN KEY (SetId) REFERENCES Cards (SetId) ON DELETE CASCADE
);
