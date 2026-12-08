PRAGMA foreign_keys = ON;

-- Format is client metadata: the rules engine and the Lua interpreter never read it. It is stored as a single byte; the
-- meaning of each value is owned by the client, not by this schema. 0 is the default for a card with no particular format.
--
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
    Level INTEGER NULL CHECK (Level BETWEEN 0 AND 2147483647),
    Format INTEGER NOT NULL DEFAULT 0 CHECK (Format BETWEEN 0 AND 255)
);

CREATE TABLE CardAliases (
    SetId TEXT NOT NULL,
    AliasId INTEGER NOT NULL CHECK (AliasId BETWEEN -2147483648 AND 2147483647),
    PRIMARY KEY (SetId, AliasId),
    FOREIGN KEY (SetId) REFERENCES Cards (SetId) ON DELETE CASCADE
);

-- Category is metadata for clients and importers; the rules engine and the Lua interpreter never read it. It records what kind
-- of trait this is, independent of where the card stores it: 0 = Form, 1 = Attribute, 2 = Type (see TraitCategory). For example,
-- "Unknown" is an Attribute even when a card lists it among its Types. This column is authoritative; a reserved distinctor
-- range per category may be used as a convenience, but is never the source of truth.
CREATE TABLE CardTraits (
    SetId TEXT NOT NULL,
    Trait INTEGER NOT NULL CHECK (Trait BETWEEN 0 AND 65535),
    Category INTEGER NOT NULL CHECK (Category BETWEEN 0 AND 2),
    PRIMARY KEY (SetId, Trait),
    FOREIGN KEY (SetId) REFERENCES Cards (SetId) ON DELETE CASCADE
);

-- Archetypes belong to card names, not to cards: every card printed under a name shares that name's archetypes. CardName is the
-- same localization id as Cards.CardName and CardAliases.AliasId, and a card has the archetypes of its own name and of each alias.
-- There is no foreign key because a name id is not unique in any one table (many cards share a name), so a row here can name an id
-- that no card uses yet; the reader simply never matches it.
CREATE TABLE NameArchetypes (
    CardName INTEGER NOT NULL CHECK (CardName BETWEEN -2147483648 AND 2147483647),
    Archetype INTEGER NOT NULL CHECK (Archetype BETWEEN 0 AND 65535),
    PRIMARY KEY (CardName, Archetype)
);

-- Artwork, and where it is used. This table is client metadata: the rules engine and the Lua interpreter never read it.
--
-- One row per printing of a card artwork: this card (SetId) uses this image (ImageKey) in this block (Block), from this set
-- (SetNumber). A card can have several, and the same image appears on several rows when different blocks, sets or language
-- editions reuse it, so ImageKey and SetId are not unique on their own. ImageKey is an opaque key the client resolves to an image
-- (a file name, a content hash or a URL path); this schema does not say which. Block and SetNumber are plain numbers, so they have
-- no tables of their own. Language availability is expressed by the Block a row is in, not by a language column.
--
-- IsPrimary marks the one row that stands for an ImageKey when a client wants a single record per image. At most one row per
-- ImageKey can be primary; an ImageKey with no primary row is allowed (the client can then pick any row).
CREATE TABLE CardArtwork (
    CardArtworkId INTEGER PRIMARY KEY NOT NULL,
    SetId TEXT NOT NULL,
    ImageKey TEXT NOT NULL,
    Block INTEGER NOT NULL CHECK (Block BETWEEN 0 AND 2147483647),
    SetNumber INTEGER NOT NULL CHECK (SetNumber BETWEEN 0 AND 2147483647),
    IsPrimary INTEGER NOT NULL DEFAULT 0 CHECK (IsPrimary IN (0, 1)),
    UNIQUE (SetId, ImageKey, Block, SetNumber),
    FOREIGN KEY (SetId) REFERENCES Cards (SetId) ON DELETE CASCADE
);

CREATE UNIQUE INDEX UX_CardArtwork_PrimaryImageKey ON CardArtwork (ImageKey) WHERE IsPrimary = 1;
