-- ============================================================================
-- V23 — hprof_kit_escolaperiodo
-- Kit Alegria — Períodos da escola no ano e quantas aulas cada um tem (tamanho da grade de opção)
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_escolaperiodo (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    ano_letivo      INT          NOT NULL,
    periodo         VARCHAR(20)  NOT NULL                COMMENT 'Manha, Tarde, Noite (mesmos valores do sistema de horário)',
    quantidade_aulas INT         NOT NULL DEFAULT 6      COMMENT 'Aulas por dia no período',
    ativo           TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_escolaperiodo (id_escola, ano_letivo, periodo)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Períodos da escola no ano e quantas aulas cada um tem (tamanho da grade de opção)';
