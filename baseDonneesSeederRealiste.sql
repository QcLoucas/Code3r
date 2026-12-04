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

-- Nettoyage : on vide aussi tout ce qui pointe vers activite, ainsi que public et interet
SET FOREIGN_KEY_CHECKS = 0;
TRUNCATE TABLE consentement;
TRUNCATE TABLE image_activite;
TRUNCATE TABLE inscription;
TRUNCATE TABLE pivotinterets;
TRUNCATE TABLE pivotpublic;
TRUNCATE TABLE activite;
TRUNCATE TABLE public;
TRUNCATE TABLE interet;
SET FOREIGN_KEY_CHECKS = 1;

-- Insertion des 3 publics (IDs 1 à 3)
INSERT INTO public (nom_public) VALUES
('Enfants'), -- 1
('Adultes'), -- 2
('Aînés');   -- 3

-- Insertion des 10 intérêts (IDs 1 à 10)
INSERT INTO interet (nom_interet) VALUES
('Environnement et écologie'),  -- 1
('Sport et plein air'),         -- 2
('Arts et culture'),            -- 3
('Cuisine et alimentation'),    -- 4
('Technologie et numérique'),   -- 5
('Vie de quartier et civisme'), -- 6
('Bricolage et réparation'),    -- 7
('Bien-être et santé'),         -- 8
('Littérature et écriture'),    -- 9
('Jeux et loisirs');            -- 10

-- 15 activités. TRUNCATE remet les id à 1, donc l'ordre des lignes = id_activite (1 à 15).
-- Les cas limites sont indiqués à droite de chaque ligne.
INSERT INTO activite
  (nom, description, date_heure_debut, date_heure_fin, lieu, coordonnees, nombre_places, statut, id_administrateur, MobiliteReduite)
VALUES
-- 1 : activité normale
('Corvée printanière de nettoyage des berges du Saint-Laurent',
 'Participez à un grand nettoyage collectif des berges du fleuve afin de préserver la faune et la flore locales. Les gants de travail, les pinces et les sacs biodégradables sont fournis sur place par la Ville. Apportez votre bouteille d''eau réutilisable et des chaussures fermées confortables.',
 @base + INTERVAL 3 DAY + INTERVAL 9 HOUR, @base + INTERVAL 3 DAY + INTERVAL 12 HOUR, 'Parc portuaire', '46.3425, -72.5410', 40, 'ouverte', @admin, FALSE),

-- 2 : activité normale (avec image 2.jpg dédiée)
('Atelier pratique de compostage domestique et réduction des déchets',
 'Apprenez les bases du compostage à la maison : choix du bac adapté à votre terrain, équilibre entre matières vertes et brunes, et résolution des problèmes d''odeurs. Chaque participant repartira avec un guide complet et des astuces concrètes pour réduire son bac à ordures de moitié.',
 @base + INTERVAL 7 DAY + INTERVAL 18 HOUR, @base + INTERVAL 7 DAY + INTERVAL 20 HOUR, 'Bibliothèque municipale', '46.3490, -72.5530', 25, 'ouverte', @admin, FALSE),

-- 3 : activité normale
('Tournoi amical de volleyball de plage sur gazon',
 'Venez profiter d''un tournoi récréatif mixte dans une ambiance décontractée et sportive, avec des équipes de six joueurs. L''inscription se fait sur une base individuelle et les équipes équilibrées sont formées directement sur place par nos animateurs avant le début des matchs.',
 @base + INTERVAL 10 DAY + INTERVAL 13 HOUR, @base + INTERVAL 10 DAY + INTERVAL 17 HOUR, 'Parc Pie-XII', '46.3585, -72.5650', 36, 'ouverte', @admin, FALSE),

