-- Alexandre Gélinas
-- 26 Aout 2026
-- Projet d'integration pour la ville de Trois-Rivières - Code3R

-- CREATE DATABASE IF NOT EXISTS Code3R
--     CHARACTER SET utf8mb4;  pour des accents, des emojis ou plusieurs langues
    
-- USE Code3R;

-- Si vous avez besoin de reconstruire la base du début : 
-- SET FOREIGN_KEY_CHECKS = 0;
-- DROP TABLE IF EXISTS logs;
-- DROP TABLE IF EXISTS journal_audit;
-- DROP TABLE IF EXISTS consentement;
-- DROP TABLE IF EXISTS inscription;
-- DROP TABLE IF EXISTS image_activite;
-- DROP TABLE IF EXISTS pivotInterets;
-- DROP TABLE IF EXISTS pivotPublic;
-- DROP TABLE IF EXISTS interet;
-- DROP TABLE IF EXISTS public;
-- DROP TABLE IF EXISTS activite;
-- DROP TABLE IF EXISTS administrateur;
-- DROP TABLE IF EXISTS citoyen;
-- SET FOREIGN_KEY_CHECKS = 1;

CREATE TABLE citoyen
(
    id_citoyen         INT UNSIGNED AUTO_INCREMENT,
    prenom             VARCHAR(50) NOT NULL,
    nom                VARCHAR(50) NOT NULL,
    courriel           VARCHAR(254) NOT NULL,
    date_creation      DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    date_anonymisation DATETIME(6) NULL,

    CONSTRAINT pk_citoyen PRIMARY KEY (id_citoyen),
    CONSTRAINT uq_citoyen_courriel UNIQUE (courriel),
    CONSTRAINT ck_citoyen_prenom_non_vide CHECK (CHAR_LENGTH(TRIM(prenom)) > 0),
    CONSTRAINT ck_citoyen_nom_non_vide CHECK (CHAR_LENGTH(TRIM(nom)) > 0),
    CONSTRAINT ck_citoyen_courriel_non_vide CHECK (CHAR_LENGTH(TRIM(courriel)) > 0)
) ENGINE = InnoDB;

CREATE TABLE administrateur
(
    id_administrateur INT UNSIGNED AUTO_INCREMENT,
    prenom            VARCHAR(50) NOT NULL,
    nom               VARCHAR(50) NOT NULL,
    courriel          VARCHAR(254) NOT NULL,
    mot_de_passe_hash VARCHAR(255) NOT NULL,
    role              ENUM('administrateur', 'responsable')
                      NOT NULL DEFAULT 'responsable',
    est_actif         BOOLEAN NOT NULL DEFAULT TRUE,
    date_creation     DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),

    CONSTRAINT pk_administrateur PRIMARY KEY (id_administrateur),
    CONSTRAINT uq_administrateur_courriel UNIQUE (courriel),
    CONSTRAINT ck_administrateur_prenom_non_vide
        CHECK (CHAR_LENGTH(TRIM(prenom)) > 0),
    CONSTRAINT ck_administrateur_nom_non_vide
        CHECK (CHAR_LENGTH(TRIM(nom)) > 0),
    CONSTRAINT ck_administrateur_courriel_non_vide
        CHECK (CHAR_LENGTH(TRIM(courriel)) > 0)
) ENGINE = InnoDB;

CREATE TABLE activite
(
    id_activite         INT UNSIGNED AUTO_INCREMENT,
    nom                 VARCHAR(100) NOT NULL,
    description         VARCHAR(1000) NULL,
    date_heure_debut    DATETIME(6) NOT NULL,
    date_heure_fin      DATETIME(6) NOT NULL,
    lieu                VARCHAR(200) NULL,
    coordonnees         VARCHAR(60) NULL,
    nombre_places       INT UNSIGNED NOT NULL,
    statut              ENUM('ouverte', 'complete', 'terminee', 'annulee')
                        NOT NULL DEFAULT 'ouverte',
    id_administrateur   INT UNSIGNED NOT NULL,
    date_creation       DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    date_modification   DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
                        ON UPDATE CURRENT_TIMESTAMP(6),
    MobiliteReduite     BOOLEAN NOT NULL DEFAULT FALSE,

    CONSTRAINT pk_activite PRIMARY KEY (id_activite),
    CONSTRAINT fk_activite_administrateur
        FOREIGN KEY (id_administrateur)
        REFERENCES administrateur(id_administrateur),
    CONSTRAINT ck_activite_nom_non_vide CHECK (CHAR_LENGTH(TRIM(nom)) > 0),
    CONSTRAINT ck_activite_lieu_non_vide CHECK (CHAR_LENGTH(TRIM(lieu)) > 0),
    CONSTRAINT ck_activite_dates CHECK (date_heure_fin > date_heure_debut),
    CONSTRAINT ck_activite_nombre_places CHECK (nombre_places > 0)
) ENGINE = InnoDB;

