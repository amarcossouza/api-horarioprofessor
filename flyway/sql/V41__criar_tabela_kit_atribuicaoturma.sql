-- ============================================================================
-- V41 — hprof_kit_atribuicaoturma
-- Kit Alegria — Turmas (anos) marcadas em cada atribuição
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_atribuicaoturma (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_atribuicao   BIGINT       NOT NULL,
    id_turma        BIGINT       NOT NULL                COMMENT 'hprof_kit_escolaturma.id',
    ativo           TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_atribuicaoturma (id_atribuicao, id_turma),
    INDEX idx_kit_atribuicaoturma_escola (id_escola),
    CONSTRAINT fk_kit_atribuicaoturma_atribuicao FOREIGN KEY (id_atribuicao) REFERENCES hprof_kit_atribuicao (id),
    CONSTRAINT fk_kit_atribuicaoturma_turma FOREIGN KEY (id_turma) REFERENCES hprof_kit_escolaturma (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Turmas (anos) marcadas em cada atribuição';
