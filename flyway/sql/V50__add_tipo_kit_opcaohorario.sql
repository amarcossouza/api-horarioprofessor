ALTER TABLE hprof_kit_opcaohorario
    ADD COLUMN tipo VARCHAR(10) NULL
        COMMENT 'HL (Hora Livre), HA (Hora Atividade), ATPC, BL (Bloqueio) ou AC (Acumulo Cargo) - igual ao Cadastro de Opcoes. NULL = celula sem marcacao.'
        AFTER aula;
