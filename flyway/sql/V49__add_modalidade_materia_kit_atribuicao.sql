-- ============================================================================
-- V49 — hprof_kit_atribuicao.modalidade / materia_sigla / materia_descricao
-- Kit Alegria — Opção de Horário passa a ler Matéria direto de
-- hprof_materiaaulasporano (a mesma tabela da tela "Matéria x Aulas por Ano"),
-- filtrada por Modalidade (campo novo, igual ao Cadastro de Professor).
-- id_disciplina continua existindo (nulo passa a ser o normal nas novas
-- atribuições); nada existente foi alterado ou removido.
-- ============================================================================

ALTER TABLE hprof_kit_atribuicao
    ADD COLUMN modalidade VARCHAR(10) NULL
        COMMENT 'EI, EF1, EF2, EM, EJA, EE, EP ou SUP - igual ao Cadastro de Professor'
        AFTER id_disciplina,
    ADD COLUMN materia_sigla VARCHAR(10) NULL
        COMMENT 'Sigla da matéria em hprof_materiaaulasporano (ex.: HIS) - usada na carga NOME-SIGLA'
        AFTER modalidade,
    ADD COLUMN materia_descricao VARCHAR(150) NULL
        COMMENT 'Descrição da matéria em hprof_materiaaulasporano, só para exibição'
        AFTER materia_sigla;
