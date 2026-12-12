-- ============================================================================
-- V51 — integração Kit Alegria -> hprof_cadastroprofessor
-- Duas tabelas novas do Kit Alegria. Não altera hprof_cadastroprofessor nem
-- nenhuma tabela existente.
-- ============================================================================

-- Trava que o diretor liga/desliga no Horário Professor (nunca aparece no Kit
-- Alegria), por escola+ano+período. Enquanto bloqueado = 1, o que o professor
-- salvar na Opção de Horário do Kit Alegria não é mais escrito automaticamente
-- em hprof_cadastroprofessor - fica guardado em hprof_kit_integracaopendente
-- pro diretor revisar.
CREATE TABLE IF NOT EXISTS hprof_kit_bloqueiointegracao (
    id             BIGINT      NOT NULL AUTO_INCREMENT,
    id_escola      INT         NOT NULL,
    ano_letivo     INT         NOT NULL,
    periodo        VARCHAR(10) NOT NULL,
    bloqueado      TINYINT(1)  NOT NULL DEFAULT 0,
    criado_em      DATETIME    NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em  DATETIME    NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    atualizado_por VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_bloqueiointegracao (id_escola, ano_letivo, periodo)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Trava do diretor (por escola+ano+periodo) que para a integracao automatica Kit Alegria -> hprof_cadastroprofessor.';

-- Fila de pendências: um único registro por escola+ano+período+professor
-- (atualiza se já existe - nunca acumula histórico), com o que seria
-- integrado em hprof_cadastroprofessor enquanto a trava acima estiver ligada.
CREATE TABLE IF NOT EXISTS hprof_kit_integracaopendente (
    id                BIGINT       NOT NULL AUTO_INCREMENT,
    id_escola         INT          NOT NULL,
    ano_letivo        INT          NOT NULL,
    periodo           VARCHAR(10)  NOT NULL,
    nome_professor    VARCHAR(150) NOT NULL COMMENT 'Já no formato NOME-SIGLA, igual ao Cadastro de Professor',
    modalidade        VARCHAR(10)  NULL,
    materia_sigla     VARCHAR(10)  NULL,
    materia_descricao VARCHAR(150) NULL,
    quantidade_aula   INT          NULL,
    turmas_atribuidas VARCHAR(500) NULL COMMENT 'Códigos de turma separados por vírgula, igual TurmasAtribuidas',
    situacao          VARCHAR(20)  NOT NULL DEFAULT 'pendente' COMMENT 'pendente, aplicado ou descartado',
    criado_em         DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    atualizado_em     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    criado_por        VARCHAR(100) NULL,
    atualizado_por    VARCHAR(100) NULL,
    PRIMARY KEY (id),
    UNIQUE KEY uk_kit_integracaopendente (id_escola, ano_letivo, periodo, nome_professor)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Fila de pendencias (1 registro por professor) do que o diretor bloqueou de ir direto pro Cadastro de Professor.';
