CREATE TABLE "Cards" (
    Id              INTEGER NOT NULL PRIMARY KEY, --A 32-bit unsigned integer hash generated based off the SetId using the CRC-32 algorithm.
    SetId           TEXT NOT NULL UNIQUE,
    NameId          INTEGER NOT NULL, -- The original name of the card
    CardType        INTEGER,
    "Level"         INTEGER,
    Colour          INTEGER NOT NULL,
    Cost            INTEGER,
    DP              INTEGER,
    FOREIGN KEY (NameId) REFERENCES CardNames (Id)
);

CREATE TABLE "Arts" (
    CardId          INTEGER NOT NULL,
    ArtId           INTEGER NOT NULL,
    BlockId         INTEGER NOT NULL,
    PRIMARY KEY (CardId, ArtId),
    FOREIGN KEY (CardId) REFERENCES Cards (Id)
);

CREATE TABLE "CardTraits" (
    CardId          INTEGER NOT NULL,
    TraitTypeId     INTEGER NOT NULL,
    TraitId         INTEGER NOT NULL,
    PRIMARY KEY (CardId, TraitTypeId, TraitId),
    FOREIGN KEY (CardId) REFERENCES Cards (Id)
);

CREATE TABLE "CardArchetypes" (
    CardId          INTEGER NOT NULL,
    ArchetypeId     INTEGER NOT NULL,
    PRIMARY KEY (CardId, ArchetypeId),
    FOREIGN KEY (CardId) REFERENCES Cards (Id)
);

CREATE TABLE "CardAbilities" (
    CardId          INTEGER NOT NULL,
    SortOrder       INTEGER NOT NULL,
    IsRule          INTEGER NOT NULL, -- Boolean value
    SharedTextId    INTEGER NULL,     -- Maps to a special text record in the translation database. Used for keywords like <Blocker> but not <Blitz>.
    IsInherited     INTEGER NOT NULL, --Boolean value, if the ability is an inherited ability.
    PRIMARY KEY (CardId, SortOrder),
    FOREIGN KEY (CardId) REFERENCES Cards (Id)
);

CREATE TABLE "CardNames" (
    Id              INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    "Description"   TEXT NOT NULL -- The English card name, used for easily tracking what cards are when editing the database.
);

CREATE TABLE "CardAliases" (
    CardId          INTEGER NOT NULL,
    NameId          INTEGER NOT NULL,
    PRIMARY KEY (CardId, NameId),
    FOREIGN KEY (CardId) REFERENCES Cards (Id),
    FOREIGN KEY (NameId) REFERENCES CardNames (Id)
);
