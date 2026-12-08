-- ============================================================================
-- V42 — hprof_kit_opcaohorario
-- Kit Alegria — Horários preferidos (X) da Opção 1 e da Opção 2 de cada atribuição — no máximo 2 por opção
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_opcaohorario (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_atribuicao   BIGINT       NOT NULL,
    opcao           TINYINT      NOT NULL                COMMENT '1 ou 2',
    dia             TINYINT      NOT NULL                COMMENT '1 segunda ... 5 sexta',
    aula            TINYINT      NOT NULL                COMMENT '1ª aula = 1',
    ativo           TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_opcaohorario (id_atribuicao, opcao, dia, aula),
    INDEX idx_kit_opcaohorario_escola (id_escola),
    CONSTRAINT fk_kit_opcaohorario_atribuicao FOREIGN KEY (id_atribuicao) REFERENCES hprof_kit_atribuicao (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Horários preferidos (X) da Opção 1 e da Opção 2 de cada atribuição — no máximo 2 por opção';
