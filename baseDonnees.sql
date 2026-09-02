-----------------------------------------------------------------------------------------------------
-- Alexandre Gélinas
-- 28 Aout 2026
-- Projet d'integration - Base de données
-----------------------------------------------------------------------------------------------------

-- Seulement pour refaire la BD si problèmes
/*
DROP TABLE IF EXISTS consentement;
DROP TABLE IF EXISTS inscription;
DROP TABLE IF EXISTS activite;
DROP TABLE IF EXISTS administrateur;
DROP TABLE IF EXISTS citoyen;
*/

-- Tables -------------------------------------------------------------------------------------------

CREATE TABLE citoyen (
    id_citoyen INT AUTO_INCREMENT PRIMARY KEY,
    prenom VARCHAR(50) NOT NULL,
    nom VARCHAR(50) NOT NULL,
    courriel VARCHAR(100) NOT NULL UNIQUE,
    date_creation DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

    -- avec un trigger on vas pouvoir regarder les dates et quand la date arrive à un mois, supprimer
    -- *** si la personne s'inscrit 2-3 mois avant l'activité que faire(suppression apres 30jours)
    -- *** est-ce que la personne doit se refaire un profil à chaque fois?

    CREATE TABLE administrateur (
    id_administrateur INT AUTO_INCREMENT PRIMARY KEY,
    prenom VARCHAR(50) NOT NULL,
    nom VARCHAR(50) NOT NULL,
    courriel VARCHAR(100) NOT NULL UNIQUE,
    mot_de_passe_hash VARCHAR(255) NOT NULL,
    role ENUM(
        'administrateur', -- peux créer, modifier, supprimer une activité
        'responsable' -- peux consulter l'activité et imprimer la liste des gens inscrit (CSV)
    ) NOT NULL DEFAULT 'responsable'
);

CREATE TABLE activite (
    id_activite INT AUTO_INCREMENT PRIMARY KEY,
    nom_activite VARCHAR(100) NOT NULL,
    description VARCHAR(255),
    date_activite DATE NOT NULL,
    heure_debut TIME NOT NULL,
    heure_fin TIME NOT NULL,
    lieu VARCHAR(100) NOT NULL,
    nombre_places INT NOT NULL,
    statut ENUM(
        'ouverte',
        'complete',
        'terminee',
        'annulee'
    ) NOT NULL DEFAULT 'ouverte',
    id_administrateur INT NOT NULL,
    FOREIGN KEY (id_administrateur)
        REFERENCES administrateur(id_administrateur)
);

CREATE TABLE inscription (
    id_inscription INT AUTO_INCREMENT PRIMARY KEY,
    date_inscription DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    statut VARCHAR(20) NOT NULL DEFAULT 'confirmee',
    id_citoyen INT NOT NULL,
    id_activite INT NOT NULL,
    FOREIGN KEY (id_citoyen) REFERENCES citoyen(id_citoyen),
    FOREIGN KEY (id_activite) REFERENCES activite(id_activite),
    UNIQUE (id_citoyen, id_activite)
);

CREATE TABLE consentement (
    id_consentement INT AUTO_INCREMENT PRIMARY KEY,
    accepte BOOLEAN NOT NULL,
    date_consentement DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    id_citoyen INT NOT NULL,
    FOREIGN KEY (id_citoyen) REFERENCES citoyen(id_citoyen)
);

-- Triggers ----------------------------------------------------------------------------------------

DELIMITER $$

-- Vérifier si les informations font du sens avant la création de l'activite
CREATE TRIGGER avant_ajout_activite
BEFORE INSERT ON activite
FOR EACH ROW
BEGIN
    IF NEW.heure_fin <= NEW.heure_debut THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'L''heure de fin doit être après l''heure de début.';
    END IF;

    IF NEW.nombre_places <= 0 THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Le nombre de places doit être supérieur à zéro.';
    END IF;
END$$

-- Vérifier si les information font du sens avant la modification de l'activite
CREATE TRIGGER avant_modification_activite
BEFORE INSERT ON activite
FOR EACH ROW
BEGIN
    IF NEW.heure_fin <= NEW.heure_debut THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'L''heure de fin doit être après l''heure de début.';
    END IF;

    IF NEW.nombre_places <= 0 THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Le nombre de places doit être supérieur à zéro.';
    END IF;
END$$

-- Mettre l'activité à complète après la dernière inscription disponible
CREATE TRIGGER apres_ajout_inscription
AFTER INSERT ON inscription
FOR EACH ROW
BEGIN
    DECLARE places_maximum INT;
    DECLARE inscriptions_actuelles INT;

    SELECT nombre_places
    INTO places_maximum
    FROM activite
    WHERE id_activite = NEW.id_activite;

    SELECT COUNT(*)
    INTO inscriptions_actuelles
    FROM inscription
    WHERE id_activite = NEW.id_activite
      AND statut = 'confirmee';

    IF inscriptions_actuelles >= places_maximum THEN
        UPDATE activite
        SET statut = 'complete'
        WHERE id_activite = NEW.id_activite;
    END IF;
END$$

-- Mettre l'activité à ouverte si une place se libère
CREATE TRIGGER apres_retraction_inscription
AFTER DELETE ON inscription
FOR EACH ROW
BEGIN

DELIMITER ;