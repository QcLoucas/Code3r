-- Prend le premier administrateur existant. Si aucun n'existe, @admin reste NULL
-- et l'INSERT plus bas échoue (id_administrateur est NOT NULL), ce qui arrête le script.
SET @admin = (SELECT id_administrateur
              FROM administrateur
              WHERE role = 'administrateur'
              ORDER BY id_administrateur
              LIMIT 1);

SELECT IF(@admin IS NULL, 'ERREUR : aucun administrateur', CONCAT('Admin utilisé : ', @admin)) AS verification;

-- Date de référence : aujourd'hui. Les activités sont toujours dans le futur,
-- peu importe le jour où le script est lancé.
SET @base = CURDATE();

-- Nettoyage : on vide aussi tout ce qui pointe vers activite,
SET FOREIGN_KEY_CHECKS = 0;
TRUNCATE TABLE consentement;
TRUNCATE TABLE image_activite;
TRUNCATE TABLE inscription;
TRUNCATE TABLE pivotInterets;
TRUNCATE TABLE pivotPublic;
TRUNCATE TABLE activite;
SET FOREIGN_KEY_CHECKS = 1;

-- 15 activités. TRUNCATE remet les id à 1, donc l'ordre des lignes = id_activite (1 à 15).
-- Les cas limites sont indiqués à droite de chaque ligne.
INSERT INTO activite
  (nom, description, date_heure_debut, date_heure_fin, lieu, coordonnees, nombre_places, statut, id_administrateur, MobiliteReduite)
