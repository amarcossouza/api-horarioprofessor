-- ============================================================================
-- V29 — hprof_kit_cadastroanual
-- Kit Alegria — Cadastro anual do professor na escola — a fotografia do ano
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_cadastroanual (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_conta        BIGINT       NOT NULL,
    ano_referencia  INT          NOT NULL                COMMENT 'Ano do documento (2025, 2026...)',
    situacao        VARCHAR(20)  NOT NULL DEFAULT 'EM_PREENCHIMENTO' COMMENT 'EM_PREENCHIMENTO, DOCUMENTOS_GERADOS',
    id_cadastro_origem BIGINT    NULL                    COMMENT 'Cadastro do ano anterior de onde os dados foram importados',
    ultimo_salvamento_em DATETIME(3) NULL,
    documentos_gerados_em DATETIME(3) NULL,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_cadastroanual (id_conta, id_escola, ano_referencia),
    INDEX idx_kit_cadastroanual_escola (id_escola, ano_referencia),
    CONSTRAINT fk_kit_cadastroanual_conta FOREIGN KEY (id_conta) REFERENCES hprof_kit_professorconta (id),
    CONSTRAINT fk_kit_cadastroanual_origem FOREIGN KEY (id_cadastro_origem) REFERENCES hprof_kit_cadastroanual (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Cadastro anual do professor na escola — a fotografia do ano';
