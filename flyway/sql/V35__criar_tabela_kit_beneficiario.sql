-- ============================================================================
-- V35 — hprof_kit_beneficiario
-- Kit Alegria — Beneficiários da Declaração de Família IPREM (campo 2)
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_beneficiario (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_cadastro     BIGINT       NOT NULL                COMMENT 'hprof_kit_cadastroanual.id (professor + escola + ano)',
    ordem           INT          NOT NULL DEFAULT 0,
    nome            VARCHAR(200) NULL,
    parentesco      VARCHAR(2)   NULL                    COMMENT '01 Cônjuge ... 12 Menor sob guarda (códigos IPREM)',
    estado_civil    VARCHAR(2)   NULL                    COMMENT '01 a 06 (códigos IPREM)',
    data_nascimento DATE         NULL,
    profissao       VARCHAR(100) NULL,
    ativo           TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    INDEX idx_kit_beneficiario_escola (id_escola, id_cadastro),
    CONSTRAINT fk_kit_beneficiario_cadastro FOREIGN KEY (id_cadastro) REFERENCES hprof_kit_cadastroanual (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Beneficiários da Declaração de Família IPREM (campo 2)';
