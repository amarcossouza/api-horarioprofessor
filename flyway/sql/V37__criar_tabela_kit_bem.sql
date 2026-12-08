-- ============================================================================
-- V37 — hprof_kit_bem
-- Kit Alegria — Itens da Declaração de Bens e Valores
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_bem (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_cadastro     BIGINT       NOT NULL                COMMENT 'hprof_kit_cadastroanual.id (professor + escola + ano)',
    ordem           INT          NOT NULL DEFAULT 0,
    item            VARCHAR(50)  NULL,
    discriminacao   VARCHAR(500) NULL,
    ativo           TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    INDEX idx_kit_bem_escola (id_escola, id_cadastro),
    CONSTRAINT fk_kit_bem_cadastro FOREIGN KEY (id_cadastro) REFERENCES hprof_kit_cadastroanual (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Itens da Declaração de Bens e Valores';
