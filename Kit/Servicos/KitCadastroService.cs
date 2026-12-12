using System.Data;
using System.Text.Json;
using API_HorarioProfessor.Kit.Contratos;
using Dapper;
using MySqlConnector;

namespace API_HorarioProfessor.Kit.Servicos;

public interface IKitCadastroService
{
    Task<List<KitAnoDto>> ListarAnosAsync(long idConta, int idEscola);
    Task<KitAnoAnteriorDto> AnoAnteriorAsync(long idConta, int idEscola, int ano);
    Task<KitIniciarResposta> IniciarAsync(KitIniciarPedido p);
    Task<KitCadastroDto> ObterAsync(long idCadastro, long? idConta, int? idEscola);
    Task<KitSalvarResposta> SalvarSecaoAsync(long idCadastro, long idConta, string secao, JsonElement corpo, string? ip);
}

/// <summary>
/// Cadastro anual do professor (a fotografia do ano). Cada parte do formulário é salva separada,
/// enquanto o professor preenche; o ano anterior nunca é alterado.
/// </summary>
public sealed class KitCadastroService : IKitCadastroService
{
    public const string TPessoais = "hprof_kit_dadospessoais";
    public const string TFuncionais = "hprof_kit_dadosfuncionais";
    public const string TEscolaridade = "hprof_kit_escolaridade";
    public const string TAcumulo = "hprof_kit_acumulo";
    public const string TFamilia = "hprof_kit_declaracaofamilia";
    public const string TBeneficiario = "hprof_kit_beneficiario";
    public const string TBens = "hprof_kit_declaracaobens";
    public const string TBem = "hprof_kit_bem";
    public const string TSindicato = "hprof_kit_declaracaosindicato";
    public const string TFiliacao = "hprof_kit_sindicatofiliacao";
    public const string TAtribuicao = "hprof_kit_atribuicao";

    private readonly KitConexao _conexao;
    private readonly IKitEscolaService _escola;

    public KitCadastroService(KitConexao conexao, IKitEscolaService escola)
    {
        _conexao = conexao;
        _escola = escola;
    }

    // ------------------------------ anos ------------------------------

    public async Task<List<KitAnoDto>> ListarAnosAsync(long idConta, int idEscola)
    {
        await using var cn = await _conexao.AbrirAsync();
        return (await cn.QueryAsync<KitAnoDto>(
            """
            SELECT id AS Id, id_escola AS IdEscola, ano_referencia AS AnoReferencia, situacao AS Situacao,
                   ultimo_salvamento_em AS UltimoSalvamentoEm, documentos_gerados_em AS DocumentosGeradosEm
              FROM hprof_kit_cadastroanual
             WHERE id_conta = @c AND id_escola = @e
             ORDER BY ano_referencia DESC
            """, new { c = idConta, e = idEscola })).ToList();
    }

    public async Task<KitAnoAnteriorDto> AnoAnteriorAsync(long idConta, int idEscola, int ano)
    {
        await using var cn = await _conexao.AbrirAsync();
        var linha = await AnteriorAsync(cn, null, idConta, idEscola, ano);
        return linha is null ? new KitAnoAnteriorDto() : new KitAnoAnteriorDto { Existe = true, Ano = linha.Ano, IdCadastro = linha.Id };
    }

    private static Task<AnoLinha?> AnteriorAsync(IDbConnection cn, IDbTransaction? tx, long idConta, int idEscola, int ano) =>
        cn.QueryFirstOrDefaultAsync<AnoLinha?>(
            """
            SELECT id AS Id, ano_referencia AS Ano FROM hprof_kit_cadastroanual
             WHERE id_conta = @c AND id_escola = @e AND ano_referencia < @a
             ORDER BY ano_referencia DESC LIMIT 1
            """, new { c = idConta, e = idEscola, a = ano }, tx);

    // ------------------------------ iniciar o ano (com ou sem importação) ------------------------------

    public async Task<KitIniciarResposta> IniciarAsync(KitIniciarPedido p)
    {
        if (p.Ano is < 2000 or > 2100) throw new KitRegraException("Informe o ano do documento (ex.: 2026).");
        await using var cn = await _conexao.AbrirAsync();
        var vinculado = await cn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM hprof_kit_professorescola WHERE id_conta = @c AND id_escola = @e AND ativo = 1",
            new { c = p.IdConta, e = p.IdEscola });
        if (vinculado == 0) throw new KitRegraException("Você não está vinculado a esta escola.");

