SELECT IF((SELECT COUNT(*) FROM administrateur) = 0,
          'ATTENTION : aucun administrateur, impossible de se connecter à l''admin',
          CONCAT((SELECT COUNT(*) FROM administrateur), ' administrateur(s) conservé(s)')) AS verification;

SET FOREIGN_KEY_CHECKS = 0;
TRUNCATE TABLE consentement;
TRUNCATE TABLE image_activite;
TRUNCATE TABLE inscription;
TRUNCATE TABLE pivotInterets;
TRUNCATE TABLE pivotPublic;
TRUNCATE TABLE activite;
TRUNCATE TABLE citoyen;
TRUNCATE TABLE logs;


SET FOREIGN_KEY_CHECKS = 1;

SELECT 'administrateur' AS table_nom, COUNT(*) AS nb FROM administrateur
UNION ALL SELECT 'public', COUNT(*) FROM `public`
UNION ALL SELECT 'interet', COUNT(*) FROM interet
UNION ALL SELECT 'activite', COUNT(*) FROM activite
UNION ALL SELECT 'image_activite', COUNT(*) FROM image_activite
UNION ALL SELECT 'pivotPublic', COUNT(*) FROM pivotPublic
UNION ALL SELECT 'pivotInterets', COUNT(*) FROM pivotInterets
UNION ALL SELECT 'citoyen', COUNT(*) FROM citoyen
UNION ALL SELECT 'inscription', COUNT(*) FROM inscription
UNION ALL SELECT 'consentement', COUNT(*) FROM consentement
UNION ALL SELECT 'logs', COUNT(*) FROM logs;
