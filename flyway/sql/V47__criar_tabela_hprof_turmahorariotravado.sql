-- ============================================================================
-- V47 — hprof_turmahorariotravado
-- Travamento de posições (horas-aula) de uma turma específica para o
-- Fechamento Inteligente: a turma não precisa de professor nessas posições
-- (ex.: turma com menos horas-aula que as demais do mesmo período/turno).
-- Cria somente uma tabela nova. Não altera nada existente.
-- ============================================================================

CREATE TABLE IF NOT EXISTS hprof_turmahorariotravado (
    id              BIGINT       NOT NULL AUTO_INCREMENT,
    id_turma        INT          NOT NULL                COMMENT 'hprof_turmapadraoescola.TurmaId',
    slot            INT          NOT NULL                COMMENT 'posição travada na grade, 0-indexada (0 = primeira aula do período)',
    motivo          VARCHAR(120) NULL                     COMMENT 'anotação livre (ex.: "turma Integral com carga menor")',
    criado_em       DATETIME(3)  NOT NULL DEFAULT CURRENT_TIMESTAMP(3),
    criado_por      VARCHAR(100) NOT NULL DEFAULT 'sistema' COMMENT 'Usuário, cliente de integração ou flyway',
    PRIMARY KEY (id),
    UNIQUE KEY uk_turmahorariotravado_turma_slot (id_turma, slot)
)
ENGINE = InnoDB
DEFAULT CHARSET = utf8mb4
COLLATE = utf8mb4_unicode_ci
COMMENT = 'Posições de horário travadas por turma (sem professor, fora da conta do Fechamento Inteligente)';
