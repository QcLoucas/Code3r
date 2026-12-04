using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Portail3R.Data.Entities;

namespace Portail3R.Data;

public partial class EngagementCitoyenDbContext : DbContext
{
    public EngagementCitoyenDbContext(DbContextOptions<EngagementCitoyenDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Activite> Activites { get; set; }

    public virtual DbSet<Administrateur> Administrateurs { get; set; }

    public virtual DbSet<Citoyen> Citoyens { get; set; }

    public virtual DbSet<Consentement> Consentements { get; set; }

    public virtual DbSet<Inscription> Inscriptions { get; set; }

    public virtual DbSet<ImageActivite> ImagesActivite { get; set; }

    public virtual DbSet<JournalAudit> JournalAudits { get; set; }

    public virtual DbSet<Log> Logs { get; set; }

    public virtual DbSet<Interet> Interets { get; set; }

    public virtual DbSet<PivotInteret> PivotInterets { get; set; }

    public virtual DbSet<Public> Publics { get; set; }

    public virtual DbSet<PivotPublic> PivotPublics { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .UseCollation("utf8mb4_0900_ai_ci")
            .HasCharSet("utf8mb4");

        modelBuilder.Entity<Activite>(entity =>
        {
            entity.HasKey(e => e.IdActivite).HasName("PRIMARY");

            entity.ToTable("activite");

            entity.HasIndex(e => e.IdAdministrateur, "fk_activite_administrateur");

            entity.HasIndex(e => new { e.DateHeureDebut, e.Statut }, "ix_activite_date_debut_statut");

            entity.Property(e => e.IdActivite).HasColumnName("id_activite");
            entity.Property(e => e.DateCreation)
                .HasMaxLength(6)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)")
                .HasColumnName("date_creation");
            entity.Property(e => e.DateHeureDebut)
                .HasMaxLength(6)
                .HasColumnName("date_heure_debut");
            entity.Property(e => e.DateHeureFin)
                .HasMaxLength(6)
                .HasColumnName("date_heure_fin");
            entity.Property(e => e.DateModification)
                .HasMaxLength(6)
                .ValueGeneratedOnAddOrUpdate()
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)")
                .HasColumnName("date_modification");
            entity.Property(e => e.Description)
                .HasMaxLength(1000)
                .HasColumnName("description");
            entity.Property(e => e.IdAdministrateur).HasColumnName("id_administrateur");
            entity.Property(e => e.Lieu)
                .HasMaxLength(200)
                .HasColumnName("lieu");
            entity.Property(e => e.Coordonnees)
                .HasMaxLength(60)
                .HasColumnName("coordonnees");
            entity.Property(e => e.Nom)
                .HasMaxLength(100)
                .HasColumnName("nom");
            entity.Property(e => e.NombrePlaces).HasColumnName("nombre_places");
            entity.Property(e => e.Statut)
                .HasDefaultValueSql("'ouverte'")
                .HasColumnType("enum('ouverte')")
                .HasColumnName("statut");

            entity.HasOne(d => d.IdAdministrateurNavigation).WithMany(p => p.Activites)
                .HasForeignKey(d => d.IdAdministrateur)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_activite_administrateur");
        });

