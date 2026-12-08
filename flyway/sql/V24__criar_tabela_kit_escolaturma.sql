-- ============================================================================
-- V24 — hprof_kit_escolaturma
-- Kit Alegria — Turmas da escola por ano e período (6A, 6B...) — o professor só seleciona
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_escolaturma (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    ano_letivo      INT          NOT NULL,
    periodo         VARCHAR(20)  NOT NULL                COMMENT 'Manha, Tarde, Noite',
    codigo          VARCHAR(20)  NOT NULL                COMMENT 'Ex.: 6A (mesmo formato de TurmasAtribuidas)',
    ordem           INT          NOT NULL DEFAULT 0,
    ativo           TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_escolaturma (id_escola, ano_letivo, periodo, codigo),
    INDEX idx_kit_escolaturma_ano (id_escola, ano_letivo, ativo)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Turmas da escola por ano e período (6A, 6B...) — o professor só seleciona';
