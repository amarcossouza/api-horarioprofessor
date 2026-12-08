-- ============================================================================
-- V27 — hprof_kit_professorescola
-- Kit Alegria — Escolas a que o professor está vinculado (pode ter mais de uma)
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_professorescola (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_conta        BIGINT       NOT NULL,
    ativo           TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_professorescola (id_conta, id_escola),
    INDEX idx_kit_professorescola_escola (id_escola, ativo),
    CONSTRAINT fk_kit_professorescola_conta FOREIGN KEY (id_conta) REFERENCES hprof_kit_professorconta (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Escolas a que o professor está vinculado (pode ter mais de uma)';
