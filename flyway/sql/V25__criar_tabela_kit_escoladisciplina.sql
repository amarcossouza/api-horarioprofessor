-- ============================================================================
-- V25 — hprof_kit_escoladisciplina
-- Kit Alegria — Disciplinas da escola com sigla (História/HIS) — o professor só seleciona
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_escoladisciplina (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    nome            VARCHAR(100) NOT NULL                COMMENT 'Ex.: História',
    sigla           VARCHAR(10)  NOT NULL                COMMENT 'Ex.: HIS (usada na carga: NOME-HIS)',
    ordem           INT          NOT NULL DEFAULT 0,
    ativo           TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_escoladisciplina (id_escola, sigla)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Disciplinas da escola com sigla (História/HIS) — o professor só seleciona';
