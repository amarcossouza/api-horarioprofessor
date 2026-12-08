-- ============================================================================
-- V43 — hprof_kit_assinatura
-- Kit Alegria — Imagem da assinatura do professor (opcional; sem ela o PDF sai para assinar no gov.br)
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_assinatura (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_conta        BIGINT       NOT NULL,
    imagem          MEDIUMBLOB   NOT NULL,
    tipo_conteudo   VARCHAR(50)  NOT NULL                COMMENT 'image/png ou image/jpeg',
    ativo           TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    INDEX idx_kit_assinatura_conta (id_conta, ativo),
    INDEX idx_kit_assinatura_escola (id_escola),
    CONSTRAINT fk_kit_assinatura_conta FOREIGN KEY (id_conta) REFERENCES hprof_kit_professorconta (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Imagem da assinatura do professor (opcional; sem ela o PDF sai para assinar no gov.br)';
