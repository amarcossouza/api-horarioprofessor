using System.Data;
using API_HorarioProfessor.Kit.Contratos;
using Dapper;

namespace API_HorarioProfessor.Kit.Servicos;

/// <summary>
/// Ponte entre o Kit Alegria (Opção de Horário) e o Cadastro de Professor (hprof_cadastroprofessor),
/// mais a trava que o diretor liga no Horário Professor pra parar essa ponte quando ele mesmo já
/// estiver montando o horário manualmente.
/// </summary>
public interface IKitIntegracaoService
{
    Task<KitBloqueioDto> ObterBloqueioAsync(int idEscola, int ano, string periodo);
    Task DefinirBloqueioAsync(int idEscola, KitBloqueioPedido pedido, string usuario);
    Task<List<KitIntegracaoPendenteDto>> ListarPendentesAsync(int idEscola, int ano, string? periodo);
    Task AplicarPendenteAsync(int idEscola, long idPendente, string usuario);
    Task DescartarPendenteAsync(int idEscola, long idPendente, string usuario);

    /// <summary>Chamado pelo botão "Cadastrar professor" do Kit Alegria, depois que a Opção de Horário já foi salva.</summary>
    Task<KitIntegracaoResultadoDto> IntegrarAsync(long idCadastro, long idConta, string usuario);
}

public sealed class KitIntegracaoService : IKitIntegracaoService
{
    private static readonly string[] PeriodosValidos = { "Manha", "Tarde", "Noite", "Integral" };

    private readonly KitConexao _conexao;
    private readonly IKitCadastroService _cadastro;

    public KitIntegracaoService(KitConexao conexao, IKitCadastroService cadastro)
    {
        _conexao = conexao;
        _cadastro = cadastro;
    }

    // ------------------------------ trava do diretor ------------------------------

    public async Task<KitBloqueioDto> ObterBloqueioAsync(int idEscola, int ano, string periodo)
    {
        var p = KitUtil.Periodo(periodo);
        await using var cn = await _conexao.AbrirAsync();
        var bloqueado = await cn.ExecuteScalarAsync<bool?>(
            "SELECT bloqueado FROM hprof_kit_bloqueiointegracao WHERE id_escola = @e AND ano_letivo = @a AND periodo = @p",
            new { e = idEscola, a = ano, p });
        return new KitBloqueioDto { Ano = ano, Periodo = p, Bloqueado = bloqueado ?? false };
    }

    public async Task DefinirBloqueioAsync(int idEscola, KitBloqueioPedido pedido, string usuario)
    {
        var p = KitUtil.Periodo(pedido.Periodo);
        if (!PeriodosValidos.Contains(p)) throw new KitRegraException("Período inválido.");
        await using var cn = await _conexao.AbrirAsync();
        await cn.ExecuteAsync(
            """
            INSERT INTO hprof_kit_bloqueiointegracao (id_escola, ano_letivo, periodo, bloqueado, atualizado_por)
            VALUES (@e, @a, @p, @b, @u)
            ON DUPLICATE KEY UPDATE bloqueado = VALUES(bloqueado), atualizado_por = VALUES(atualizado_por)
            """, new { e = idEscola, a = pedido.Ano, p, b = pedido.Bloqueado, u = KitTabelas.Cortar(usuario, 100) });
    }

    // ------------------------------ fila de pendências ------------------------------

    public async Task<List<KitIntegracaoPendenteDto>> ListarPendentesAsync(int idEscola, int ano, string? periodo)
    {
        await using var cn = await _conexao.AbrirAsync();
        var p = string.IsNullOrWhiteSpace(periodo) ? null : KitUtil.Periodo(periodo);
        return (await cn.QueryAsync<KitIntegracaoPendenteDto>(
            """
            SELECT id AS Id, id_escola AS IdEscola, ano_letivo AS AnoLetivo, periodo AS Periodo, nome_professor AS NomeProfessor,
                   modalidade AS Modalidade, materia_sigla AS MateriaSigla, materia_descricao AS MateriaDescricao,
                   quantidade_aula AS QuantidadeAula, turmas_atribuidas AS TurmasAtribuidas, situacao AS Situacao, atualizado_em AS AtualizadoEm
              FROM hprof_kit_integracaopendente
             WHERE id_escola = @e AND ano_letivo = @a AND situacao = 'pendente' AND (@p IS NULL OR periodo = @p)
             ORDER BY nome_professor
            """, new { e = idEscola, a = ano, p })).ToList();
    }

