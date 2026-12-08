-- ============================================================================
-- V44 — hprof_kit_documento
-- Kit Alegria — PDFs gerados do kit (um por documento; Opção de Horário um por atribuição)
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_documento (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_cadastro     BIGINT       NOT NULL                COMMENT 'hprof_kit_cadastroanual.id (professor + escola + ano)',
    tipo            VARCHAR(30)  NOT NULL                COMMENT 'CADASTRO_FUNCIONARIO, DECLARACAO_FAMILIA, DECLARACAO_BENS, DECLARACAO_ACUMULO, OPCAO_SINDICATO, OPCAO_HORARIO',
    id_atribuicao   BIGINT       NULL                    COMMENT 'Só na Opção de Horário',
    id_assinatura   BIGINT       NULL                    COMMENT 'Vazio = sem imagem de assinatura (assinar no gov.br)',
    nome_arquivo    VARCHAR(200) NOT NULL,
    arquivo_pdf     MEDIUMBLOB   NOT NULL,
    hash_sha256     CHAR(64)     NOT NULL,
    gerado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    gerado_por      VARCHAR(100) NOT NULL DEFAULT 'professor',
    PRIMARY KEY (id),
    INDEX idx_kit_documento_escola (id_escola, id_cadastro, tipo),
    CONSTRAINT fk_kit_documento_cadastro FOREIGN KEY (id_cadastro) REFERENCES hprof_kit_cadastroanual (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — PDFs gerados do kit (um por documento; Opção de Horário um por atribuição)';
