-- ============================================================================
-- V22 — hprof_kit_escolacabecalho
-- Kit Alegria — Cabeçalho dos documentos da escola (prefeitura, secretaria, DRE, unidade, brasão)
-- Cria somente uma tabela nova do Kit Alegria. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_kit_escolacabecalho (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola       INT          NOT NULL                COMMENT 'FK lógica para hprof_escolas.EscolaId (escola dona do registro)',
    prefeitura      VARCHAR(200) NULL                    COMMENT 'Ex.: PREFEITURA DO MUNICÍPIO DE SÃO PAULO',
    secretaria      VARCHAR(200) NULL                    COMMENT 'Ex.: SECRETARIA MUNICIPAL DE EDUCAÇÃO',
    diretoria_regional VARCHAR(200) NULL                 COMMENT 'Ex.: DIRETORIA REGIONAL DE EDUCAÇÃO - PENHA',
    nome_unidade    VARCHAR(200) NULL                    COMMENT 'Nome oficial da unidade no cabeçalho',
    brasao          MEDIUMBLOB   NULL                    COMMENT 'Imagem do brasão (opcional)',
    brasao_tipo     VARCHAR(50)  NULL                    COMMENT 'image/png ou image/jpeg',
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema',
    atualizado_em   DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3) ON UPDATE CURRENT_TIMESTAMP(3),
    atualizado_por  VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_escolacabecalho_escola (id_escola)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Kit Alegria — Cabeçalho dos documentos da escola (prefeitura, secretaria, DRE, unidade, brasão)';