    public async Task AplicarPendenteAsync(int idEscola, long idPendente, string usuario)
    {
        await using var cn = await _conexao.AbrirAsync();
        await using var tx = await cn.BeginTransactionAsync();
        var pend = await cn.QuerySingleOrDefaultAsync<KitIntegracaoPendenteDto>(
            """
            SELECT id AS Id, id_escola AS IdEscola, ano_letivo AS AnoLetivo, periodo AS Periodo, nome_professor AS NomeProfessor,
                   modalidade AS Modalidade, materia_sigla AS MateriaSigla, materia_descricao AS MateriaDescricao,
                   quantidade_aula AS QuantidadeAula, turmas_atribuidas AS TurmasAtribuidas, situacao AS Situacao, atualizado_em AS AtualizadoEm
              FROM hprof_kit_integracaopendente WHERE id = @id AND id_escola = @e
            """, new { id = idPendente, e = idEscola }, tx);
        if (pend is null) throw new KitRegraException("Pendência não encontrada.");
        if (pend.Situacao != "pendente") throw new KitRegraException("Esta pendência já foi tratada.");

        await GravarCadastroProfessorAsync(cn, tx, pend.IdEscola, pend.AnoLetivo, pend.Periodo, pend.NomeProfessor,
            pend.Modalidade, pend.MateriaSigla, pend.MateriaDescricao, pend.QuantidadeAula, pend.TurmasAtribuidas, usuario);

        await cn.ExecuteAsync("UPDATE hprof_kit_integracaopendente SET situacao = 'aplicado', atualizado_por = @u WHERE id = @id",
            new { id = idPendente, u = KitTabelas.Cortar(usuario, 100) }, tx);
        await tx.CommitAsync();
    }

    public async Task DescartarPendenteAsync(int idEscola, long idPendente, string usuario)
    {
        await using var cn = await _conexao.AbrirAsync();
        var linhas = await cn.ExecuteAsync(
            "UPDATE hprof_kit_integracaopendente SET situacao = 'descartado', atualizado_por = @u WHERE id = @id AND id_escola = @e AND situacao = 'pendente'",
            new { id = idPendente, e = idEscola, u = KitTabelas.Cortar(usuario, 100) });
        if (linhas == 0) throw new KitRegraException("Pendência não encontrada ou já tratada.");
    }

    // ------------------------------ integração a partir do Kit Alegria ------------------------------