VALUES
-- 1 : activité normale
('Corvée de nettoyage des berges', 'Nettoyage collectif des berges du fleuve. Gants et sacs fournis, apportez une bouteille d''eau.', @base + INTERVAL 3 DAY + INTERVAL 9 HOUR, @base + INTERVAL 3 DAY + INTERVAL 12 HOUR, 'Parc portuaire', '46.3425, -72.5410', 40, 'ouverte', @admin, FALSE),
-- 2 : PLUSIEURS IMAGES (3 images, galerie dans Register)
('Atelier de compostage domestique', 'Apprenez à composter à la maison : choix du bac, matières acceptées, résolution des problèmes courants.', @base + INTERVAL 7 DAY + INTERVAL 18 HOUR, @base + INTERVAL 7 DAY + INTERVAL 20 HOUR, 'Bibliothèque municipale', '46.3490, -72.5530', 25, 'ouverte', @admin, FALSE),
-- 3 : activité normale
('Tournoi amical de volleyball', 'Tournoi récréatif mixte, équipes de six. Inscription individuelle, les équipes sont formées sur place.', @base + INTERVAL 10 DAY + INTERVAL 13 HOUR, @base + INTERVAL 10 DAY + INTERVAL 17 HOUR, 'Parc Pie-XII', '46.3585, -72.5650', 36, 'ouverte', @admin, FALSE),
-- 4 : MOBILITÉ RÉDUITE
('Consultation publique : réaménagement du parc', 'Venez donner votre avis sur le futur aménagement du parc de quartier avec les urbanistes de la Ville.', @base + INTERVAL 13 DAY + INTERVAL 19 HOUR, @base + INTERVAL 13 DAY + INTERVAL 21 HOUR, 'Hôtel de Ville', '46.3432, -72.5477', 80, 'ouverte', @admin, TRUE),
-- 5 : SANS IMAGE (logo V3R) + MOBILITÉ RÉDUITE
('Café-rencontre intergénérationnel', 'Discussion informelle entre aînés et jeunes autour d''un café. Aucune préparation requise.', @base + INTERVAL 15 DAY + INTERVAL 14 HOUR, @base + INTERVAL 15 DAY + INTERVAL 16 HOUR, 'Centre communautaire', '46.3510, -72.5590', 20, 'ouverte', @admin, TRUE),
-- 6 : activité normale
('Plantation d''arbres en famille', 'Participez à la plantation de jeunes arbres dans le quartier. Activité adaptée aux enfants dès 6 ans.', @base + INTERVAL 17 DAY + INTERVAL 10 HOUR, @base + INTERVAL 17 DAY + INTERVAL 13 HOUR, 'Parc Champlain', '46.3380, -72.5360', 60, 'ouverte', @admin, FALSE),
-- 7 : activité normale
('Atelier de réparation de vélos', 'Des bénévoles vous aident à entretenir et réparer votre vélo. Apportez-le avec vos outils si possible.', @base + INTERVAL 24 DAY + INTERVAL 10 HOUR, @base + INTERVAL 24 DAY + INTERVAL 15 HOUR, 'Atelier communautaire', '46.3470, -72.5520', 15, 'ouverte', @admin, FALSE),
-- 8 : UNE SEULE PLACE (test de la dernière place : le premier qui remplit le formulaire l'emporte)
('Initiation au numérique pour aînés (1 place)', 'Utilisation du téléphone intelligent, des courriels et des services en ligne de la Ville.', @base + INTERVAL 27 DAY + INTERVAL 13 HOUR, @base + INTERVAL 27 DAY + INTERVAL 15 HOUR, 'Bibliothèque municipale', '46.3490, -72.5530', 1, 'ouverte', @admin, FALSE),
-- 9 : activité normale
('Marche exploratoire de quartier', 'Parcours collectif pour repérer les obstacles et les points à améliorer en matière de sécurité et d''accessibilité.', @base + INTERVAL 29 DAY + INTERVAL 18 HOUR, @base + INTERVAL 29 DAY + INTERVAL 20 HOUR, 'Place de l''Église', '46.3440, -72.5450', 30, 'ouverte', @admin, FALSE),
-- 10 : activité normale
('Cinéma en plein air', 'Projection gratuite pour toute la famille. Apportez couvertures et chaises.', @base + INTERVAL 31 DAY + INTERVAL 20 HOUR, @base + INTERVAL 31 DAY + INTERVAL 22 HOUR, 'Parc portuaire', '46.3425, -72.5410', 150, 'ouverte', @admin, FALSE),
-- 11 : activité normale
('Cuisine collective', 'Préparation de repas en groupe, répartition des portions à la fin. Ingrédients inclus.', @base + INTERVAL 33 DAY + INTERVAL 9 HOUR, @base + INTERVAL 33 DAY + INTERVAL 13 HOUR, 'Centre communautaire', '46.3510, -72.5590', 14, 'ouverte', @admin, FALSE),
-- 12 : INSCRIPTIONS FERMÉES (commence dans 12 h, donc moins de 24 h)
('Séance d''information sur les urgences (inscriptions fermées)', 'Trousse d''urgence, plan familial et bons réflexes en cas de sinistre, présentés par le service de sécurité incendie.', NOW() + INTERVAL 12 HOUR, NOW() + INTERVAL 13 HOUR + INTERVAL 30 MINUTE, 'Caserne centrale', '46.3500, -72.5480', 50, 'ouverte', @admin, FALSE),
-- 13 : VRAIMENT COMPLÈTE (8 places, 8 inscriptions confirmées + 1 personne en liste d'attente, plus bas)
('Atelier d''écriture (complet)', 'Atelier d''écriture créative, toutes les places sont déjà prises.', @base + INTERVAL 2 DAY + INTERVAL 18 HOUR, @base + INTERVAL 2 DAY + INTERVAL 20 HOUR, 'Bibliothèque municipale', '46.3490, -72.5530', 8, 'complete', @admin, FALSE),
-- 14 : ANNULÉE (ne doit pas apparaître dans les listes)
('Randonnée à vélo annulée', 'Activité annulée en raison de la météo.', @base + INTERVAL 4 DAY + INTERVAL 9 HOUR, @base + INTERVAL 4 DAY + INTERVAL 12 HOUR, 'Île Saint-Quentin', '46.3555, -72.5155', 30, 'annulee', @admin, FALSE),
-- 15 : PASSÉE (ne doit pas apparaître dans les listes)
('Fête des voisins (passée)', 'Rencontre conviviale tenue le mois dernier.', @base - INTERVAL 10 DAY + INTERVAL 15 HOUR, @base - INTERVAL 10 DAY + INTERVAL 18 HOUR, 'Parc Champlain', '46.3380, -72.5360', 50, 'terminee', @admin, FALSE);

-- Images (un nom de fichier ne peut servir qu'une fois : contrainte UNIQUE)
--   Activité 2 : 3 images (2.jpg principale, puis 5.jpg et 14.jpg)
--   Activité 5 : aucune image -> logo V3R
--   Activité 14 : aucune image (annulée, elle n'est pas affichée de toute façon)
INSERT INTO image_activite (id_activite, nom_fichier, est_principale)
VALUES
(1, '1.jpg', TRUE),
(2, '2.jpg', TRUE), (2, '5.jpg', FALSE), (2, '14.jpg', FALSE),
(3, '3.jpg', TRUE), (4, '4.jpg', TRUE), (6, '6.jpg', TRUE), (7, '7.jpg', TRUE),
(8, '8.jpg', TRUE), (9, '9.jpg', TRUE), (10, '10.jpg', TRUE), (11, '11.jpg', TRUE),
(12, '12.jpg', TRUE), (13, '13.jpg', TRUE), (15, '15.jpg', TRUE);

-- Citoyens de test pour remplir l'activité 13.
-- INSERT IGNORE : si le script est relancé, les citoyens existent déjà et ne sont pas recréés.
-- example.com est un domaine réservé aux tests : aucun vrai courriel ne sera reçu.
INSERT IGNORE INTO citoyen (prenom, nom, courriel)
VALUES
('Test', 'Complet 1', 'seed.complet.1@example.com'),
('Test', 'Complet 2', 'seed.complet.2@example.com'),
('Test', 'Complet 3', 'seed.complet.3@example.com'),
('Test', 'Complet 4', 'seed.complet.4@example.com'),
('Test', 'Complet 5', 'seed.complet.5@example.com'),
('Test', 'Complet 6', 'seed.complet.6@example.com'),
('Test', 'Complet 7', 'seed.complet.7@example.com'),
('Test', 'Complet 8', 'seed.complet.8@example.com'),
('Test', 'Attente', 'seed.attente@example.com');

-- Activité 13 : 8 inscriptions confirmées = 0 place restante
INSERT INTO inscription (id_citoyen, id_activite, token_desinscription, statut)
SELECT id_citoyen, 13, LOWER(HEX(RANDOM_BYTES(32))), 'confirmee'
FROM citoyen
WHERE courriel LIKE 'seed.complet.%@example.com';

-- Activité 13 : 1 personne en liste d'attente (courriel déjà confirmé).
-- Pour tester la promotion : dans l'admin, passer l'activité 13 à 9 places.
INSERT INTO inscription (id_citoyen, id_activite, token_desinscription, statut)
SELECT id_citoyen, 13, LOWER(HEX(RANDOM_BYTES(32))), 'file_attente'
FROM citoyen
WHERE courriel = 'seed.attente@example.com';