-- 4 : MOBILITÉ RÉDUITE
('Consultation publique sur le réaménagement du parc de quartier',
 'Venez échanger et donner votre avis sur le futur aménagement du parc de quartier en compagnie des urbanistes et architectes paysagistes de la Ville. Vos suggestions concernant les aires de jeux, les sentiers accessibles et le mobilier urbain guideront les plans définitifs du projet.',
 @base + INTERVAL 13 DAY + INTERVAL 19 HOUR, @base + INTERVAL 13 DAY + INTERVAL 21 HOUR, 'Hôtel de Ville', '46.3432, -72.5477', 80, 'ouverte', @admin, TRUE),

-- 5 : MOBILITÉ RÉDUITE (avec image 5.jpg)
('Café-rencontre intergénérationnel et partage d''histoires',
 'Une discussion informelle et chaleureuse entre aînés et jeunes du quartier autour d''un bon café et de viennoiseries locales. Aucune préparation n''est requise : venez simplement écouter, raconter vos souvenirs de la ville et tisser des liens durables entre les générations.',
 @base + INTERVAL 15 DAY + INTERVAL 14 HOUR, @base + INTERVAL 15 DAY + INTERVAL 16 HOUR, 'Centre communautaire', '46.3510, -72.5590', 20, 'ouverte', @admin, TRUE),

-- 6 : activité normale
('Journée familiale de plantation d''arbres indigènes',
 'Participez activement au verdissement de notre milieu de vie en plantant de jeunes arbres et arbustes indigènes dans le quartier. Cette activité éducative est spécialement adaptée aux enfants dès 6 ans, qui recevront un certificat de jeune protecteur de la forêt urbaine.',
 @base + INTERVAL 17 DAY + INTERVAL 10 HOUR, @base + INTERVAL 17 DAY + INTERVAL 13 HOUR, 'Parc Champlain', '46.3380, -72.5360', 60, 'ouverte', @admin, FALSE),

-- 7 : activité normale
('Atelier collaboratif d''entretien et de réparation de vélos',
 'Des mécaniciens bénévoles expérimentés vous accompagnent étape par étape pour entretenir, ajuster les freins et réparer votre vélo en toute autonomie. Apportez votre bicyclette ainsi que vos propres outils de base si vous en possédez, des pièces courantes seront disponibles sur place.',
 @base + INTERVAL 24 DAY + INTERVAL 10 HOUR, @base + INTERVAL 24 DAY + INTERVAL 15 HOUR, 'Atelier communautaire', '46.3470, -72.5520', 15, 'ouverte', @admin, FALSE),

