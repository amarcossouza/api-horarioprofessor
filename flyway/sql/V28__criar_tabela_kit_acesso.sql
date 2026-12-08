-- ============================================================================
-- V28 — hprof_kit_acesso
-- Kit Alegria — Registro de acessos do professor: criar conta, entrar, reset de senha, salvar, gerar PDF
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_acesso (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NULL                    COMMENT 'FK lógica para hprof_escolas.EscolaId (vazio quando ainda não identificada)',
    id_conta        BIGINT       NULL,
    rf              VARCHAR(20)  NULL,
    acao            VARCHAR(40)  NOT NULL                COMMENT 'CRIAR_CONTA, ENTRAR, REDEFINIR_SENHA, LIBERAR_SENHA, INICIAR_ANO, IMPORTAR_ANO_ANTERIOR, SALVAR, GERAR_PDF, VINCULAR_ESCOLA',
    sucesso         TINYINT(1)   NOT NULL DEFAULT 1,
    ip              VARCHAR(60)  NULL,
    navegador       VARCHAR(300) NULL,
    detalhe         VARCHAR(500) NULL,
    ocorrido_em     DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    PRIMARY KEY (id),
    INDEX idx_kit_acesso_rf (rf, ocorrido_em),
    INDEX idx_kit_acesso_escola (id_escola, ocorrido_em)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Registro de acessos do professor: criar conta, entrar, reset de senha, salvar, gerar PDF';