        modelBuilder.Entity<ImageActivite>(entity =>
        {
            entity.HasKey(e => e.IdImageActivite).HasName("PRIMARY");

            entity.ToTable("image_activite");

            entity.HasIndex(e => e.NomFichier, "uq_image_activite_nom_fichier").IsUnique();

            entity.HasIndex(e => new { e.IdActivite, e.EstPrincipale }, "ix_image_activite_activite");

            entity.Property(e => e.IdImageActivite).HasColumnName("id_image_activite");
            entity.Property(e => e.IdActivite).HasColumnName("id_activite");
            entity.Property(e => e.NomFichier)
                .HasMaxLength(100)
                .HasColumnName("nom_fichier");
            entity.Property(e => e.EstPrincipale).HasColumnName("est_principale");
            entity.Property(e => e.DateAjout)
                .HasMaxLength(6)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)")
                .HasColumnName("date_ajout");

            entity.HasOne(d => d.IdActiviteNavigation).WithMany(p => p.Images)
                .HasForeignKey(d => d.IdActivite)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_image_activite_activite");
        });

        modelBuilder.Entity<Administrateur>(entity =>
        {
            entity.HasKey(e => e.IdAdministrateur).HasName("PRIMARY");

            entity.ToTable("administrateur");

            entity.HasIndex(e => e.Courriel, "uq_administrateur_courriel").IsUnique();

            entity.Property(e => e.IdAdministrateur).HasColumnName("id_administrateur");
            entity.Property(e => e.Courriel)
                .HasMaxLength(254)
                .HasColumnName("courriel");
            entity.Property(e => e.DateCreation)
                .HasMaxLength(6)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)")
                .HasColumnName("date_creation");
            entity.Property(e => e.EstActif)
                .IsRequired()
                .HasDefaultValueSql("'1'")
                .HasColumnName("est_actif");
            entity.Property(e => e.MotDePasseHash)
                .HasMaxLength(255)
                .HasColumnName("mot_de_passe_hash");
            entity.Property(e => e.Nom)
                .HasMaxLength(50)
                .HasColumnName("nom");
            entity.Property(e => e.Prenom)
                .HasMaxLength(50)
                .HasColumnName("prenom");
            entity.Property(e => e.Role)
                .HasDefaultValueSql("'responsable'")
                .HasColumnType("enum('administrateur','responsable')")
                .HasColumnName("role");
        });

        modelBuilder.Entity<Citoyen>(entity =>
        {
            entity.HasKey(e => e.IdCitoyen).HasName("PRIMARY");

            entity.ToTable("citoyen");

            entity.HasIndex(e => e.Courriel, "uq_citoyen_courriel").IsUnique();

            entity.Property(e => e.IdCitoyen).HasColumnName("id_citoyen");
            entity.Property(e => e.Courriel)
                .HasMaxLength(254)
                .HasColumnName("courriel");
            entity.Property(e => e.DateAnonymisation)
                .HasMaxLength(6)
                .HasColumnName("date_anonymisation");
            entity.Property(e => e.DateCreation)
                .HasMaxLength(6)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)")
                .HasColumnName("date_creation");
            entity.Property(e => e.Nom)
                .HasMaxLength(50)
                .HasColumnName("nom");
            entity.Property(e => e.Prenom)
                .HasMaxLength(50)
                .HasColumnName("prenom");
        });

        modelBuilder.Entity<Consentement>(entity =>
        {
            entity.HasKey(e => e.IdConsentement).HasName("PRIMARY");

            entity.ToTable("consentement");

            entity.HasIndex(e => e.IdInscription, "uq_consentement_inscription").IsUnique();

            entity.Property(e => e.IdConsentement).HasColumnName("id_consentement");
            entity.Property(e => e.Accepte).HasColumnName("accepte");
            entity.Property(e => e.DateConsentement)
                .HasMaxLength(6)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)")
                .HasColumnName("date_consentement");
            entity.Property(e => e.DateRetrait)
                .HasMaxLength(6)
                .HasColumnName("date_retrait");
            entity.Property(e => e.IdInscription).HasColumnName("id_inscription");
            entity.Property(e => e.VersionAvis)
                .HasMaxLength(30)
                .HasColumnName("version_avis");

            entity.HasOne(d => d.IdInscriptionNavigation).WithOne(p => p.Consentement)
                .HasForeignKey<Consentement>(d => d.IdInscription)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_consentement_inscription");
        });

        modelBuilder.Entity<Inscription>(entity =>
        {
            entity.HasKey(e => e.IdInscription).HasName("PRIMARY");

            entity.ToTable("inscription");

            entity.HasIndex(e => new { e.IdActivite, e.Statut }, "ix_inscription_activite_statut");

            entity.HasIndex(e => new { e.IdCitoyen, e.IdActivite }, "uq_inscription_citoyen_activite").IsUnique();
            entity.HasIndex(e => e.TokenDesinscription, "uq_inscription_token_desinscription").IsUnique();

            entity.Property(e => e.IdInscription).HasColumnName("id_inscription");
            entity.Property(e => e.DateAnnulation)
                .HasMaxLength(6)
                .HasColumnName("date_annulation");
            entity.Property(e => e.DateInscription)
                .HasMaxLength(6)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)")
                .HasColumnName("date_inscription");
            entity.Property(e => e.DateModification)
                .HasMaxLength(6)
                .ValueGeneratedOnAddOrUpdate()
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)")
                .HasColumnName("date_modification");
            entity.Property(e => e.IdActivite).HasColumnName("id_activite");
            entity.Property(e => e.IdCitoyen).HasColumnName("id_citoyen");
            entity.Property(e => e.TokenDesinscription)
                .HasMaxLength(64)
                .IsRequired()
                .HasColumnName("token_desinscription");
            entity.Property(e => e.Statut)
                .HasDefaultValueSql("'en_attente'")
                .HasColumnType("enum('en_attente','confirmee','file_non_confirmee','file_attente','annulee','expiree')")
                .HasColumnName("statut");
            entity.Property(e => e.DateExpiration)
                .HasMaxLength(6)
                .HasColumnName("date_expiration");

            entity.HasOne(d => d.IdActiviteNavigation).WithMany(p => p.Inscriptions)
                .HasForeignKey(d => d.IdActivite)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_inscription_activite");

            entity.HasOne(d => d.IdCitoyenNavigation).WithMany(p => p.Inscriptions)
                .HasForeignKey(d => d.IdCitoyen)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_inscription_citoyen");
        });

        modelBuilder.Entity<JournalAudit>(entity =>
        {
            entity.HasKey(e => e.IdJournal).HasName("PRIMARY");

            entity.ToTable("journal_audit");

            entity.HasIndex(e => e.IdAdministrateur, "fk_journal_audit_administrateur");

            entity.HasIndex(e => e.DateAction, "ix_journal_audit_date_action");

            entity.Property(e => e.IdJournal).HasColumnName("id_journal");
            entity.Property(e => e.Action)
                .HasMaxLength(50)
                .HasColumnName("action");
            entity.Property(e => e.DateAction)
                .HasMaxLength(6)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)")
                .HasColumnName("date_action");
            entity.Property(e => e.Details)
                .HasMaxLength(2000)
                .HasColumnName("details");
            entity.Property(e => e.IdAdministrateur).HasColumnName("id_administrateur");
            entity.Property(e => e.IdEntite).HasColumnName("id_entite");
            entity.Property(e => e.TypeEntite)
                .HasMaxLength(50)
                .HasColumnName("type_entite");

            entity.HasOne(d => d.IdAdministrateurNavigation).WithMany(p => p.JournalAudits)
                .HasForeignKey(d => d.IdAdministrateur)
                .HasConstraintName("fk_journal_audit_administrateur");
        });

        modelBuilder.Entity<Log>(entity =>
        {
            entity.HasKey(e => e.IdLog).HasName("PRIMARY");

            entity.ToTable("logs");

            entity.Property(e => e.IdLog)
                .ValueGeneratedOnAdd()
                .HasColumnName("id_log");
            entity.Property(e => e.TableChange)
                .HasColumnType("enum('Activite','Public','Interet','Citoyen')")
                .HasColumnName("table_change");
            entity.Property(e => e.AdminResponsable)
                .HasMaxLength(50)
                .HasColumnName("admin_responsable");
            entity.Property(e => e.NomChangement)
                .HasMaxLength(50)
                .HasColumnName("nom_changement");
            entity.Property(e => e.DateChangement)
                .HasColumnType("datetime(6)")
                .HasColumnName("date_changment");
            entity.Property(e => e.NatureChangement)
                .HasColumnType("enum('Modifier','Ajouter','Supprimer','Annuler','Anonymiser')")
                .HasColumnName("nature_changement");
        });

        modelBuilder.Entity<Interet>(entity =>
        {
            entity.HasKey(e => e.IdInteret).HasName("PRIMARY");

            entity.ToTable("interet");

            entity.Property(e => e.IdInteret).HasColumnName("id_interet");
            entity.Property(e => e.NomInteret)
                .HasMaxLength(100)
                .HasColumnName("nom_interet");
        });

        modelBuilder.Entity<PivotInteret>(entity =>
        {
            entity.HasKey(e => new { e.IdInteret, e.IdActivite }).HasName("PRIMARY");

            entity.ToTable("pivotInterets");

            entity.Property(e => e.IdInteret).HasColumnName("id_interet");
            entity.Property(e => e.IdActivite).HasColumnName("id_activite");

            entity.HasOne(e => e.Interet)
                .WithMany(i => i.PivotInterets)
                .HasForeignKey(e => e.IdInteret)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_id_interet");

            entity.HasOne(e => e.Activite)
                .WithMany(a => a.PivotInterets)
                .HasForeignKey(e => e.IdActivite)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_id_activite");
        });

        modelBuilder.Entity<Public>(entity =>
        {
            entity.HasKey(e => e.IdPublic).HasName("PRIMARY");

            entity.ToTable("public");

            entity.Property(e => e.IdPublic).HasColumnName("id_public");
            entity.Property(e => e.NomPublic)
                .HasMaxLength(100)
                .HasColumnName("nom_public");
        });

        modelBuilder.Entity<PivotPublic>(entity =>
        {
            entity.HasKey(e => new { e.IdPublic, e.IdActivite }).HasName("PRIMARY");

            entity.ToTable("pivotPublic");

            entity.Property(e => e.IdPublic).HasColumnName("id_public");
            entity.Property(e => e.IdActivite).HasColumnName("id_activite");

            entity.HasOne(e => e.Public)
                .WithMany(p => p.PivotPublics)
                .HasForeignKey(e => e.IdPublic)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_id_public");

            entity.HasOne(e => e.Activite)
                .WithMany(a => a.PivotPublics)
                .HasForeignKey(e => e.IdActivite)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_id_activite_public");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