CREATE TABLE image_activite
(
    id_image_activite INT UNSIGNED AUTO_INCREMENT,
    id_activite       INT UNSIGNED NOT NULL,
    nom_fichier       VARCHAR(100) NOT NULL,
    est_principale    BOOLEAN NOT NULL DEFAULT FALSE,
    date_ajout        DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),

    CONSTRAINT pk_image_activite PRIMARY KEY (id_image_activite),
    CONSTRAINT fk_image_activite_activite
        FOREIGN KEY (id_activite)
        REFERENCES activite(id_activite),
    CONSTRAINT uq_image_activite_nom_fichier UNIQUE (nom_fichier),
    CONSTRAINT ck_image_activite_nom_fichier_non_vide
        CHECK (CHAR_LENGTH(TRIM(nom_fichier)) > 0)
) ENGINE = InnoDB;

CREATE TABLE interet
(
    id_interet  INT UNSIGNED AUTO_INCREMENT,
    nom_interet VARCHAR(100) NOT NULL,

    CONSTRAINT pk_interet PRIMARY KEY (id_interet)
) ENGINE = InnoDB;

CREATE TABLE pivotInterets
(
    id_interet  INT UNSIGNED NOT NULL,
    id_activite INT UNSIGNED NOT NULL,

    CONSTRAINT pk_pivot_interets PRIMARY KEY (id_interet, id_activite),
    CONSTRAINT fk_id_interet
        FOREIGN KEY (id_interet)
        REFERENCES interet(id_interet),
    CONSTRAINT fk_id_activite
        FOREIGN KEY (id_activite)
        REFERENCES activite(id_activite)
) ENGINE = InnoDB;

CREATE TABLE public
(
    id_public INT UNSIGNED AUTO_INCREMENT,
    nom_public VARCHAR(100) NOT NULL,

    CONSTRAINT pk_public PRIMARY KEY (id_public)
) ENGINE = InnoDB;

CREATE TABLE pivotPublic
(
    id_public   INT UNSIGNED NOT NULL,
    id_activite INT UNSIGNED NOT NULL,

    CONSTRAINT pk_pivot_public PRIMARY KEY (id_public, id_activite),
    CONSTRAINT fk_id_public
        FOREIGN KEY (id_public)
        REFERENCES `public`(id_public),
    CONSTRAINT fk_id_activite_public
        FOREIGN KEY (id_activite)
        REFERENCES activite(id_activite)
) ENGINE = InnoDB;

CREATE TABLE inscription
(
    id_inscription   INT UNSIGNED AUTO_INCREMENT,
    id_citoyen       INT UNSIGNED NOT NULL,
    id_activite      INT UNSIGNED NOT NULL,
    token_desinscription VARCHAR(64) NOT NULL,
    date_inscription DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    date_expiration  DATETIME(6) NULL,
    statut           ENUM('en_attente', 'confirmee', 'file_non_confirmee',
                          'file_attente', 'annulee', 'expiree')
                     NOT NULL DEFAULT 'en_attente',
    date_annulation  DATETIME(6) NULL,
    date_modification DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
                      ON UPDATE CURRENT_TIMESTAMP(6),

    CONSTRAINT pk_inscription PRIMARY KEY (id_inscription),
    CONSTRAINT uq_inscription_token_desinscription UNIQUE (token_desinscription),
    CONSTRAINT fk_inscription_citoyen
        FOREIGN KEY (id_citoyen)
        REFERENCES citoyen(id_citoyen),
    CONSTRAINT fk_inscription_activite
        FOREIGN KEY (id_activite)
        REFERENCES activite(id_activite),
    CONSTRAINT uq_inscription_citoyen_activite
        UNIQUE (id_citoyen, id_activite),
    CONSTRAINT ck_inscription_date_annulation
        CHECK (
            (statut IN ('annulee', 'expiree') AND date_annulation IS NOT NULL)
            OR
            (statut NOT IN ('annulee', 'expiree') AND date_annulation IS NULL)
        )
) ENGINE = InnoDB;

