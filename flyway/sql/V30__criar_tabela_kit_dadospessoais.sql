-- ============================================================================
-- V30 — hprof_kit_dadospessoais
-- Kit Alegria — Identificação pessoal (Cadastro de Funcionário e IPREM)
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_dadospessoais (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    id_cadastro     BIGINT       NOT NULL                COMMENT 'hprof_kit_cadastroanual.id (professor + escola + ano)',
    nome            VARCHAR(200) NULL,
    rg              VARCHAR(30)  NULL,
    rg_orgao_uf     VARCHAR(20)  NULL                    COMMENT 'DC-UF do RG (ex.: SSP-SP)',
    rg_data_expedicao DATE       NULL,
    cpf             VARCHAR(14)  NULL,
    estado_civil    VARCHAR(2)   NULL                    COMMENT '01 Casado, 02 Solteiro, 03 Viúvo, 04 Desquitado, 05 Divorciado, 06 Outros (códigos IPREM)',
    data_nascimento DATE         NULL,
    naturalidade    VARCHAR(100) NULL,
    titulo_eleitor  VARCHAR(20)  NULL,
    titulo_zona     VARCHAR(10)  NULL,
    titulo_secao    VARCHAR(10)  NULL,
    certificado_reservista VARCHAR(30) NULL,
    pis_pasep       VARCHAR(20)  NULL,
    logradouro      VARCHAR(200) NULL,
    numero          VARCHAR(20)  NULL,
    complemento     VARCHAR(100) NULL,
    bairro          VARCHAR(100) NULL,
    cidade          VARCHAR(100) NULL,
    uf              VARCHAR(2)   NULL,
    cep             VARCHAR(9)   NULL,
    telefone        VARCHAR(20)  NULL,
    celular         VARCHAR(20)  NULL,
    email           VARCHAR(150) NULL,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_dadospessoais_cadastro (id_cadastro),
    INDEX idx_kit_dadospessoais_escola (id_escola),
    CONSTRAINT fk_kit_dadospessoais_cadastro FOREIGN KEY (id_cadastro) REFERENCES hprof_kit_cadastroanual (id)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Identificação pessoal (Cadastro de Funcionário e IPREM)';
