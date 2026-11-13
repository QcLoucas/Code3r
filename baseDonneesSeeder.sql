-- Prend le premier administrateur existant. Si aucun n'existe, @admin reste NULL
-- et l'INSERT plus bas échoue (id_administrateur est NOT NULL), ce qui arrête le script.
SET @admin = (SELECT id_administrateur
              FROM administrateur
              WHERE role = 'administrateur'
              ORDER BY id_administrateur
              LIMIT 1);

SELECT IF(@admin IS NULL, 'ERREUR : aucun administrateur', CONCAT('Admin utilisé : ', @admin)) AS verification;

-- Date de référence du jeu de données : modifier cette seule ligne pour tout décaler
SET @base = DATE('2026-11-18');

-- Nettoyage : on vide aussi tout ce qui pointe vers activite,
SET FOREIGN_KEY_CHECKS = 0;
TRUNCATE TABLE consentement;
TRUNCATE TABLE inscription;
TRUNCATE TABLE pivotInterets;
TRUNCATE TABLE pivotPublic;
TRUNCATE TABLE activite;
SET FOREIGN_KEY_CHECKS = 1;

INSERT INTO activite
  (nom, description, date_heure_debut, date_heure_fin, lieu, coordonnees, nombre_places, statut, id_administrateur, url_image)
VALUES
('Corvée de nettoyage des berges', 'Nettoyage collectif des berges du fleuve. Gants et sacs fournis, apportez une bouteille d''eau.', @base + INTERVAL 3 DAY + INTERVAL 9 HOUR, @base + INTERVAL 3 DAY + INTERVAL 12 HOUR, 'Parc portuaire', '46.3425, -72.5410', 40, 'ouverte', @admin, '1.jpg'),
('Atelier de compostage domestique', 'Apprenez à composter à la maison : choix du bac, matières acceptées, résolution des problèmes courants.', @base + INTERVAL 7 DAY + INTERVAL 18 HOUR, @base + INTERVAL 7 DAY + INTERVAL 20 HOUR, 'Bibliothèque municipale', '46.3490, -72.5530', 25, 'ouverte', @admin, '2.jpg'),
('Tournoi amical de volleyball', 'Tournoi récréatif mixte, équipes de six. Inscription individuelle, les équipes sont formées sur place.', @base + INTERVAL 10 DAY + INTERVAL 13 HOUR, @base + INTERVAL 10 DAY + INTERVAL 17 HOUR, 'Parc Pie-XII', '46.3585, -72.5650', 36, 'ouverte', @admin, '3.jpg'),
('Consultation publique : réaménagement du parc', 'Venez donner votre avis sur le futur aménagement du parc de quartier avec les urbanistes de la Ville.', @base + INTERVAL 13 DAY + INTERVAL 19 HOUR, @base + INTERVAL 13 DAY + INTERVAL 21 HOUR, 'Hôtel de Ville', '46.3432, -72.5477', 80, 'ouverte', @admin, '4.jpg'),
('Café-rencontre intergénérationnel', 'Discussion informelle entre aînés et jeunes autour d''un café. Aucune préparation requise.', @base + INTERVAL 15 DAY + INTERVAL 14 HOUR, @base + INTERVAL 15 DAY + INTERVAL 16 HOUR, 'Centre communautaire', '46.3510, -72.5590', 20, 'ouverte', @admin, '5.jpg'),
('Plantation d''arbres en famille', 'Participez à la plantation de jeunes arbres dans le quartier. Activité adaptée aux enfants dès 6 ans.', @base + INTERVAL 17 DAY + INTERVAL 10 HOUR, @base + INTERVAL 17 DAY + INTERVAL 13 HOUR, 'Parc Champlain', '46.3380, -72.5360', 60, 'ouverte', @admin, '6.jpg'),
('Atelier de réparation de vélos', 'Des bénévoles vous aident à entretenir et réparer votre vélo. Apportez-le avec vos outils si possible.', @base + INTERVAL 24 DAY + INTERVAL 10 HOUR, @base + INTERVAL 24 DAY + INTERVAL 15 HOUR, 'Atelier communautaire', '46.3470, -72.5520', 15, 'ouverte', @admin, '7.jpg'),
('Initiation au numérique pour aînés', 'Utilisation du téléphone intelligent, des courriels et des services en ligne de la Ville.', @base + INTERVAL 27 DAY + INTERVAL 13 HOUR, @base + INTERVAL 27 DAY + INTERVAL 15 HOUR, 'Bibliothèque municipale', '46.3490, -72.5530', 12, 'ouverte', @admin, '8.jpg'),
('Marche exploratoire de quartier', 'Parcours collectif pour repérer les obstacles et les points à améliorer en matière de sécurité et d''accessibilité.', @base + INTERVAL 29 DAY + INTERVAL 18 HOUR, @base + INTERVAL 29 DAY + INTERVAL 20 HOUR, 'Place de l''Église', '46.3440, -72.5450', 30, 'ouverte', @admin, '9.jpg'),
('Cinéma en plein air', 'Projection gratuite pour toute la famille. Apportez couvertures et chaises.', @base + INTERVAL 31 DAY + INTERVAL 20 HOUR, @base + INTERVAL 31 DAY + INTERVAL 22 HOUR, 'Parc portuaire', '46.3425, -72.5410', 150, 'ouverte', @admin, '10.jpg'),
('Cuisine collective', 'Préparation de repas en groupe, répartition des portions à la fin. Ingrédients inclus.', @base + INTERVAL 33 DAY + INTERVAL 9 HOUR, @base + INTERVAL 33 DAY + INTERVAL 13 HOUR, 'Centre communautaire', '46.3510, -72.5590', 14, 'ouverte', @admin, '11.jpg'),
('Séance d''information sur les urgences', 'Trousse d''urgence, plan familial et bons réflexes en cas de sinistre, présentés par le service de sécurité incendie.', @base + INTERVAL 41 DAY + INTERVAL 19 HOUR, @base + INTERVAL 41 DAY + INTERVAL 20 HOUR + INTERVAL 30 MINUTE, 'Caserne centrale', '46.3500, -72.5480', 50, 'ouverte', @admin, '12.jpg'),
-- Cas limites pour tester l'affichage et les filtres :
('Atelier d''écriture (complet)', 'Atelier d''écriture créative, toutes les places sont déjà prises.', @base + INTERVAL 1 DAY + INTERVAL 18 HOUR, @base + INTERVAL 1 DAY + INTERVAL 20 HOUR, 'Bibliothèque municipale', '46.3490, -72.5530', 8, 'complete', @admin, '13.jpg'),
('Randonnée à vélo annulée', 'Activité annulée en raison de la météo.', @base + INTERVAL 4 DAY + INTERVAL 9 HOUR, @base + INTERVAL 4 DAY + INTERVAL 12 HOUR, 'Île Saint-Quentin', '46.3555, -72.5155', 30, 'annulee', @admin, '14.jpg'),
('Fête des voisins (passée)', 'Rencontre conviviale tenue le mois dernier.', CURDATE() - INTERVAL 10 DAY + INTERVAL 15 HOUR, CURDATE() - INTERVAL 10 DAY + INTERVAL 18 HOUR, 'Parc Champlain', '46.3380, -72.5360', 50, 'terminee', @admin, '15.png');