CREATE TABLE consentement
(
    id_consentement   INT UNSIGNED AUTO_INCREMENT,
    id_inscription    INT UNSIGNED NOT NULL,
    accepte           BOOLEAN NOT NULL,
    version_avis      VARCHAR(30) NOT NULL,
    date_consentement DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    date_retrait      DATETIME(6) NULL,

    CONSTRAINT pk_consentement PRIMARY KEY (id_consentement),
    CONSTRAINT fk_consentement_inscription
        FOREIGN KEY (id_inscription)
        REFERENCES inscription(id_inscription),
    CONSTRAINT uq_consentement_inscription UNIQUE (id_inscription),
    CONSTRAINT ck_consentement_version_avis_non_vide
        CHECK (CHAR_LENGTH(TRIM(version_avis)) > 0),
    CONSTRAINT ck_consentement_date_retrait
        CHECK (date_retrait IS NULL OR date_retrait >= date_consentement)
) ENGINE = InnoDB;

CREATE TABLE journal_audit
(
    id_journal        BIGINT UNSIGNED AUTO_INCREMENT,
    id_administrateur INT UNSIGNED NULL,
    action            VARCHAR(50) NOT NULL,
    type_entite       VARCHAR(50) NOT NULL,
    id_entite         INT UNSIGNED NULL,
    details           VARCHAR(2000) NULL,
    date_action       DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),

    CONSTRAINT pk_journal_audit PRIMARY KEY (id_journal),
    CONSTRAINT fk_journal_audit_administrateur
        FOREIGN KEY (id_administrateur)
        REFERENCES administrateur(id_administrateur),
    CONSTRAINT ck_journal_audit_action_non_vide
        CHECK (CHAR_LENGTH(TRIM(action)) > 0),
    CONSTRAINT ck_journal_audit_type_entite_non_vide
        CHECK (CHAR_LENGTH(TRIM(type_entite)) > 0)
) ENGINE = InnoDB;

CREATE INDEX ix_activite_date_debut_statut
    ON activite(date_heure_debut, statut);

CREATE INDEX ix_inscription_activite_statut
    ON inscription(id_activite, statut);

CREATE INDEX ix_inscription_expiration
    ON inscription(statut, date_expiration);
    
CREATE INDEX ix_image_activite_activite
    ON image_activite(id_activite, est_principale);

CREATE INDEX ix_journal_audit_date_action
    ON journal_audit(date_action);


CREATE TABLE logs
(
    id_log INT auto_increment PRIMARY KEY,
    table_change ENUM('Activite', 'Public','Interet','Citoyen','Inscription'),
    admin_responsable VARCHAR(50),
    nom_changement VARCHAR(50),
    date_changment DATETIME (6),
    nature_changement ENUM('Modifier', 'Ajouter','Supprimer','Annuler','Anonymiser','Reouvrir')
) ENGINE = InnoDB;


DELIMITER //

CREATE TRIGGER after_inscription_insert

AFTER INSERT ON inscription

FOR EACH ROW

BEGIN

    DECLARE nb_inscriptions INT;
    DECLARE nb_places INT;

    -- Compter les inscriptions pour cette activité

    SELECT COUNT(*)
    INTO nb_inscriptions
    FROM inscription
    WHERE id_activite = NEW.id_activite;

    -- Récupérer le nombre de places disponibles

    SELECT nombre_places
    INTO nb_places
    FROM activite
    WHERE id_activite = NEW.id_activite;

    -- Si toutes les places sont occupées

    IF nb_inscriptions >= nb_places THEN
        UPDATE activite
        SET statut = 'complete'
        WHERE id_activite = NEW.id_activite;
    END IF;

END //

DELIMITER ;


DELIMITER //

CREATE TRIGGER annule_inscription_insert

AFTER UPDATE ON inscription

FOR EACH ROW

BEGIN

    DECLARE nb_inscriptions INT;
    DECLARE nb_places INT;

    -- Compter les inscriptions pour cette activité

    SELECT COUNT(*)
    INTO nb_inscriptions
    FROM inscription
    WHERE id_activite = NEW.id_activite AND statut IN ('confirmee', 'file_non_confirmee', 'file_attente', 'en_attente');

    -- Récupérer le nombre de places disponibles

    SELECT nombre_places
    INTO nb_places
    FROM activite
    WHERE id_activite = NEW.id_activite;

    -- Si toutes les places sont occupées

    IF nb_inscriptions < nb_places THEN
        UPDATE activite
        SET statut = 'ouverte'
        WHERE id_activite = NEW.id_activite;
    END IF;

END //

DELIMITER ;

-- ALTER TABLE activite
-- ADD mobiliteReduite bool default false;