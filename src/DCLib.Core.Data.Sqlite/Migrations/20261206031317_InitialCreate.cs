#nullable disable

namespace DCLib.Core.Data.Sqlite.Migrations;

using Microsoft.EntityFrameworkCore.Migrations;

/// <inheritdoc />
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Cards",
            columns: table => new
            {
                SetId = table.Column<string>(type: "TEXT", nullable: false),
                CardType = table.Column<int>(type: "INTEGER", nullable: false),
                DigimonColour = table.Column<int>(type: "INTEGER", nullable: false),
                OptionColour = table.Column<int>(type: "INTEGER", nullable: false),
                CardName = table.Column<int>(type: "INTEGER", nullable: false),
                PlayCost = table.Column<short>(type: "INTEGER", nullable: false),
                UseCost = table.Column<short>(type: "INTEGER", nullable: false),
                Dp = table.Column<int>(type: "INTEGER", nullable: false),
                Level = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Cards", x => x.SetId);
                table.CheckConstraint("CK_Cards_CardName", "CardName BETWEEN -2147483648 AND 2147483647");
                table.CheckConstraint("CK_Cards_CardType", "CardType BETWEEN -2147483648 AND 2147483647");
                table.CheckConstraint("CK_Cards_DigimonColour", "DigimonColour BETWEEN -2147483648 AND 2147483647");
                table.CheckConstraint("CK_Cards_Dp", "Dp BETWEEN -2147483648 AND 2147483647");
                table.CheckConstraint("CK_Cards_Level", "Level BETWEEN -2147483648 AND 2147483647");
                table.CheckConstraint("CK_Cards_OptionColour", "OptionColour BETWEEN -2147483648 AND 2147483647");
                table.CheckConstraint("CK_Cards_PlayCost", "PlayCost BETWEEN -32768 AND 32767");
                table.CheckConstraint("CK_Cards_UseCost", "UseCost BETWEEN -32768 AND 32767");
            });

        migrationBuilder.CreateTable(
            name: "CardAliases",
            columns: table => new
            {
                SetId = table.Column<string>(type: "TEXT", nullable: false),
                AliasId = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CardAliases", x => new { x.SetId, x.AliasId });
                table.CheckConstraint("CK_CardAliases_AliasId", "AliasId BETWEEN -2147483648 AND 2147483647");
                table.ForeignKey(
                    name: "FK_CardAliases_Cards_SetId",
                    column: x => x.SetId,
                    principalTable: "Cards",
                    principalColumn: "SetId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CardArchetypes",
            columns: table => new
            {
                SetId = table.Column<string>(type: "TEXT", nullable: false),
                Archetype = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CardArchetypes", x => new { x.SetId, x.Archetype });
                table.CheckConstraint("CK_CardArchetypes_Archetype", "Archetype BETWEEN 0 AND 65535");
                table.ForeignKey(
                    name: "FK_CardArchetypes_Cards_SetId",
                    column: x => x.SetId,
                    principalTable: "Cards",
                    principalColumn: "SetId",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "CardTraits",
            columns: table => new
            {
                SetId = table.Column<string>(type: "TEXT", nullable: false),
                Trait = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CardTraits", x => new { x.SetId, x.Trait });
                table.CheckConstraint("CK_CardTraits_Trait", "Trait BETWEEN 0 AND 65535");
                table.ForeignKey(
                    name: "FK_CardTraits_Cards_SetId",
                    column: x => x.SetId,
                    principalTable: "Cards",
                    principalColumn: "SetId",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CardAliases");

        migrationBuilder.DropTable(
            name: "CardArchetypes");

        migrationBuilder.DropTable(
            name: "CardTraits");

        migrationBuilder.DropTable(
            name: "Cards");
    }
}
