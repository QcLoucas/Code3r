ALTER TABLE inscription
    ADD COLUMN token_desinscription VARCHAR(64) NULL;

UPDATE inscription
SET token_desinscription = LOWER(HEX(RANDOM_BYTES(32)))
WHERE token_desinscription IS NULL;

ALTER TABLE inscription
    MODIFY COLUMN token_desinscription VARCHAR(64) NOT NULL,
    ADD CONSTRAINT uq_inscription_token_desinscription
        UNIQUE (token_desinscription);