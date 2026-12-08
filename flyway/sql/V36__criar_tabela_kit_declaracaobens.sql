-- ============================================================================
-- V36 — hprof_kit_declaracaobens
-- Kit Alegria — Declaração de Bens e Valores
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_declaracaobens (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_cadastro     BIGINT       NOT NULL                COMMENT 'hprof_kit_cadastroanual.id (professor + escola + ano)',
    possui_bens     TINYINT(1)   NULL                    COMMENT '0 = Declaro que não possuo bens; 1 = Apresento a declaração',
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_declaracaobens_cadastro (id_cadastro),
    INDEX idx_kit_declaracaobens_escola (id_escola),
    CONSTRAINT fk_kit_declaracaobens_cadastro FOREIGN KEY (id_cadastro) REFERENCES hprof_kit_cadastroanual (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Declaração de Bens e Valores';
