-- ============================================================================
-- V26 — hprof_kit_professorconta
-- Kit Alegria — Conta de acesso do professor (login próprio, separado do login da escola)
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_professorconta (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola do primeiro acesso)',
    rf              VARCHAR(20)  NOT NULL                COMMENT 'Registro funcional, só dígitos; uma conta por RF',
    nome            VARCHAR(200) NOT NULL,
    email           VARCHAR(150) NOT NULL,
    senha_hash      VARCHAR(200) NOT NULL                COMMENT 'PBKDF2 (nunca a senha)',
    palavra_chave_hash VARCHAR(200) NOT NULL             COMMENT 'PBKDF2 da palavra-chave do reset de senha',
    rg              VARCHAR(30)  NOT NULL                COMMENT 'Usado no reset de senha',
    rg_normalizado  VARCHAR(30)  NOT NULL                COMMENT 'RG só com letras e dígitos, maiúsculo',
    nome_mae        VARCHAR(200) NOT NULL,
    nome_mae_normalizado VARCHAR(200) NOT NULL           COMMENT 'Sem acento, maiúsculo, espaços simples',
    aceite_lgpd_em  DATETIME(3)  NULL,
    ultimo_acesso_em DATETIME(3) NULL,
    ativo           TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_professorconta_rf (rf),
    INDEX idx_kit_professorconta_escola (id_escola),
    INDEX idx_kit_professorconta_email (email)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Conta de acesso do professor (login próprio, separado do login da escola)';
