-- ============================================================================
-- V52 — Integral por turma + quantidade de aulas do Integral em coluna própria
--
-- Corrige um problema da V48: o botão "Salvar configuração do Integral" estava
-- gravando a quantidade de aulas do Integral DIRETO em QuantidadeHorariosManha/
-- QuantidadeHorariosTarde - que é a quantidade NORMAL do período, usada pela
-- escola inteira (inclusive turmas regulares). Isso fazia a escola toda "achar"
-- que o período tinha menos aulas, e não só as turmas Integral.
--
-- 1) Nova coluna dedicada QuantidadeAulasIntegral em hprof_escolas - a
--    quantidade de aulas do Integral passa a ficar isolada aqui, sem nunca
--    mais sobrescrever QuantidadeHorariosManha/Tarde.
-- 2) Nova coluna Integral em hprof_turmapadraoescola - marca cada turma
--    individualmente como Integral (1) ou Regular (0, valor padrão). Só as
--    turmas marcadas Integral entram no bloqueio das 2 primeiras/últimas
--    aulas em hprof_turmahorariotravado.
--
-- Só ACRESCENTA colunas novas; não mexe em nada existente.
-- ============================================================================

ALTER TABLE hprof_escolas
    ADD COLUMN QuantidadeAulasIntegral INT NULL
        COMMENT 'Quantidade de aulas do período Integral (isolada - nunca sobrescreve QuantidadeHorariosManha/Tarde). NULL = não configurado.'
        AFTER BloqueioIntegralInicio;

ALTER TABLE hprof_turmapadraoescola
    ADD COLUMN Integral TINYINT(1) NOT NULL DEFAULT 0
        COMMENT '1 = turma Integral (sofre o ajuste de bloqueio das 2 primeiras/últimas aulas); 0 = turma Regular (padrão, não sofre o ajuste).'
        AFTER Turmas;