-- 8 : UNE SEULE PLACE (test de la dernière place : le premier qui remplit le formulaire l'emporte)
('Initiation personnalisée au numérique et aux téléphones intelligents',
 'Apprenez à maîtriser les fonctions essentielles de votre téléphone intelligent, la gestion de vos courriels et l''accès sécuritaire aux services en ligne de la Ville. Cet accompagnement individuel très prisé permet de répondre précisément à vos questions techniques à votre propre rythme.',
 @base + INTERVAL 27 DAY + INTERVAL 13 HOUR, @base + INTERVAL 27 DAY + INTERVAL 15 HOUR, 'Bibliothèque municipale', '46.3490, -72.5530', 1, 'ouverte', @admin, FALSE),

-- 9 : activité normale
('Marche exploratoire sur la sécurité et l''accessibilité urbaine',
 'Prenez part à un parcours collectif à pied dans les rues avoisinantes pour repérer les obstacles physiques et les points à améliorer en matière de sécurité piétonne. Vos observations concrètes sur l''éclairage, les traverses et l''accessibilité seront compilées dans un rapport remis aux élus.',
 @base + INTERVAL 29 DAY + INTERVAL 18 HOUR, @base + INTERVAL 29 DAY + INTERVAL 20 HOUR, 'Place de l''Église', '46.3440, -72.5450', 30, 'ouverte', @admin, FALSE),

-- 10 : activité normale
('Soirée de cinéma québécois en plein air sous les étoiles',
 'Profitez d''une projection gratuite d''un grand succès du cinéma québécois sur écran géant, idéale pour une soirée magique en famille ou entre amis. N''oubliez pas d''apporter vos couvertures chaudes, vos chaises pliantes et vos collations pour un confort optimal à la tombée de la nuit.',
 @base + INTERVAL 31 DAY + INTERVAL 20 HOUR, @base + INTERVAL 31 DAY + INTERVAL 22 HOUR, 'Parc portuaire', '46.3425, -72.5410', 150, 'ouverte', @admin, FALSE),

-- 11 : activité normale
('Cuisine collective économique et découverte des saveurs locales',
 'Participez à la préparation conviviale de plusieurs recettes saines et économiques en groupe, suivie de la répartition équitable des portions à rapporter chez vous. Tous les ingrédients frais et les contenants sont inclus, permettant d''apprendre de nouvelles techniques culinaires tout en économisant.',
 @base + INTERVAL 33 DAY + INTERVAL 9 HOUR, @base + INTERVAL 33 DAY + INTERVAL 13 HOUR, 'Centre communautaire', '46.3510, -72.5590', 14, 'ouverte', @admin, FALSE),

-- 12 : INSCRIPTIONS FERMÉES (commence dans 12 h, donc moins de 24 h)
('Séance d''information sur la préparation aux situations d''urgence',
 'Découvrez comment préparer efficacement votre trousse d''urgence 72 heures, élaborer un plan familial et adopter les bons réflexes en cas de sinistre majeur. Cette conférence pratique est animée par des préventionnistes expérimentés du service de sécurité incendie de la municipalité.',
 NOW() + INTERVAL 12 HOUR, NOW() + INTERVAL 13 HOUR + INTERVAL 30 MINUTE, 'Caserne centrale', '46.3500, -72.5480', 50, 'ouverte', @admin, FALSE),

-- 13 : VRAIMENT COMPLÈTE (8 places, 8 inscriptions confirmées + 1 personne en liste d'attente, plus bas)
('Atelier d''écriture créative et exploration du récit court',
 'Explorez les techniques de narration, la création de personnages marquants et le style littéraire lors de cet atelier intensif en petit groupe. Animée par une autrice locale, cette séance propose des exercices d''écriture guidés et des retours constructifs sur vos premiers textes.',
 @base + INTERVAL 2 DAY + INTERVAL 18 HOUR, @base + INTERVAL 2 DAY + INTERVAL 20 HOUR, 'Bibliothèque municipale', '46.3490, -72.5530', 8, 'complete', @admin, FALSE),

-- 14 : ANNULÉE (ne doit pas apparaître dans les listes)
('Randonnée cycliste commentée le long du littoral',
 'En raison des prévisions météorologiques défavorables et des forts vents annoncés, cette sortie guidée à vélo autour de l''île est malheureusement annulée. Les participants inscrits seront contactés directement par courriel dès qu''une nouvelle date de reprise aura été fixée par l''équipe.',
 @base + INTERVAL 4 DAY + INTERVAL 9 HOUR, @base + INTERVAL 4 DAY + INTERVAL 12 HOUR, 'Île Saint-Quentin', '46.3555, -72.5155', 30, 'annulee', @admin, FALSE),

-- 15 : PASSÉE (ne doit pas apparaître dans les listes)
('Grande fête annuelle des voisins et barbecue communautaire',
 'Retour sur notre rencontre conviviale tenue le mois dernier, qui a rassemblé des dizaines de familles autour d''un barbecue, de jeux gonflables et d''animations musicales. Merci à tous les bénévoles et citoyens qui ont contribué au succès mémorable de cette journée festive.',
 @base - INTERVAL 10 DAY + INTERVAL 15 HOUR, @base - INTERVAL 10 DAY + INTERVAL 18 HOUR, 'Parc Champlain', '46.3380, -72.5360', 50, 'terminee', @admin, FALSE);

-- Images : 1 image principale par activité (1.jpg à 15.jpg)
INSERT INTO image_activite (id_activite, nom_fichier, est_principale)
VALUES
(1, '1.jpg', TRUE),
(2, '2.jpg', TRUE),
(3, '3.jpg', TRUE),
(4, '4.jpg', TRUE),
(5, '5.jpg', TRUE),
(6, '6.jpg', TRUE),
(7, '7.jpg', TRUE),
(8, '8.jpg', TRUE),
(9, '9.jpg', TRUE),
(10, '10.jpg', TRUE),
(11, '11.jpg', TRUE),
(12, '12.jpg', TRUE),
(13, '13.jpg', TRUE),
(14, '14.jpg', TRUE),
(15, '15.jpg', TRUE);

-- Association des publics aux activités (1 = Enfants, 2 = Adultes, 3 = Aînés)
INSERT INTO pivotpublic (id_public, id_activite) VALUES
(1, 1), (2, 1), (3, 1), -- Activité 1 : Tous publics
(2, 2), (3, 2),         -- Activité 2 : Adultes, Aînés
(1, 3), (2, 3),         -- Activité 3 : Enfants, Adultes
(2, 4), (3, 4),         -- Activité 4 : Adultes, Aînés
(1, 5), (3, 5),         -- Activité 5 : Enfants, Aînés (intergénérationnel)
(1, 6), (2, 6),         -- Activité 6 : Enfants, Adultes
(2, 7),                 -- Activité 7 : Adultes
(3, 8),                 -- Activité 8 : Aînés
(2, 9), (3, 9),         -- Activité 9 : Adultes, Aînés
(1, 10), (2, 10), (3, 10), -- Activité 10 : Tous publics
(2, 11), (3, 11),       -- Activité 11 : Adultes, Aînés
(2, 12), (3, 12),       -- Activité 12 : Adultes, Aînés
(2, 13),                -- Activité 13 : Adultes
(1, 14), (2, 14),       -- Activité 14 : Enfants, Adultes
(1, 15), (2, 15), (3, 15); -- Activité 15 : Tous publics

-- Association des intérêts aux activités (moyenne ~2.2 par activité, max 4)
INSERT INTO pivotinterets (id_interet, id_activite) VALUES
(1, 1), (2, 1), (6, 1),         -- Act 1 : Environnement, Sport/plein air, Vie de quartier
(1, 2), (4, 2),                 -- Act 2 : Environnement, Cuisine/alimentation
(2, 3), (8, 3), (10, 3),        -- Act 3 : Sport/plein air, Bien-être, Jeux/loisirs
(1, 4), (6, 4),                 -- Act 4 : Environnement, Vie de quartier
(3, 5), (6, 5),                 -- Act 5 : Arts/culture, Vie de quartier
(1, 6), (2, 6),                 -- Act 6 : Environnement, Sport/plein air
(1, 7), (2, 7), (7, 7),         -- Act 7 : Environnement, Sport/plein air, Bricolage/réparation
(5, 8), (6, 8),                 -- Act 8 : Technologie/numérique, Vie de quartier
(2, 9), (6, 9), (8, 9),         -- Act 9 : Sport/plein air, Vie de quartier, Bien-être
(3, 10), (10, 10),              -- Act 10 : Arts/culture, Jeux/loisirs
(4, 11), (6, 11), (8, 11),      -- Act 11 : Cuisine/alimentation, Vie de quartier, Bien-être
(6, 12), (8, 12),               -- Act 12 : Vie de quartier, Bien-être/santé
(3, 13), (9, 13),               -- Act 13 : Arts/culture, Littérature/écriture
(1, 14), (2, 14),               -- Act 14 : Environnement, Sport/plein air
(4, 15), (6, 15), (10, 15);     -- Act 15 : Cuisine/alimentation, Vie de quartier, Jeux/loisirs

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
