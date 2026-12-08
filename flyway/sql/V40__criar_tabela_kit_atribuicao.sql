-- ============================================================================
-- V40 — hprof_kit_atribuicao
-- Kit Alegria — Opção de Horário — uma atribuição (disciplina) do professor no ano; base da carga no sistema de horário
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_atribuicao (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_cadastro     BIGINT       NOT NULL                COMMENT 'hprof_kit_cadastroanual.id (professor + escola + ano)',
    id_disciplina   BIGINT       NULL                    COMMENT 'hprof_kit_escoladisciplina.id',
    periodo         VARCHAR(20)  NULL                    COMMENT 'Manha, Tarde, Noite',
    numero_aulas    INT          NULL,
    jornada         VARCHAR(50)  NULL,
    ordem           INT          NOT NULL DEFAULT 0,
    ativo           TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    INDEX idx_kit_atribuicao_escola (id_escola, id_cadastro),
    CONSTRAINT fk_kit_atribuicao_cadastro FOREIGN KEY (id_cadastro) REFERENCES hprof_kit_cadastroanual (id),
    CONSTRAINT fk_kit_atribuicao_disciplina FOREIGN KEY (id_disciplina) REFERENCES hprof_kit_escoladisciplina (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Opção de Horário — uma atribuição (disciplina) do professor no ano; base da carga no sistema de horário';
