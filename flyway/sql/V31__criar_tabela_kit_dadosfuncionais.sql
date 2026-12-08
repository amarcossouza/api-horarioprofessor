-- ============================================================================
-- V31 — hprof_kit_dadosfuncionais
-- Kit Alegria — Identificação funcional (Cadastro de Funcionário)
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_dadosfuncionais (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_cadastro     BIGINT       NOT NULL                COMMENT 'hprof_kit_cadastroanual.id (professor + escola + ano)',
    cargo           VARCHAR(100) NULL,
    funcao          VARCHAR(100) NULL,
    opcao_jornada   VARCHAR(50)  NULL,
    rf              VARCHAR(20)  NULL,
    vinculo         VARCHAR(10)  NULL,
    qpe             VARCHAR(20)  NULL,
    categoria_funcional VARCHAR(100) NULL,
    componente_curricular VARCHAR(100) NULL,
    banco           VARCHAR(100) NULL,
    agencia         VARCHAR(20)  NULL,
    conta_corrente  VARCHAR(30)  NULL,
    unidade_lotacao VARCHAR(200) NULL,
    unidade_exercicio VARCHAR(200) NULL,
    data_inicio_prefeitura DATE  NULL,
    data_inicio_cargo DATE       NULL,
    data_inicio_unidade DATE     NULL,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_dadosfuncionais_cadastro (id_cadastro),
    INDEX idx_kit_dadosfuncionais_escola (id_escola),
    CONSTRAINT fk_kit_dadosfuncionais_cadastro FOREIGN KEY (id_cadastro) REFERENCES hprof_kit_cadastroanual (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Identificação funcional (Cadastro de Funcionário)';