        var existente = await cn.ExecuteScalarAsync<long?>(
            "SELECT id FROM hprof_kit_cadastroanual WHERE id_conta = @c AND id_escola = @e AND ano_referencia = @a",
            new { c = p.IdConta, e = p.IdEscola, a = p.Ano });
        if (existente is not null) return new KitIniciarResposta { IdCadastro = existente.Value, JaExistia = true };

        var resposta = new KitIniciarResposta();
        const string usuario = "professor";
        await using var tx = await cn.BeginTransactionAsync();
        var anterior = p.ImportarAnoAnterior ? await AnteriorAsync(cn, tx, p.IdConta, p.IdEscola, p.Ano) : null;
        var id = await cn.ExecuteScalarAsync<long>(
            """
            INSERT INTO hprof_kit_cadastroanual (id_escola, id_conta, ano_referencia, id_cadastro_origem, ultimo_salvamento_em, criado_por)
            VALUES (@e, @c, @a, @o, NOW(3), @u);
            SELECT LAST_INSERT_ID();
            """, new { e = p.IdEscola, c = p.IdConta, a = p.Ano, o = anterior?.Id, u = usuario }, tx);

        if (anterior is not null)
        {
            await CopiarAnoAsync(cn, tx, anterior.Id, id, p.IdEscola, p.Ano, usuario, resposta.Avisos);
            await KitTabelas.RegistrarAlteracaoAsync(cn, tx, p.IdEscola, id, "cadastro", "IMPORTAR",
                new { ano = anterior.Ano, idCadastro = anterior.Id }, new { ano = p.Ano, idCadastro = id }, p.Ip, usuario);
            resposta.AnoImportado = anterior.Ano;
        }
        else
        {
            // começa com o que a conta já sabe: nome, RG, e-mail e RF
            var conta = await cn.QuerySingleAsync<ContaLinha>(
                "SELECT nome AS Nome, rg AS Rg, email AS Email, rf AS Rf FROM hprof_kit_professorconta WHERE id = @c", new { c = p.IdConta }, tx);
            await KitTabelas.GravarUmAsync(cn, tx, TPessoais, p.IdEscola, id, new KitPessoaisDto { Nome = conta.Nome, Rg = conta.Rg, Email = conta.Email }, usuario);
            await KitTabelas.GravarUmAsync(cn, tx, TFuncionais, p.IdEscola, id, new KitFuncionaisDto { Rf = conta.Rf }, usuario);
            await KitTabelas.RegistrarAlteracaoAsync(cn, tx, p.IdEscola, id, "cadastro", "INSERIR", null, new { ano = p.Ano }, p.Ip, usuario);
        }
        await tx.CommitAsync();
        await KitTabelas.RegistrarAcessoAsync(cn, p.IdEscola, p.IdConta, null, anterior is null ? "INICIAR_ANO" : "IMPORTAR_ANO_ANTERIOR",
            true, p.Ip, null, anterior is null ? $"ano {p.Ano}" : $"ano {p.Ano} a partir de {anterior.Ano}");
        resposta.IdCadastro = id;
        return resposta;
    }

    private static async Task CopiarAnoAsync(MySqlConnection cn, IDbTransaction tx, long origem, long destino, int idEscola, int ano, string usuario, List<string> avisos)
    {
        await KitTabelas.CopiarUmAsync(cn, tx, TPessoais, typeof(KitPessoaisDto), origem, destino, usuario);
        await KitTabelas.CopiarUmAsync(cn, tx, TFuncionais, typeof(KitFuncionaisDto), origem, destino, usuario);
        await KitTabelas.CopiarUmAsync(cn, tx, TEscolaridade, typeof(KitEscolaridadeDto), origem, destino, usuario);
        await KitTabelas.CopiarUmAsync(cn, tx, TAcumulo, typeof(KitAcumuloDto), origem, destino, usuario);
        await KitTabelas.CopiarUmAsync(cn, tx, TFamilia, typeof(KitFamiliaColunas), origem, destino, usuario);
        await KitTabelas.CopiarUmAsync(cn, tx, TBens, typeof(KitBensColunas), origem, destino, usuario);
        await KitTabelas.CopiarUmAsync(cn, tx, TSindicato, typeof(KitSindicatoColunas), origem, destino, usuario);
        await KitTabelas.CopiarListaAsync(cn, tx, TBeneficiario, typeof(KitBeneficiarioDto), origem, destino, usuario);
        await KitTabelas.CopiarListaAsync(cn, tx, TBem, typeof(KitBemDto), origem, destino, usuario);
        await KitTabelas.CopiarListaAsync(cn, tx, TFiliacao, typeof(KitFiliacaoDto), origem, destino, usuario);

        // atribuições: cada uma ganha um id novo; as turmas são ligadas às turmas do novo ano pelo código e período
        var atribuicoes = await KitTabelas.LerListaAsync<KitAtribuicaoColunas>(cn, tx, TAtribuicao, origem);
        var ordem = 0;
        foreach (var a in atribuicoes)
        {
            ordem++;
            var nova = await cn.ExecuteScalarAsync<long>(
                """
                INSERT INTO hprof_kit_atribuicao (id_escola, id_cadastro, id_disciplina, modalidade, materia_sigla, materia_descricao, periodo, numero_aulas, jornada, ordem, criado_por)
                SELECT id_escola, @d, id_disciplina, modalidade, materia_sigla, materia_descricao, periodo, numero_aulas, jornada, @o, @u FROM hprof_kit_atribuicao WHERE id = @a;
                SELECT LAST_INSERT_ID();
                """, new { d = destino, o = ordem, u = usuario, a = a.Id }, tx);
            var turmasAntes = await cn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM hprof_kit_atribuicaoturma WHERE id_atribuicao = @a AND ativo = 1", new { a = a.Id }, tx);
            var turmasCopiadas = await cn.ExecuteAsync(
                """
                INSERT INTO hprof_kit_atribuicaoturma (id_escola, id_atribuicao, id_turma, criado_por)
                SELECT tn.id_escola, @n, tn.id, @u
                  FROM hprof_kit_atribuicaoturma at
                  JOIN hprof_kit_escolaturma tv ON tv.id = at.id_turma
                  JOIN hprof_kit_escolaturma tn ON tn.id_escola = tv.id_escola AND tn.periodo = tv.periodo
                                               AND tn.codigo = tv.codigo AND tn.ano_letivo = @ano AND tn.ativo = 1
                 WHERE at.id_atribuicao = @a AND at.ativo = 1
                """, new { n = nova, u = usuario, a = a.Id, ano }, tx);
            if (turmasCopiadas < turmasAntes)
                avisos.Add($"{turmasAntes - turmasCopiadas} turma(s) do ano anterior ainda não foram cadastradas pela escola em {ano} e ficaram desmarcadas.");
            await cn.ExecuteAsync(
                """
                INSERT INTO hprof_kit_opcaohorario (id_escola, id_atribuicao, opcao, dia, aula, criado_por)
                SELECT id_escola, @n, opcao, dia, aula, @u FROM hprof_kit_opcaohorario WHERE id_atribuicao = @a AND ativo = 1
                """, new { n = nova, u = usuario, a = a.Id }, tx);
        }
        _ = idEscola;
    }

    // ------------------------------ leitura ------------------------------

    public async Task<KitCadastroDto> ObterAsync(long idCadastro, long? idConta, int? idEscola)
    {
        await using var cn = await _conexao.AbrirAsync();
        var c = await CabecaAsync(cn, null, idCadastro);
        if (idConta is not null && c.IdConta != idConta) throw new KitRegraException("Cadastro não encontrado.");
        if (idEscola is not null && c.IdEscola != idEscola) throw new KitRegraException("Cadastro não encontrado.");

        c.Pessoais = await KitTabelas.LerUmAsync<KitPessoaisDto>(cn, null, TPessoais, idCadastro);
        c.Funcionais = await KitTabelas.LerUmAsync<KitFuncionaisDto>(cn, null, TFuncionais, idCadastro);
        c.Escolaridade = await KitTabelas.LerUmAsync<KitEscolaridadeDto>(cn, null, TEscolaridade, idCadastro);
        c.Acumulo = await KitTabelas.LerUmAsync<KitAcumuloDto>(cn, null, TAcumulo, idCadastro);
        c.Familia = await LerFamiliaAsync(cn, null, idCadastro);
        c.Bens = await LerBensAsync(cn, null, idCadastro);
        c.Sindicato = await LerSindicatoAsync(cn, null, idCadastro);
        c.Atribuicoes = await LerAtribuicoesAsync(cn, null, idCadastro);
        c.Apoio = await _escola.ApoioAsync(cn, c.IdEscola, c.AnoReferencia);
        return c;
    }

    private static async Task<KitCadastroDto> CabecaAsync(IDbConnection cn, IDbTransaction? tx, long idCadastro) =>
        await cn.QuerySingleOrDefaultAsync<KitCadastroDto>(
            """
            SELECT id AS Id, id_escola AS IdEscola, id_conta AS IdConta, ano_referencia AS AnoReferencia, situacao AS Situacao,
                   id_cadastro_origem AS IdCadastroOrigem, ultimo_salvamento_em AS UltimoSalvamentoEm, documentos_gerados_em AS DocumentosGeradosEm
              FROM hprof_kit_cadastroanual WHERE id = @id
            """, new { id = idCadastro }, tx) ?? throw new KitRegraException("Cadastro não encontrado.");

    private static async Task<KitFamiliaDto> LerFamiliaAsync(IDbConnection cn, IDbTransaction? tx, long id)
    {
        var col = await KitTabelas.LerUmAsync<KitFamiliaColunas>(cn, tx, TFamilia, id);
        return new KitFamiliaDto { Observacoes = col.Observacoes, Beneficiarios = await KitTabelas.LerListaAsync<KitBeneficiarioDto>(cn, tx, TBeneficiario, id) };
    }

    private static async Task<KitBensDto> LerBensAsync(IDbConnection cn, IDbTransaction? tx, long id)
    {
        var col = await KitTabelas.LerUmAsync<KitBensColunas>(cn, tx, TBens, id);
        return new KitBensDto { PossuiBens = col.PossuiBens, Itens = await KitTabelas.LerListaAsync<KitBemDto>(cn, tx, TBem, id) };
    }

    private static async Task<KitSindicatoDto> LerSindicatoAsync(IDbConnection cn, IDbTransaction? tx, long id)
    {
        var col = await KitTabelas.LerUmAsync<KitSindicatoColunas>(cn, tx, TSindicato, id);
        return new KitSindicatoDto
        {
            Sindicalizado = col.Sindicalizado, AnoDispensaPonto = col.AnoDispensaPonto, SindicatoDispensa = col.SindicatoDispensa,
            Filiacoes = await KitTabelas.LerListaAsync<KitFiliacaoDto>(cn, tx, TFiliacao, id)
        };
    }

    private static async Task<List<KitAtribuicaoDto>> LerAtribuicoesAsync(IDbConnection cn, IDbTransaction? tx, long id)
    {
        var linhas = await KitTabelas.LerListaAsync<KitAtribuicaoColunas>(cn, tx, TAtribuicao, id);
        if (linhas.Count == 0) return new List<KitAtribuicaoDto>();
        var ids = linhas.Select(l => l.Id).ToList();
        var turmas = (await cn.QueryAsync<TurmaLinha>(
            "SELECT id_atribuicao AS IdAtribuicao, id_turma AS IdTurma FROM hprof_kit_atribuicaoturma WHERE id_atribuicao IN @ids AND ativo = 1",
            new { ids }, tx)).ToList();
        var celulas = (await cn.QueryAsync<CelulaLinha>(
            "SELECT id AS Id, id_atribuicao AS IdAtribuicao, opcao AS Opcao, dia AS Dia, aula AS Aula, tipo AS Tipo FROM hprof_kit_opcaohorario WHERE id_atribuicao IN @ids AND ativo = 1 ORDER BY dia, aula",
            new { ids }, tx)).ToList();
        return linhas.Select(l => new KitAtribuicaoDto
        {
            Id = l.Id, IdDisciplina = l.IdDisciplina, Modalidade = l.Modalidade, MateriaSigla = l.MateriaSigla, MateriaDescricao = l.MateriaDescricao,
            Periodo = l.Periodo, NumeroAulas = l.NumeroAulas, Jornada = l.Jornada,
            Turmas = turmas.Where(t => t.IdAtribuicao == l.Id).Select(t => t.IdTurma).ToList(),
            Opcao1 = celulas.Where(c => c.IdAtribuicao == l.Id && c.Opcao == 1).Select(c => new KitCelulaDto { Dia = c.Dia, Aula = c.Aula, Tipo = c.Tipo }).ToList(),
            Opcao2 = celulas.Where(c => c.IdAtribuicao == l.Id && c.Opcao == 2).Select(c => new KitCelulaDto { Dia = c.Dia, Aula = c.Aula, Tipo = c.Tipo }).ToList()
        }).ToList();
    }

    // ------------------------------ gravação por parte do formulário ------------------------------

    public async Task<KitSalvarResposta> SalvarSecaoAsync(long idCadastro, long idConta, string secao, JsonElement corpo, string? ip)
    {
        const string usuario = "professor";
        await using var cn = await _conexao.AbrirAsync();
        await using var tx = await cn.BeginTransactionAsync();
        var cab = await CabecaAsync(cn, tx, idCadastro);
        if (cab.IdConta != idConta) throw new KitRegraException("Cadastro não encontrado.");
        var e = cab.IdEscola;
        var resposta = new KitSalvarResposta();
        object? antes, depois;

        switch ((secao ?? "").ToLowerInvariant())
        {
            case "pessoais":
            {
                var novo = Ler<KitPessoaisDto>(corpo);
                antes = await KitTabelas.LerUmAsync<KitPessoaisDto>(cn, tx, TPessoais, idCadastro);
                if (Igual(antes, novo)) return await SemMudancaAsync(tx, cab);
                await KitTabelas.GravarUmAsync(cn, tx, TPessoais, e, idCadastro, novo, usuario);
                depois = novo;
                break;
            }
            case "funcionais":
            {
                var novo = Ler<KitFuncionaisDto>(corpo);
                antes = await KitTabelas.LerUmAsync<KitFuncionaisDto>(cn, tx, TFuncionais, idCadastro);
                if (Igual(antes, novo)) return await SemMudancaAsync(tx, cab);
                await KitTabelas.GravarUmAsync(cn, tx, TFuncionais, e, idCadastro, novo, usuario);
                depois = novo;
                break;
            }
            case "escolaridade":
            {
                var novo = Ler<KitEscolaridadeDto>(corpo);
                antes = await KitTabelas.LerUmAsync<KitEscolaridadeDto>(cn, tx, TEscolaridade, idCadastro);
                if (Igual(antes, novo)) return await SemMudancaAsync(tx, cab);
                await KitTabelas.GravarUmAsync(cn, tx, TEscolaridade, e, idCadastro, novo, usuario);
                depois = novo;
                break;
            }
            case "acumulo":
            {
                var novo = Ler<KitAcumuloDto>(corpo);
                antes = await KitTabelas.LerUmAsync<KitAcumuloDto>(cn, tx, TAcumulo, idCadastro);
                if (Igual(antes, novo)) return await SemMudancaAsync(tx, cab);
                await KitTabelas.GravarUmAsync(cn, tx, TAcumulo, e, idCadastro, novo, usuario);
                depois = novo;
                break;
            }
            case "familia":
            {
                var novo = Ler<KitFamiliaDto>(corpo);
                var atual = await LerFamiliaAsync(cn, tx, idCadastro);
                antes = atual;
                if (Igual(atual, novo)) return await SemMudancaAsync(tx, cab, atual.Beneficiarios.Select(b => b.Id));
                await KitTabelas.GravarUmAsync(cn, tx, TFamilia, e, idCadastro, new KitFamiliaColunas { Observacoes = novo.Observacoes }, usuario);
                resposta.Ids = await KitTabelas.SincronizarListaAsync(cn, tx, TBeneficiario, e, idCadastro, novo.Beneficiarios, usuario);
                depois = novo;
                break;
            }
            case "bens":
            {
                var novo = Ler<KitBensDto>(corpo);
                var atual = await LerBensAsync(cn, tx, idCadastro);
                antes = atual;
                if (Igual(atual, novo)) return await SemMudancaAsync(tx, cab, atual.Itens.Select(b => b.Id));
                await KitTabelas.GravarUmAsync(cn, tx, TBens, e, idCadastro, new KitBensColunas { PossuiBens = novo.PossuiBens }, usuario);
                resposta.Ids = await KitTabelas.SincronizarListaAsync(cn, tx, TBem, e, idCadastro, novo.Itens, usuario);
                depois = novo;
                break;
            }
            case "sindicato":
            {
                var novo = Ler<KitSindicatoDto>(corpo);
                if (novo.Filiacoes.Count > 3) throw new KitRegraException("No máximo 3 sindicatos.");
                var atual = await LerSindicatoAsync(cn, tx, idCadastro);
                antes = atual;
                if (Igual(atual, novo)) return await SemMudancaAsync(tx, cab, atual.Filiacoes.Select(f => f.Id));
                await KitTabelas.GravarUmAsync(cn, tx, TSindicato, e, idCadastro,
                    new KitSindicatoColunas { Sindicalizado = novo.Sindicalizado, AnoDispensaPonto = novo.AnoDispensaPonto, SindicatoDispensa = novo.SindicatoDispensa }, usuario);
                resposta.Ids = await KitTabelas.SincronizarListaAsync(cn, tx, TFiliacao, e, idCadastro, novo.Filiacoes, usuario);
                depois = novo;
                break;
            }
            case "atribuicoes":
            {
                var novo = Ler<List<KitAtribuicaoDto>>(corpo);
                var atual = await LerAtribuicoesAsync(cn, tx, idCadastro);
                antes = atual;
                foreach (var a in atual) Normalizar(a);
                foreach (var a in novo) Normalizar(a);
                if (Igual(atual, novo)) return await SemMudancaAsync(tx, cab, atual.Select(a => a.Id));
                await _escola.SincronizarComSistemaPrincipalAsync(cn, tx, cab.IdEscola, cab.AnoReferencia);
                await ValidarAtribuicoesAsync(cn, tx, cab, novo);
                var colunas = novo.Select(a => new KitAtribuicaoColunas
                {
                    Id = a.Id, IdDisciplina = a.IdDisciplina, Modalidade = a.Modalidade, MateriaSigla = a.MateriaSigla, MateriaDescricao = a.MateriaDescricao,
                    Periodo = a.Periodo, NumeroAulas = a.NumeroAulas, Jornada = a.Jornada
                }).ToList();
                resposta.Ids = await KitTabelas.SincronizarListaAsync(cn, tx, TAtribuicao, e, idCadastro, colunas, usuario);
                for (var i = 0; i < novo.Count; i++)
                {
                    novo[i].Id = resposta.Ids[i];
                    await GravarTurmasAsync(cn, tx, e, novo[i], usuario);
                    await GravarOpcoesAsync(cn, tx, e, novo[i], usuario);
                }
                depois = novo;
                break;
            }
            default:
                throw new KitRegraException($"Parte do cadastro desconhecida: {secao}.");
        }

        await KitTabelas.RegistrarAlteracaoAsync(cn, tx, e, idCadastro, secao!.ToLowerInvariant(), "ATUALIZAR", antes, depois, ip, usuario);
        resposta.SalvoEm = await MarcarSalvoAsync(cn, tx, idCadastro);
        await tx.CommitAsync();
        resposta.Alterado = true;
        return resposta;
    }

    private static async Task<KitSalvarResposta> SemMudancaAsync(MySqlTransaction tx, KitCadastroDto cab, IEnumerable<long>? ids = null)
    {
        await tx.RollbackAsync();
        return new KitSalvarResposta { Alterado = false, SalvoEm = cab.UltimoSalvamentoEm ?? DateTime.Now, Ids = ids?.ToList() ?? new List<long>() };
    }

    private static async Task<DateTime> MarcarSalvoAsync(IDbConnection cn, IDbTransaction tx, long idCadastro)
    {
        await cn.ExecuteAsync("UPDATE hprof_kit_cadastroanual SET ultimo_salvamento_em = NOW(3), atualizado_por = 'professor' WHERE id = @id", new { id = idCadastro }, tx);
        return await cn.ExecuteScalarAsync<DateTime>("SELECT ultimo_salvamento_em FROM hprof_kit_cadastroanual WHERE id = @id", new { id = idCadastro }, tx);
    }

    private static T Ler<T>(JsonElement corpo) where T : new()
    {
        try
        {
            var obj = corpo.Deserialize<T>(KitTabelas.Json) ?? new T();
            KitTabelas.LimparTextos(obj);
            return obj;
        }
        catch (JsonException ex)
        {
            throw new KitRegraException($"Dados inválidos: {ex.Message}");
        }
    }

    /// <summary>Compara pelo conteúdo (sem os ids das listas novas), para não gravar quando nada mudou.</summary>
    private static bool Igual(object a, object b) =>
        JsonSerializer.Serialize(a, a.GetType(), KitTabelas.Json) == JsonSerializer.Serialize(b, b.GetType(), KitTabelas.Json);

    private static void Normalizar(KitAtribuicaoDto a)
    {
        a.Periodo = string.IsNullOrWhiteSpace(a.Periodo) ? null : KitUtil.Periodo(a.Periodo);
        a.Jornada = string.IsNullOrWhiteSpace(a.Jornada) ? null : a.Jornada.Trim();
        a.Turmas = a.Turmas.Distinct().OrderBy(t => t).ToList();
        a.Opcao1 = a.Opcao1.GroupBy(c => (c.Dia, c.Aula)).Select(g => g.First()).OrderBy(c => c.Dia).ThenBy(c => c.Aula).ToList();
        a.Opcao2 = a.Opcao2.GroupBy(c => (c.Dia, c.Aula)).Select(g => g.First()).OrderBy(c => c.Dia).ThenBy(c => c.Aula).ToList();
    }

    private static readonly HashSet<string> TiposValidos = new(StringComparer.OrdinalIgnoreCase) { "HL", "HA", "ATPC", "BL", "AC" };

    private static async Task ValidarAtribuicoesAsync(IDbConnection cn, IDbTransaction tx, KitCadastroDto cab, List<KitAtribuicaoDto> lista)
    {
        var disciplinas = (await cn.QueryAsync<long>(
            "SELECT id FROM hprof_kit_escoladisciplina WHERE id_escola = @e", new { e = cab.IdEscola }, tx)).ToHashSet();
        var turmas = (await cn.QueryAsync<TurmaEscola>(
            "SELECT id AS Id, periodo AS Periodo FROM hprof_kit_escolaturma WHERE id_escola = @e AND ano_letivo = @a",
            new { e = cab.IdEscola, a = cab.AnoReferencia }, tx)).ToDictionary(t => t.Id, t => t.Periodo);
        var aulasPorPeriodo = (await cn.QueryAsync<KitPeriodoDto>(
            "SELECT periodo AS Periodo, quantidade_aulas AS QuantidadeAulas FROM hprof_kit_escolaperiodo WHERE id_escola = @e AND ano_letivo = @a",
            new { e = cab.IdEscola, a = cab.AnoReferencia }, tx)).ToDictionary(p => p.Periodo, p => p.QuantidadeAulas, StringComparer.OrdinalIgnoreCase);
        // NAO valida aqui se a materia existe em Matéria x Aulas por Ano: isso e regra de negocio pra
        // poder MANDAR pro Cadastro de Professor, nao pra poder SALVAR o rascunho aqui no Kit Alegria.
        // O rascunho (essa funcao roda no autosave) tem que aceitar o que o professor digitou, mesmo que
        // a combinacao modalidade/materia/periodo ainda nao bata com nada - senao ele perde o que preencheu
        // so por causa de um card incompleto. Essa checagem cruzada agora fica soh no IntegrarAsync
        // (clique em "Cadastrar professor"), reportada por item, sem jogar fora os outros cards.

        var n = 0;
        foreach (var a in lista)
        {
            n++;
            var nome = $"Opção de Horário {n}";
            if (a.IdDisciplina is not null && !disciplinas.Contains(a.IdDisciplina.Value)) throw new KitRegraException($"{nome}: disciplina inválida.");
            if (a.NumeroAulas is < 0 or > 60) throw new KitRegraException($"{nome}: número de aulas inválido.");
            foreach (var t in a.Turmas)
            {
                if (!turmas.TryGetValue(t, out var per)) throw new KitRegraException($"{nome}: turma inválida para {cab.AnoReferencia}.");
                if (a.Periodo is not null && !string.Equals(per, a.Periodo, StringComparison.OrdinalIgnoreCase))
                    throw new KitRegraException($"{nome}: a turma escolhida não é do período {a.Periodo}.");
            }
            if (a.Opcao1.Count > 2) throw new KitRegraException($"{nome}: na Opção 1 são no máximo 2 horários.");
            if (a.Opcao2.Count > 2) throw new KitRegraException($"{nome}: na Opção 2 são no máximo 2 horários.");
            // Pode repetir uma celula (mesmo dia/aula) entre Opcao 1 e Opcao 2 - so nao pode as duas opcoes
            // ficarem EXATAMENTE iguais (mesmo conjunto inteiro de dia/aula, em qualquer ordem). Excecao:
            // se alguma celula for AC (Acumulo de Cargo) ou BL (Bloqueio), o horario e um compromisso fixo
            // do professor em outro lugar - ele tem prioridade sobre esse horario independente da opcao,
            // entao e esperado (e permitido) que Opcao 1 e Opcao 2 fiquem identicas nesse caso.
            var temAcumuloOuBloqueio = a.Opcao1.Concat(a.Opcao2)
                .Any(c => c.Tipo is not null && (c.Tipo.Equals("AC", StringComparison.OrdinalIgnoreCase) || c.Tipo.Equals("BL", StringComparison.OrdinalIgnoreCase)));
            if (!temAcumuloOuBloqueio && a.Opcao1.Count > 0 && a.Opcao1.Count == a.Opcao2.Count)
            {
                var conjunto1 = a.Opcao1.Select(c => (c.Dia, c.Aula)).ToHashSet();
                var conjunto2 = a.Opcao2.Select(c => (c.Dia, c.Aula)).ToHashSet();
                if (conjunto1.SetEquals(conjunto2))
                    throw new KitRegraException($"{nome}: a Opção 2 não pode ficar exatamente igual à Opção 1.");
            }
            if (a.Opcao1.Concat(a.Opcao2).Any(c => c.Tipo is not null && !TiposValidos.Contains(c.Tipo)))
                throw new KitRegraException($"{nome}: tipo de célula inválido (use HL, HA, ATPC, BL ou AC).");
            var maxAula = a.Periodo is not null && aulasPorPeriodo.TryGetValue(a.Periodo, out var q) ? q : 15;
            if (a.Opcao1.Concat(a.Opcao2).Any(c => c.Dia is < 1 or > 5 || c.Aula < 1 || c.Aula > maxAula))
                throw new KitRegraException($"{nome}: horário fora da grade.");
        }
    }

    private static async Task GravarTurmasAsync(IDbConnection cn, IDbTransaction tx, int idEscola, KitAtribuicaoDto a, string usuario)
    {
        foreach (var t in a.Turmas)
            await cn.ExecuteAsync(
                """
                INSERT INTO hprof_kit_atribuicaoturma (id_escola, id_atribuicao, id_turma, criado_por) VALUES (@e, @a, @t, @u)
                ON DUPLICATE KEY UPDATE ativo = 1, atualizado_por = @u
                """, new { e = idEscola, a = a.Id, t, u = usuario }, tx);
        await cn.ExecuteAsync(
            a.Turmas.Count == 0
                ? "UPDATE hprof_kit_atribuicaoturma SET ativo = 0, atualizado_por = @u WHERE id_atribuicao = @a AND ativo = 1"
                : "UPDATE hprof_kit_atribuicaoturma SET ativo = 0, atualizado_por = @u WHERE id_atribuicao = @a AND ativo = 1 AND id_turma NOT IN @ids",
            new { a = a.Id, ids = a.Turmas, u = usuario }, tx);
    }

    private static async Task GravarOpcoesAsync(IDbConnection cn, IDbTransaction tx, int idEscola, KitAtribuicaoDto a, string usuario)
    {
        var desejadas = a.Opcao1.Select(c => (Opcao: 1, c.Dia, c.Aula, c.Tipo))
            .Concat(a.Opcao2.Select(c => (Opcao: 2, c.Dia, c.Aula, c.Tipo)))
            .ToDictionary(d => (d.Opcao, d.Dia, d.Aula), d => d.Tipo);
        var atuais = (await cn.QueryAsync<CelulaLinha>(
            "SELECT id AS Id, id_atribuicao AS IdAtribuicao, opcao AS Opcao, dia AS Dia, aula AS Aula, tipo AS Tipo FROM hprof_kit_opcaohorario WHERE id_atribuicao = @a AND ativo = 1",
            new { a = a.Id }, tx)).ToList();

        var sair = atuais.Where(c => !desejadas.ContainsKey((c.Opcao, c.Dia, c.Aula))).Select(c => c.Id).ToList();
        if (sair.Count > 0)
            await cn.ExecuteAsync("UPDATE hprof_kit_opcaohorario SET ativo = 0, atualizado_por = @u WHERE id IN @ids", new { ids = sair, u = usuario }, tx);

        foreach (var c in atuais.Where(c => desejadas.TryGetValue((c.Opcao, c.Dia, c.Aula), out var tipoDesejado) && !string.Equals(tipoDesejado, c.Tipo, StringComparison.Ordinal)))
            await cn.ExecuteAsync("UPDATE hprof_kit_opcaohorario SET tipo = @t, atualizado_por = @u WHERE id = @id",
                new { t = desejadas[(c.Opcao, c.Dia, c.Aula)], u = usuario, id = c.Id }, tx);

        foreach (var d in desejadas.Where(d => !atuais.Any(c => c.Opcao == d.Key.Opcao && c.Dia == d.Key.Dia && c.Aula == d.Key.Aula)))
            await cn.ExecuteAsync(
                """
                INSERT INTO hprof_kit_opcaohorario (id_escola, id_atribuicao, opcao, dia, aula, tipo, criado_por) VALUES (@e, @a, @o, @d, @au, @t, @u)
                ON DUPLICATE KEY UPDATE ativo = 1, tipo = @t, atualizado_por = @u
                """, new { e = idEscola, a = a.Id, o = d.Key.Opcao, d = d.Key.Dia, au = d.Key.Aula, t = d.Value, u = usuario }, tx);
    }

    private sealed class AnoLinha
    {
        public long Id { get; set; }
        public int Ano { get; set; }
    }

    private sealed class ContaLinha
    {
        public string Nome { get; set; } = "";
        public string Rg { get; set; } = "";
        public string Email { get; set; } = "";
        public string Rf { get; set; } = "";
    }

    private sealed class TurmaLinha
    {
        public long IdAtribuicao { get; set; }
        public long IdTurma { get; set; }
    }

    private sealed class CelulaLinha
    {
        public long Id { get; set; }
        public long IdAtribuicao { get; set; }
        public int Opcao { get; set; }
        public int Dia { get; set; }
        public int Aula { get; set; }
        public string? Tipo { get; set; }
    }

    private sealed class TurmaEscola
    {
        public long Id { get; set; }
        public string Periodo { get; set; } = "";
    }
}
