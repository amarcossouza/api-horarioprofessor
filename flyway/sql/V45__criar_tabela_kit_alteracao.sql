-- ============================================================================
-- V45 — hprof_kit_alteracao
-- Kit Alegria — Histórico de alterações do cadastro anual (antes e depois de cada parte salva)
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_alteracao (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_cadastro     BIGINT       NOT NULL                COMMENT 'hprof_kit_cadastroanual.id (professor + escola + ano)',
    secao           VARCHAR(40)  NOT NULL                COMMENT 'Parte do cadastro (pessoais, funcionais, atribuicoes...)',
    operacao        VARCHAR(20)  NOT NULL                COMMENT 'INSERIR, ATUALIZAR, IMPORTAR',
    valor_antes     JSON         NULL,
    valor_depois    JSON         NULL,
    ip              VARCHAR(60)  NULL,
    alterado_por    VARCHAR(100) NULL,
    alterado_em     DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    PRIMARY KEY (id),
    INDEX idx_kit_alteracao_escola (id_escola, id_cadastro),
    CONSTRAINT fk_kit_alteracao_cadastro FOREIGN KEY (id_cadastro) REFERENCES hprof_kit_cadastroanual (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Histórico de alterações do cadastro anual (antes e depois de cada parte salva)';
