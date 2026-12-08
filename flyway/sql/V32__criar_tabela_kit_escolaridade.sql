-- ============================================================================
-- V32 — hprof_kit_escolaridade
-- Kit Alegria — Escolaridade (Cadastro de Funcionário)
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_escolaridade (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_cadastro     BIGINT       NOT NULL                COMMENT 'hprof_kit_cadastroanual.id (professor + escola + ano)',
    maior_escolarizacao VARCHAR(100) NULL,
    curso_completo  VARCHAR(150) NULL,
    habilitacao     VARCHAR(150) NULL,
    outros          VARCHAR(300) NULL,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_escolaridade_cadastro (id_cadastro),
    INDEX idx_kit_escolaridade_escola (id_escola),
    CONSTRAINT fk_kit_escolaridade_cadastro FOREIGN KEY (id_cadastro) REFERENCES hprof_kit_cadastroanual (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Escolaridade (Cadastro de Funcionário)';