    public async Task<KitIntegracaoResultadoDto> IntegrarAsync(long idCadastro, long idConta, string usuario)
    {
        var cadastro = await _cadastro.ObterAsync(idCadastro, idConta, null);
        var resultado = new KitIntegracaoResultadoDto();
        var nomeBase = KitUtil.NormalizarNome(cadastro.Pessoais.Nome);
        if (string.IsNullOrWhiteSpace(nomeBase))
        {
            resultado.Avisos.Add("Preencha o nome do professor em Dados pessoais antes de cadastrar.");
            return resultado;
        }

        await using var cn = await _conexao.AbrirAsync();
        var turmasPorId = (await cn.QueryAsync<(long Id, string Codigo)>(
            "SELECT id, codigo FROM hprof_kit_escolaturma WHERE id_escola = @e",
            new { e = cadastro.IdEscola })).ToDictionary(t => t.Id, t => t.Codigo);
        // So aqui (na hora de mandar pro Cadastro de Professor), e nao no autosave do rascunho, e que
        // checamos se a materia realmente existe em Matéria x Aulas por Ano - pra nao bloquear o rascunho
        // por causa de uma combinacao ainda incompleta/errada, mas tambem nao deixar passar pro sistema de
        // Horario um lancamento que nao bate com nada de verdade. Maiusculo dos dois lados pelo mesmo motivo
        // de antes: hprof_materiaaulasporano guarda "MANHA"/"TARDE"/"NOITE", KitUtil.Periodo() devolve "Manha".
        var materiasValidas = (await cn.QueryAsync<(string Periodo, string Modalidade, string Sigla)>(
            "SELECT Periodo, ModalidadeEscolar AS Modalidade, Sigla FROM hprof_materiaaulasporano WHERE EscolaId = @e AND AnoLetivo = @a",
            new { e = cadastro.IdEscola, a = cadastro.AnoReferencia }))
            .Select(m => (
                Periodo: (m.Periodo ?? "").Trim().ToUpperInvariant(),
                Modalidade: (m.Modalidade ?? "").Trim().ToUpperInvariant(),
                Sigla: (m.Sigla ?? "").Trim().ToUpperInvariant()))
            .ToHashSet();

        var n = 0;
        foreach (var a in cadastro.Atribuicoes)
        {
            var indice = n;
            n++;
            var nome = $"Opção de Horário {n}";
            if (string.IsNullOrWhiteSpace(a.Modalidade) || string.IsNullOrWhiteSpace(a.MateriaSigla) || string.IsNullOrWhiteSpace(a.Periodo) || a.NumeroAulas is null or <= 0)
            {
                var msg = $"{nome}: preencha modalidade, matéria, período e número de aulas pra poder cadastrar.";
                resultado.Avisos.Add(msg);
                resultado.Itens.Add(new KitIntegracaoItemResultadoDto { Indice = indice, MateriaSigla = a.MateriaSigla, Situacao = "erro", Mensagem = msg });
                continue;
            }
            if (a.Turmas.Count == 0)
            {
                var msg = $"{nome}: selecione ao menos uma turma pra poder cadastrar.";
                resultado.Avisos.Add(msg);
                resultado.Itens.Add(new KitIntegracaoItemResultadoDto { Indice = indice, MateriaSigla = a.MateriaSigla, Situacao = "erro", Mensagem = msg });
                continue;
            }
            var chaveMateria = (
                Periodo: a.Periodo.Trim().ToUpperInvariant(),
                Modalidade: a.Modalidade.Trim().ToUpperInvariant(),
                Sigla: a.MateriaSigla.Trim().ToUpperInvariant());
            if (!materiasValidas.Contains(chaveMateria))
            {
                var msg = $"{nome}: matéria não encontrada em Matéria x Aulas por Ano para essa modalidade/período.";
                resultado.Avisos.Add(msg);
                resultado.Itens.Add(new KitIntegracaoItemResultadoDto { Indice = indice, MateriaSigla = a.MateriaSigla, Situacao = "erro", Mensagem = msg });
                continue;
            }

            var periodo = KitUtil.Periodo(a.Periodo);
            var turmasCsv = string.Join(",", a.Turmas.Select(id => turmasPorId.GetValueOrDefault(id)).OfType<string>());
            var nomeProfessor = $"{nomeBase}-{a.MateriaSigla!.Trim().ToUpperInvariant()}";

            var bloqueio = await cn.ExecuteScalarAsync<bool?>(
                "SELECT bloqueado FROM hprof_kit_bloqueiointegracao WHERE id_escola = @e AND ano_letivo = @a AND periodo = @p",
                new { e = cadastro.IdEscola, a = cadastro.AnoReferencia, p = periodo });

            if (bloqueio == true)
            {
                await cn.ExecuteAsync(
                    """
                    INSERT INTO hprof_kit_integracaopendente
                        (id_escola, ano_letivo, periodo, nome_professor, modalidade, materia_sigla, materia_descricao, quantidade_aula, turmas_atribuidas, situacao, criado_por)
                    VALUES (@e, @a, @p, @n, @mod, @sigla, @desc, @qtd, @turmas, 'pendente', @u)
                    ON DUPLICATE KEY UPDATE
                        modalidade = VALUES(modalidade), materia_sigla = VALUES(materia_sigla), materia_descricao = VALUES(materia_descricao),
                        quantidade_aula = VALUES(quantidade_aula), turmas_atribuidas = VALUES(turmas_atribuidas),
                        situacao = 'pendente', atualizado_por = VALUES(criado_por)
                    """,
                    new
                    {
                        e = cadastro.IdEscola, a = cadastro.AnoReferencia, p = periodo, n = nomeProfessor,
                        mod = a.Modalidade, sigla = a.MateriaSigla, desc = a.MateriaDescricao, qtd = a.NumeroAulas, turmas = turmasCsv,
                        u = KitTabelas.Cortar(usuario, 100)
                    });
                resultado.QuantidadePendente++;
                var msgPendente = $"{nome}: o diretor bloqueou a integração automática para {periodo}/{cadastro.AnoReferencia} - ficou guardado pra revisão dele.";
                resultado.Avisos.Add(msgPendente);
                resultado.Itens.Add(new KitIntegracaoItemResultadoDto { Indice = indice, MateriaSigla = a.MateriaSigla, Situacao = "pendente", Mensagem = msgPendente });
            }
            else
            {
                await using var tx = await cn.BeginTransactionAsync();
                await GravarCadastroProfessorAsync(cn, tx, cadastro.IdEscola, cadastro.AnoReferencia, periodo, nomeProfessor,
                    a.Modalidade, a.MateriaSigla, a.MateriaDescricao, a.NumeroAulas, turmasCsv, usuario);
                await tx.CommitAsync();
                resultado.QuantidadeIntegrada++;
                resultado.Itens.Add(new KitIntegracaoItemResultadoDto { Indice = indice, MateriaSigla = a.MateriaSigla, Situacao = "integrado", Mensagem = $"{nome}: cadastrado como {nomeProfessor}." });
            }
        }

        return resultado;
    }

