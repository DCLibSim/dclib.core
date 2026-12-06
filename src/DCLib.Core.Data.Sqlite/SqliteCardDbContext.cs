namespace DCLib.Core.Data.Sqlite;

using Microsoft.EntityFrameworkCore;

/// <summary>
/// Defines the EF Core model used to manage the SQLite card-data schema.
/// </summary>
public sealed class SqliteCardDbContext : DbContext
{
    /// <summary>
    /// Creates a context using the supplied options.
    /// </summary>
    /// <param name="options">The options used to configure this context.</param>
    public SqliteCardDbContext(DbContextOptions<SqliteCardDbContext> options)
        : base(options)
    {
    }

    internal DbSet<CardEntity> Cards => Set<CardEntity>();

    /// <inheritdoc/>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CardEntity>(entity =>
        {
            entity.ToTable("Cards", table =>
            {
                table.HasCheckConstraint("CK_Cards_CardType", "CardType BETWEEN -2147483648 AND 2147483647");
                table.HasCheckConstraint("CK_Cards_DigimonColour", "DigimonColour BETWEEN -2147483648 AND 2147483647");
                table.HasCheckConstraint("CK_Cards_OptionColour", "OptionColour BETWEEN -2147483648 AND 2147483647");
                table.HasCheckConstraint("CK_Cards_CardName", "CardName BETWEEN -2147483648 AND 2147483647");
                table.HasCheckConstraint("CK_Cards_PlayCost", "PlayCost BETWEEN -32768 AND 32767");
                table.HasCheckConstraint("CK_Cards_UseCost", "UseCost BETWEEN -32768 AND 32767");
                table.HasCheckConstraint("CK_Cards_Dp", "Dp BETWEEN -2147483648 AND 2147483647");
                table.HasCheckConstraint("CK_Cards_Level", "Level BETWEEN -2147483648 AND 2147483647");
            });
            entity.HasKey(card => card.SetId);
            entity.Property(card => card.SetId).HasColumnType("TEXT");
            entity.Property(card => card.CardType).HasColumnType("INTEGER");
            entity.Property(card => card.DigimonColour).HasColumnType("INTEGER");
            entity.Property(card => card.OptionColour).HasColumnType("INTEGER");
            entity.Property(card => card.CardName).HasColumnType("INTEGER");
            entity.Property(card => card.PlayCost).HasColumnType("INTEGER");
            entity.Property(card => card.UseCost).HasColumnType("INTEGER");
            entity.Property(card => card.Dp).HasColumnType("INTEGER");
            entity.Property(card => card.Level).HasColumnType("INTEGER");
            entity.HasMany(card => card.Aliases)
                .WithOne()
                .HasForeignKey(alias => alias.SetId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(card => card.Traits)
                .WithOne()
                .HasForeignKey(trait => trait.SetId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(card => card.Archetypes)
                .WithOne()
                .HasForeignKey(archetype => archetype.SetId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CardAliasEntity>(entity =>
        {
            entity.ToTable("CardAliases", table =>
                table.HasCheckConstraint("CK_CardAliases_AliasId", "AliasId BETWEEN -2147483648 AND 2147483647"));
            entity.HasKey(alias => new { alias.SetId, alias.AliasId });
            entity.Property(alias => alias.SetId).HasColumnType("TEXT");
            entity.Property(alias => alias.AliasId).HasColumnType("INTEGER");
        });

        modelBuilder.Entity<CardTraitEntity>(entity =>
        {
            entity.ToTable("CardTraits", table =>
                table.HasCheckConstraint("CK_CardTraits_Trait", "Trait BETWEEN 0 AND 65535"));
            entity.HasKey(trait => new { trait.SetId, trait.Trait });
            entity.Property(trait => trait.SetId).HasColumnType("TEXT");
            entity.Property(trait => trait.Trait).HasColumnType("INTEGER");
        });

        modelBuilder.Entity<CardArchetypeEntity>(entity =>
        {
            entity.ToTable("CardArchetypes", table =>
                table.HasCheckConstraint("CK_CardArchetypes_Archetype", "Archetype BETWEEN 0 AND 65535"));
            entity.HasKey(archetype => new { archetype.SetId, archetype.Archetype });
            entity.Property(archetype => archetype.SetId).HasColumnType("TEXT");
            entity.Property(archetype => archetype.Archetype).HasColumnType("INTEGER");
        });
    }
}

internal sealed class CardEntity
{
    public string SetId { get; set; } = null!;

    public int CardType { get; set; }

    public int DigimonColour { get; set; }

    public int OptionColour { get; set; }

    public int CardName { get; set; }

    public short PlayCost { get; set; }

    public short UseCost { get; set; }

    public int Dp { get; set; }

    public int Level { get; set; }

    public List<CardAliasEntity> Aliases { get; set; } = [];

    public List<CardTraitEntity> Traits { get; set; } = [];

    public List<CardArchetypeEntity> Archetypes { get; set; } = [];
}

internal sealed class CardAliasEntity
{
    public string SetId { get; set; } = null!;

    public int AliasId { get; set; }
}

internal sealed class CardTraitEntity
{
    public string SetId { get; set; } = null!;

    public int Trait { get; set; }
}

internal sealed class CardArchetypeEntity
{
    public string SetId { get; set; } = null!;

    public int Archetype { get; set; }
}
