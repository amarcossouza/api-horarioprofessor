-- ============================================================================
-- V46 — hprof_kit_professorconta.senha_texto
-- Kit Alegria — guarda a senha do professor também em texto puro (além do hash
-- que já existia), pra escola/admin conseguir consultar e repassar quando o
-- professor esquece. Só ACRESCENTA uma coluna nova; não mexe em nada existente.
-- ============================================================================

ALTER TABLE hprof_kit_professorconta
    ADD COLUMN senha_texto VARCHAR(100) NULL
        COMMENT 'Senha do professor em texto puro, do jeito que foi digitada/gerada (pra consulta do admin/escola)'
        AFTER email;
