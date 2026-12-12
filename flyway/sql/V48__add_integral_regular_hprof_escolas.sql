-- ============================================================================
-- V48 — hprof_escolas.PeriodoIntegral / BloqueioIntegralInicio
-- Indica qual período (Manhã ou Tarde) é o Integral nesta escola, e se o
-- bloqueio das aulas extras do Integral fica nas 2 primeiras ou nas 2 últimas
-- aulas do dia. Preenchido pelo diretor na tela "Cadastrar Turmas".
-- Só ACRESCENTA colunas novas; não mexe em nada existente.
-- ============================================================================

ALTER TABLE hprof_escolas
    ADD COLUMN PeriodoIntegral VARCHAR(10) NULL
        COMMENT 'MANHA ou TARDE: qual período é o Integral nesta escola. NULL = não configurado.'
        AFTER QuantidadeHorariosNoite,
    ADD COLUMN BloqueioIntegralInicio TINYINT(1) NULL
        COMMENT '1 = bloqueia as 2 primeiras aulas do Integral; 0 = bloqueia as 2 últimas; NULL = não configurado.'
        AFTER PeriodoIntegral;
