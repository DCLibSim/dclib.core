-- Tables created for different language database files.

-- Describes the text to display for a trait type (Form, Attribute, Type)
CREATE TABLE "TraitType" (
    TraitTypeId     INTEGER NOT NULL PRIMARY KEY,
    "Name"          TEXT NOT NULL
);

-- Describes the text to display for a trait
CREATE TABLE "TraitName" (
    TraitId         INTEGER NOT NULL PRIMARY KEY,
    "Name"          TEXT NOT NULL
);

-- Describes the text to display for an archetype
CREATE TABLE "Archetype" (
    ArchetypeId     INTEGER NOT NULL PRIMARY KEY,
    "Name"          TEXT NOT NULL
);

-- Used for keywords like <Blocker> but not <Blitz>.
CREATE TABLE "SharedAbilityText" (
    SharedTextId    INTEGER NOT NULL PRIMARY KEY,
    "Text"          TEXT NOT NULL
);

CREATE TABLE "AbilityText" (
    CardId          INTEGER NOT NULL,
    SortOrder       INTEGER NOT NULL,
    "Text"          TEXT NOT NULL,
    PRIMARY KEY (CardId, SortOrder)
);

CREATE TABLE "CardName" (
    NameId          INTEGER NOT NULL PRIMARY KEY,
    "Name"          TEXT NOT NULL -- The English card name, used for easily tracking what cards are when editing the database.
);
