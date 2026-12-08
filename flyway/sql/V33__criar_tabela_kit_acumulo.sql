-- ============================================================================
-- V33 — hprof_kit_acumulo
-- Kit Alegria — Acúmulo de cargos (Cadastro de Funcionário e Declaração de Acúmulo)
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_acumulo (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_cadastro     BIGINT       NOT NULL                COMMENT 'hprof_kit_cadastroanual.id (professor + escola + ano)',
    acumula_cargos  TINYINT(1)   NULL,
    acumula_proventos TINYINT(1) NULL                    COMMENT 'Se os dois forem 0: Não acumulo cargos',
    cargo_funcao    VARCHAR(150) NULL                    COMMENT 'Com o cargo/função de',
    do_municipio    TINYINT(1)   NULL,
    municipio       VARCHAR(100) NULL,
    do_estado       TINYINT(1)   NULL,
    estado          VARCHAR(100) NULL,
    da_unidade      TINYINT(1)   NULL,
    unidade         VARCHAR(200) NULL                    COMMENT 'Também é a Unidade de Acúmulo do Cadastro',
    ano_compromisso INT          NULL                    COMMENT 'Caso a situação mude durante o ano de...',
    esfera          VARCHAR(20)  NULL                    COMMENT 'ESTADUAL, MUNICIPAL_SP, MUNICIPAL_OUTRA, PARTICULAR (Cadastro de Funcionário)',
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_acumulo_cadastro (id_cadastro),
    INDEX idx_kit_acumulo_escola (id_escola),
    CONSTRAINT fk_kit_acumulo_cadastro FOREIGN KEY (id_cadastro) REFERENCES hprof_kit_cadastroanual (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Acúmulo de cargos (Cadastro de Funcionário e Declaração de Acúmulo)';
