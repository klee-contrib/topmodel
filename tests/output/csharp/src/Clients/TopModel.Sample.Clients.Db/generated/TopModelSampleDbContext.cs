////
//// ATTENTION CE FICHIER EST GENERE AUTOMATIQUEMENT !
////

using Microsoft.EntityFrameworkCore;
using TopModel.Sample.Clients.Db.Models.Common;
using TopModel.Sample.Clients.Db.Models.Restaurant;
using TopModel.Sample.Restaurant.Models;

namespace TopModel.Sample.Clients.Db;

/// <summary>
/// DbContext généré pour Entity Framework Core.
/// </summary>
public partial class TopModelSampleDbContext(DbContextOptions<TopModelSampleDbContext> options)
     : DbContext(options)
{
    /// <summary>
    /// Accès à l'entité Assiette.
    /// </summary>
    public DbSet<Assiette> Assiettes { get; set; }

    /// <summary>
    /// Accès à l'entité AvisClient.
    /// </summary>
    public DbSet<AvisClient> AvisClients { get; set; }

    /// <summary>
    /// Accès à l'entité CategoriePlat.
    /// </summary>
    public DbSet<CategoriePlat> CategoriePlats { get; set; }

    /// <summary>
    /// Accès à l'entité CategoriePlatRegion.
    /// </summary>
    public DbSet<CategoriePlatRegion> CategoriePlatRegions { get; set; }

    /// <summary>
    /// Accès à l'entité Client.
    /// </summary>
    public DbSet<Client> Clients { get; set; }

    /// <summary>
    /// Accès à l'entité Commande.
    /// </summary>
    public DbSet<Commande> Commandes { get; set; }

    /// <summary>
    /// Accès à l'entité CommandeHistorique.
    /// </summary>
    public DbSet<CommandeHistorique> CommandeHistoriques { get; set; }

    /// <summary>
    /// Accès à l'entité Couvert.
    /// </summary>
    public DbSet<Couvert> Couverts { get; set; }

    /// <summary>
    /// Accès à l'entité Departement.
    /// </summary>
    public DbSet<Departement> Departements { get; set; }

    /// <summary>
    /// Accès à l'entité Employe.
    /// </summary>
    public DbSet<Employe> Employes { get; set; }

    /// <summary>
    /// Accès à l'entité Facture.
    /// </summary>
    public DbSet<Facture> Factures { get; set; }

    /// <summary>
    /// Accès à l'entité Fournisseur.
    /// </summary>
    public DbSet<Fournisseur> Fournisseurs { get; set; }

    /// <summary>
    /// Accès à l'entité Lieu.
    /// </summary>
    public DbSet<Lieu> Lieux { get; set; }

    /// <summary>
    /// Accès à l'entité LigneCommande.
    /// </summary>
    public DbSet<LigneCommande> LigneCommandes { get; set; }

    /// <summary>
    /// Accès à l'entité LigneCommandeHistorique.
    /// </summary>
    public DbSet<LigneCommandeHistorique> LigneCommandeHistoriques { get; set; }

    /// <summary>
    /// Accès à l'entité Menu.
    /// </summary>
    public DbSet<Menu> Menus { get; set; }

    /// <summary>
    /// Accès à l'entité MenuPlat.
    /// </summary>
    public DbSet<MenuPlat> MenuPlats { get; set; }

    /// <summary>
    /// Accès à l'entité Paiement.
    /// </summary>
    public DbSet<Paiement> Paiements { get; set; }

    /// <summary>
    /// Accès à l'entité Personne.
    /// </summary>
    public DbSet<Personne> Personnes { get; set; }

    /// <summary>
    /// Accès à l'entité Plat.
    /// </summary>
    public DbSet<Plat> Plats { get; set; }

    /// <summary>
    /// Accès à l'entité PlatBoisson.
    /// </summary>
    public DbSet<PlatBoisson> PlatBoissons { get; set; }

    /// <summary>
    /// Accès à l'entité PlatDessert.
    /// </summary>
    public DbSet<PlatDessert> PlatDesserts { get; set; }

    /// <summary>
    /// Accès à l'entité PlatEntree.
    /// </summary>
    public DbSet<PlatEntree> PlatEntrees { get; set; }

    /// <summary>
    /// Accès à l'entité PlatPrincipal.
    /// </summary>
    public DbSet<PlatPrincipal> PlatPrincipaux { get; set; }

    /// <summary>
    /// Accès à l'entité Prestataire.
    /// </summary>
    public DbSet<Prestataire> Prestataires { get; set; }

    /// <summary>
    /// Accès à l'entité Promotion.
    /// </summary>
    public DbSet<Promotion> Promotions { get; set; }

    /// <summary>
    /// Accès à l'entité Region.
    /// </summary>
    public DbSet<Region> Regions { get; set; }

    /// <summary>
    /// Accès à l'entité Reservation.
    /// </summary>
    public DbSet<Reservation> Reservations { get; set; }

    /// <summary>
    /// Accès à l'entité Restaurant.
    /// </summary>
    public DbSet<Models.Restaurant.Restaurant> Restaurants { get; set; }

    /// <summary>
    /// Accès à l'entité Table.
    /// </summary>
    public DbSet<Table> Tables { get; set; }

    /// <summary>
    /// Accès à l'entité Translation.
    /// </summary>
    public DbSet<Translation> Translations { get; set; }

    /// <summary>
    /// Accès à l'entité Vaisselle.
    /// </summary>
    public DbSet<Vaisselle> Vaisselles { get; set; }

    /// <summary>
    /// Accès à l'entité Verre.
    /// </summary>
    public DbSet<Verre> Verres { get; set; }

    /// <summary>
    /// Personalisation du modèle.
    /// </summary>
    /// <param name="modelBuilder">L'objet de construction du modèle.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AvisClient>().HasOne(p => p.Client).WithMany(p => p.AvisClients).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AvisClient>().HasOne(p => p.Restaurant).WithMany(p => p.AvisClients).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CategoriePlatRegion>().HasOne<Region>().WithMany().HasForeignKey(p => p.RegionCode).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CategoriePlatRegion>().HasOne(p => p.CategoriePlat).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Commande>().HasOne(p => p.Client).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Commande>().HasOne<Table>().WithMany().HasForeignKey(p => p.TableId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Commande>().HasOne(p => p.Reservation).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Commande>().HasOne(p => p.AvisClient).WithOne().HasForeignKey<Commande>("AvisClientId").OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Departement>().HasOne<Region>().WithMany().HasForeignKey(p => p.RegionCode).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Employe>().HasOne(p => p.Restaurant).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Facture>().HasOne(p => p.Commande).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LigneCommande>().HasOne(p => p.Commande).WithMany(p => p.Lignes).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LigneCommande>().HasOne(p => p.Plat).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LigneCommandeHistorique>().HasOne<CommandeHistorique>().WithMany().HasForeignKey(p => p.CommandeHistoriqueId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Menu>().HasOne(p => p.Restaurant).WithMany(p => p.Menus).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MenuPlat>().HasOne(p => p.Menu).WithMany(p => p.Plats).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MenuPlat>().HasOne(p => p.Plat).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Paiement>().HasOne(p => p.Facture).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Personne>().HasOne<Departement>().WithMany().HasForeignKey(p => p.DepartementCode).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Plat>().HasOne(p => p.CategoriePlat).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Plat>().HasOne(p => p.Restaurant).WithMany(p => p.Plats).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Plat>().HasOne(p => p.RestaurantCreateur).WithMany().HasForeignKey("RestaurantIdCreateur").OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<PlatPrincipal>().HasOne(p => p.CategoriePlatOriginal).WithMany().HasForeignKey("CategoriePlatCodeOriginal").OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Promotion>().HasOne(p => p.Plat).WithOne(p => p.Promotion).HasForeignKey<Promotion>("PlatId").OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Promotion>().HasOne(p => p.Restaurant).WithMany(p => p.Promotions).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Reservation>().HasOne(p => p.Client).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Reservation>().HasOne<Table>().WithMany().HasForeignKey(p => p.TableId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Reservation>().HasOne(p => p.Restaurant).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Table>().HasOne<Models.Restaurant.Restaurant>().WithMany().HasForeignKey(p => p.RestaurantId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Vaisselle>().HasOne(p => p.Restaurant).WithMany().OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CategoriePlatRegion>().HasKey("RegionCode", "CategoriePlatCode");
        modelBuilder.Entity<MenuPlat>().HasKey("MenuId", "PlatId");
        modelBuilder.Entity<Paiement>().HasKey("FactureId", "SwileCardId");
        modelBuilder.Entity<Promotion>().HasKey("PlatId");
        modelBuilder.Entity<Translation>().HasKey(p => new { p.ResourceKey, p.Lang });

        modelBuilder.Entity<AvisClient>().Property("ClientId").HasColumnName("per_id");
        modelBuilder.Entity<AvisClient>().Property("RestaurantId").HasColumnName("lie_id");
        modelBuilder.Entity<CategoriePlat>().Property(p => p.Code).HasConversion<string>().HasMaxLength(10);
        modelBuilder.Entity<CategoriePlatRegion>().Property(p => p.RegionCode).HasConversion<string>().HasMaxLength(10);
        modelBuilder.Entity<CategoriePlatRegion>().Property("CategoriePlatCode").HasColumnName("cat_code").HasMaxLength(10);
        modelBuilder.Entity<Commande>().Property("ClientId").HasColumnName("per_id");
        modelBuilder.Entity<Commande>().Property("ReservationId").HasColumnName("rev_id");
        modelBuilder.Entity<Commande>().Property("StatutCommande").HasColumnName("stc_code");
        modelBuilder.Entity<Commande>().Property("AvisClientId").HasColumnName("avi_id");
        modelBuilder.Entity<CommandeHistorique>().Property("StatutCommande").HasColumnName("stc_code");
        modelBuilder.Entity<Departement>().Property(p => p.RegionCode).HasConversion<string>().HasMaxLength(10);
        modelBuilder.Entity<Employe>().Property("RestaurantId").HasColumnName("lie_id");
        modelBuilder.Entity<Facture>().Property("CommandeId").HasColumnName("com_id");
        modelBuilder.Entity<Facture>().Property(p => p.TypeFactureCode).HasConversion<string>().HasMaxLength(10);
        modelBuilder.Entity<LigneCommande>().Property("CommandeId").HasColumnName("com_id");
        modelBuilder.Entity<LigneCommande>().Property("PlatId").HasColumnName("pla_id");
        modelBuilder.Entity<Menu>().Property("RestaurantId").HasColumnName("lie_id");
        modelBuilder.Entity<MenuPlat>().Property("MenuId").HasColumnName("men_id");
        modelBuilder.Entity<MenuPlat>().Property("PlatId").HasColumnName("pla_id");
        modelBuilder.Entity<Paiement>().Property("FactureId").HasColumnName("id");
        modelBuilder.Entity<Plat>().Property("CategoriePlatCode").HasColumnName("cat_code").HasMaxLength(10);
        modelBuilder.Entity<Plat>().Property("RestaurantId").HasColumnName("lie_id");
        modelBuilder.Entity<Plat>().Property("RestaurantIdCreateur").HasColumnName("lie_id_createur");
        modelBuilder.Entity<PlatPrincipal>().Property("CategoriePlatCodeOriginal").HasColumnName("cat_code_original").HasMaxLength(10);
        modelBuilder.Entity<Promotion>().Property("PlatId").HasColumnName("pla_id");
        modelBuilder.Entity<Promotion>().Property("RestaurantId").HasColumnName("lie_id");
        modelBuilder.Entity<Region>().Property(p => p.Code).HasConversion<string>().HasMaxLength(10);
        modelBuilder.Entity<Reservation>().Property("ClientId").HasColumnName("per_id");
        modelBuilder.Entity<Reservation>().Property("RestaurantId").HasColumnName("lie_id");
        modelBuilder.Entity<Vaisselle>().Property("RestaurantId").HasColumnName("lie_id");

        modelBuilder.Entity<Commande>().Property(p => p.Id).UseIdentityColumn(2, 2);
        modelBuilder.Entity<LigneCommande>().Property(p => p.Id).UseIdentityColumn(2, 2);
        modelBuilder.HasSequence("seq_menu").StartsAt(1000).IncrementsBy(50);
        modelBuilder.Entity<Menu>().Property(p => p.Id).UseHiLo("seq_menu");
        modelBuilder.HasSequence("seq_plat").StartsAt(1000).IncrementsBy(50);
        modelBuilder.Entity<Plat>().Property(p => p.Id).UseHiLo("seq_plat");
        modelBuilder.HasSequence("seq_reservation").StartsAt(1000).IncrementsBy(50);
        modelBuilder.Entity<Reservation>().Property(p => p.Id).UseHiLo("seq_reservation");
        modelBuilder.HasSequence("seq_vaisselle").StartsAt(1000).IncrementsBy(50);
        modelBuilder.Entity<Assiette>().Property(p => p.Id).UseHiLo("seq_vaisselle");
        modelBuilder.Entity<Couvert>().Property(p => p.Id).UseHiLo("seq_vaisselle");
        modelBuilder.Entity<Verre>().Property(p => p.Id).UseHiLo("seq_vaisselle");

        modelBuilder.Entity<Lieu>()
            .HasDiscriminator<string>("lie_discriminator")
            .HasValue<Fournisseur>("FOURNISSEUR")
            .HasValue<Models.Restaurant.Restaurant>("RESTAURANT");
        modelBuilder.Entity<Plat>()
            .HasDiscriminator<CategoriePlat.Codes?>("CategoriePlatCode")
            .HasValue<Plat>(CategoriePlat.Autre.Code)
            .HasValue<PlatBoisson>(CategoriePlat.Boisson.Code)
            .HasValue<PlatDessert>(CategoriePlat.Dessert.Code)
            .HasValue<PlatEntree>(CategoriePlat.Entree.Code)
            .HasValue<PlatPrincipal>(CategoriePlat.Principal.Code);
        modelBuilder.Entity<Vaisselle>().UseTpcMappingStrategy();

        modelBuilder.Entity<AvisClient>().HasIndex("ClientId", "RestaurantId", "DateAvis").IsUnique();
        modelBuilder.Entity<CategoriePlat>().HasIndex(p => p.Ordre).IsUnique();
        modelBuilder.Entity<Employe>().HasIndex(p => p.Telephone);
        modelBuilder.Entity<Employe>().HasIndex(p => p.Matricule).IsUnique();
        modelBuilder.Entity<LigneCommande>().HasIndex("CommandeId", "PlatId").IsUnique();
        modelBuilder.Entity<MenuPlat>().HasIndex("MenuId", "Ordre").IsUnique();
        modelBuilder.Entity<Prestataire>().HasIndex(p => new { p.Nom, p.Prenom });
        modelBuilder.Entity<Prestataire>().HasIndex(p => p.Telephone);
        modelBuilder.Entity<Reservation>().HasIndex(p => new { p.TableId, p.DateReservation }).IsUnique();
        modelBuilder.Entity<Table>().HasIndex(p => new { p.RestaurantId, p.Numero }).IsUnique();

        modelBuilder.Entity<Translation>().HasIndex(p => p.ResourceKey);
        modelBuilder.Entity<CategoriePlat>().HasIndex(p => p.Libelle);
        modelBuilder.Entity<Departement>().HasIndex(p => p.Libelle);
        modelBuilder.Entity<Region>().HasIndex(p => p.Libelle);

        modelBuilder.Entity<Assiette>().HasData(
            new Assiette { Id = 1, Description = "Grande assiette", Taille = 29 });
        modelBuilder.Entity<CategoriePlat>().HasData(CategoriePlat.Values);
        modelBuilder.Entity<CategoriePlatRegion>().HasData(
            new { RegionCode = Region.Codes.IDF, CategoriePlatCode = CategoriePlat.Entree.Code },
            new { RegionCode = Region.Codes.IDF, CategoriePlatCode = CategoriePlat.Dessert.Code });
        modelBuilder.Entity<Couvert>().HasData(
            new Couvert { Id = 2, Description = "Fourchette" },
            new Couvert { Id = 3, Description = "Couteau" });
        modelBuilder.Entity<Departement>().HasData(Departement.Values);
        modelBuilder.Entity<Employe>().HasData(
            new { Id = Personne.MichelId, Nom = "Christophe", Prenom = "Michel", Matricule = Employe.MichelMatricule, DateCreation = DateTime.Parse("2026-01-01T00:00:00Z", null, System.Globalization.DateTimeStyles.AdjustToUniversal), DateEmbauche = DateTime.Parse("2026-01-01T00:00:00Z", null, System.Globalization.DateTimeStyles.AdjustToUniversal), RestaurantId = 1 });
        modelBuilder.Entity<Fournisseur>().HasData(
            new Fournisseur { Id = 2, Nom = "Pomona", Bio = true });
        modelBuilder.Entity<Personne>().HasData(
            new Personne { Id = Personne.JeanId, Nom = "Michel", Prenom = "Jean", DateCreation = DateTime.Parse("2026-01-01T00:00:00Z", null, System.Globalization.DateTimeStyles.AdjustToUniversal) });
        modelBuilder.Entity<Region>().HasData(
            new Region { Code = Region.Codes.IDF, Libelle = "restaurant.region.values.Idf" });
        modelBuilder.Entity<Models.Restaurant.Restaurant>().HasData(
            new { Id = 1, Nom = "Burger King", DateCreation = DateTime.Parse("1954-01-01T00:00:00Z", null, System.Globalization.DateTimeStyles.AdjustToUniversal) });

        AddComments(modelBuilder);
        AddFrResources(modelBuilder);
        AddDeResources(modelBuilder);
        AddEnResources(modelBuilder);
        OnModelCreatingPartial(modelBuilder);
    }

    partial void AddComments(ModelBuilder modelBuilder);

    partial void AddDeResources(ModelBuilder modelBuilder);

    partial void AddEnResources(ModelBuilder modelBuilder);

    partial void AddFrResources(ModelBuilder modelBuilder);

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
