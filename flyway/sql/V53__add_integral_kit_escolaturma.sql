-- ============================================================================
-- V53 — Integral/Regular da turma, espelhado também no Kit Alegria
--
-- A V52 criou a coluna Integral em hprof_turmapadraoescola (sistema principal,
-- tela "Cadastrar Turmas"). O Kit Alegria tem sua PRÓPRIA cópia das turmas em
-- hprof_kit_escolaturma (sincronizada automaticamente a partir da principal,
-- ver KitEscolaService.SincronizarComSistemaPrincipalAsync), então precisa da
-- mesma informação pra poder "carimbar" Integral/Regular quando o professor
-- lê a turma dele no Kit.
--
-- Só ACRESCENTA uma coluna nova; não mexe em nada existente.
-- ============================================================================

ALTER TABLE hprof_kit_escolaturma
    ADD COLUMN integral TINYINT(1) NOT NULL DEFAULT 0
        COMMENT '1 = turma Integral; 0 = turma Regular (padrão). Espelha hprof_turmapadraoescola.Integral.'
        AFTER codigo;
