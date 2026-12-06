PRAGMA foreign_keys = ON;

-- CardName and AliasId are localization IDs; localized text is intentionally not stored here.
﻿CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

BEGIN TRANSACTION;
CREATE TABLE "Cards" (
    "SetId" TEXT NOT NULL CONSTRAINT "PK_Cards" PRIMARY KEY,
    "CardType" INTEGER NOT NULL,
    "DigimonColour" INTEGER NOT NULL,
    "OptionColour" INTEGER NOT NULL,
    "CardName" INTEGER NOT NULL,
    "PlayCost" INTEGER NOT NULL,
    "UseCost" INTEGER NOT NULL,
    "Dp" INTEGER NOT NULL,
    "Level" INTEGER NOT NULL,
    CONSTRAINT "CK_Cards_CardName" CHECK (CardName BETWEEN -2147483648 AND 2147483647),
    CONSTRAINT "CK_Cards_CardType" CHECK (CardType BETWEEN -2147483648 AND 2147483647),
    CONSTRAINT "CK_Cards_DigimonColour" CHECK (DigimonColour BETWEEN -2147483648 AND 2147483647),
    CONSTRAINT "CK_Cards_Dp" CHECK (Dp BETWEEN -2147483648 AND 2147483647),
    CONSTRAINT "CK_Cards_Level" CHECK (Level BETWEEN -2147483648 AND 2147483647),
    CONSTRAINT "CK_Cards_OptionColour" CHECK (OptionColour BETWEEN -2147483648 AND 2147483647),
    CONSTRAINT "CK_Cards_PlayCost" CHECK (PlayCost BETWEEN -32768 AND 32767),
    CONSTRAINT "CK_Cards_UseCost" CHECK (UseCost BETWEEN -32768 AND 32767)
);

CREATE TABLE "CardAliases" (
    "SetId" TEXT NOT NULL,
    "AliasId" INTEGER NOT NULL,
    CONSTRAINT "PK_CardAliases" PRIMARY KEY ("SetId", "AliasId"),
    CONSTRAINT "CK_CardAliases_AliasId" CHECK (AliasId BETWEEN -2147483648 AND 2147483647),
    CONSTRAINT "FK_CardAliases_Cards_SetId" FOREIGN KEY ("SetId") REFERENCES "Cards" ("SetId") ON DELETE CASCADE
);

CREATE TABLE "CardArchetypes" (
    "SetId" TEXT NOT NULL,
    "Archetype" INTEGER NOT NULL,
    CONSTRAINT "PK_CardArchetypes" PRIMARY KEY ("SetId", "Archetype"),
    CONSTRAINT "CK_CardArchetypes_Archetype" CHECK (Archetype BETWEEN 0 AND 65535),
    CONSTRAINT "FK_CardArchetypes_Cards_SetId" FOREIGN KEY ("SetId") REFERENCES "Cards" ("SetId") ON DELETE CASCADE
);

CREATE TABLE "CardTraits" (
    "SetId" TEXT NOT NULL,
    "Trait" INTEGER NOT NULL,
    CONSTRAINT "PK_CardTraits" PRIMARY KEY ("SetId", "Trait"),
    CONSTRAINT "CK_CardTraits_Trait" CHECK (Trait BETWEEN 0 AND 65535),
    CONSTRAINT "FK_CardTraits_Cards_SetId" FOREIGN KEY ("SetId") REFERENCES "Cards" ("SetId") ON DELETE CASCADE
);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261206031317_InitialCreate', '10.0.14');

COMMIT;