    /// <summary>
    /// Insere ou atualiza em hprof_cadastroprofessor (tabela existente, não alterada), igual ao que
    /// CadastroProfessorService.AdicionarProfessorAsync/AtualizarProfessorAsync já fazem hoje: o nome
    /// do professor (já no formato NOME-SIGLA) decide se é um professor novo ou uma atualização.
    /// </summary>
    private static async Task GravarCadastroProfessorAsync(IDbConnection cn, IDbTransaction tx, int idEscola, int ano, string periodo,
        string nomeProfessor, string? modalidade, string? materiaSigla, string? materiaDescricao, int? quantidadeAula, string? turmasCsv, string usuario)
    {
        var fkMateria = await cn.ExecuteScalarAsync<int?>(
            "SELECT Id FROM hprof_materiaaulasporano WHERE EscolaId = @e AND AnoLetivo = @a AND Periodo = @p AND ModalidadeEscolar = @m AND Sigla = @s LIMIT 1",
            new { e = idEscola, a = ano, p = periodo, m = modalidade, s = materiaSigla }, tx) ?? 0;

        var professorId = await cn.ExecuteScalarAsync<int?>(
            "SELECT ProfessorId FROM hprof_cadastroprofessor WHERE IdEscola = @e AND AnoLetivo = @a AND Periodo = @p AND NomeProfessor = @n LIMIT 1",
            new { e = idEscola, a = ano, p = periodo, n = nomeProfessor }, tx);

        if (professorId is null)
        {
            await cn.ExecuteAsync(
                """
                INSERT INTO hprof_cadastroprofessor
                    (IdEscola, NomeProfessor, TurmasAtribuidas, Materia, QuantidadeAula, AnoLetivo, Periodo, fk_MateriaAulasPorAno, Modalidade)
                VALUES
                    (@IdEscola, @NomeProfessor, @TurmasAtribuidas, @Materia, @QuantidadeAula, @AnoLetivo, @Periodo, @fk_MateriaAulasPorAno, @Modalidade)
                """,
                new
                {
                    IdEscola = idEscola, NomeProfessor = nomeProfessor, TurmasAtribuidas = turmasCsv, Materia = materiaSigla,
                    QuantidadeAula = quantidadeAula, AnoLetivo = ano, Periodo = periodo, fk_MateriaAulasPorAno = fkMateria, Modalidade = modalidade
                }, tx);
        }
        else
        {
            await cn.ExecuteAsync(
                """
                UPDATE hprof_cadastroprofessor
                   SET TurmasAtribuidas = @TurmasAtribuidas, Materia = @Materia, QuantidadeAula = @QuantidadeAula,
                       fk_MateriaAulasPorAno = @fk_MateriaAulasPorAno, Modalidade = @Modalidade
                 WHERE ProfessorId = @Id
                """,
                new { Id = professorId.Value, TurmasAtribuidas = turmasCsv, Materia = materiaSigla, QuantidadeAula = quantidadeAula, fk_MateriaAulasPorAno = fkMateria, Modalidade = modalidade }, tx);
        }
        _ = usuario;
    }
}
