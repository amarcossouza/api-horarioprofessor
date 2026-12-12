using System.Data;
using API_HorarioProfessor.Kit.Contratos;
using Dapper;

namespace API_HorarioProfessor.Kit.Servicos;

public interface IKitEscolaService
{
    Task<KitCabecalhoDto> ObterCabecalhoAsync(int idEscola);
    Task<KitCabecalhoDto> SalvarCabecalhoAsync(int idEscola, KitCabecalhoDto dto, string usuario);
    Task<List<KitPeriodoDto>> ListarPeriodosAsync(int idEscola, int ano, bool somenteAtivos);
    Task<List<KitPeriodoDto>> SalvarPeriodosAsync(int idEscola, KitPeriodosPedido p);
    Task<List<KitTurmaDto>> ListarTurmasAsync(int idEscola, int ano);
    Task<List<KitTurmaDto>> AdicionarTurmasAsync(int idEscola, KitTurmasPedido p);
    Task DesativarTurmaAsync(int idEscola, long idTurma, string usuario);
    Task<int> ImportarAnoAnteriorAsync(int idEscola, KitImportarAnoPedido p);
    Task<List<KitDisciplinaDto>> ListarDisciplinasAsync(int idEscola);
    Task<List<KitDisciplinaDto>> SalvarDisciplinaAsync(int idEscola, KitDisciplinaPedido p);
    Task DesativarDisciplinaAsync(int idEscola, long idDisciplina, string usuario);
    Task<List<KitProfessorEscolaDto>> ListarProfessoresAsync(int idEscola, int ano);
    Task<KitApoioDto> ApoioAsync(IDbConnection cn, int idEscola, int ano);

    /// <summary>
    /// Traz pro Kit Alegria (hprof_kit_escolaperiodo/hprof_kit_escolaturma) o que já está
    /// cadastrado no sistema principal (hprof_escolas e hprof_turmapadraoescola), pra não
    /// precisar cadastrar turma/período duas vezes. Não apaga nada que o Kit já tinha.
    /// </summary>
    Task SincronizarComSistemaPrincipalAsync(IDbConnection cn, IDbTransaction? tx, int idEscola, int ano);
}

/// <summary>Configuração do Kit feita pela escola: cabeçalho, períodos, turmas e disciplinas do ano; lista de professores.</summary>
public sealed class KitEscolaService : IKitEscolaService
{
    private readonly KitConexao _conexao;
    private static readonly string[] PeriodosValidos = { "Manha", "Tarde", "Noite", "Integral" };

    public KitEscolaService(KitConexao conexao) => _conexao = conexao;

    // ------------------------------ cabeçalho ------------------------------

    public async Task<KitCabecalhoDto> ObterCabecalhoAsync(int idEscola)
    {
        await using var cn = await _conexao.AbrirAsync();
        return await CabecalhoAsync(cn, idEscola, comBrasao: true);
    }

    private static async Task<KitCabecalhoDto> CabecalhoAsync(IDbConnection cn, int idEscola, bool comBrasao)
    {
        var linha = await cn.QuerySingleOrDefaultAsync<CabecalhoLinha>(
            """
            SELECT prefeitura AS Prefeitura, secretaria AS Secretaria, diretoria_regional AS DiretoriaRegional,
                   nome_unidade AS NomeUnidade, brasao AS Brasao, brasao_tipo AS BrasaoTipo
              FROM hprof_kit_escolacabecalho WHERE id_escola = @e
            """, new { e = idEscola });
        var nomeEscola = await cn.ExecuteScalarAsync<string?>("SELECT Nome FROM hprof_escolas WHERE EscolaId = @e", new { e = idEscola });
        return new KitCabecalhoDto
        {
            IdEscola = idEscola,
            Prefeitura = linha?.Prefeitura ?? "PREFEITURA DO MUNICÍPIO DE SÃO PAULO",
            Secretaria = linha?.Secretaria ?? "SECRETARIA MUNICIPAL DE EDUCAÇÃO",
            DiretoriaRegional = linha?.DiretoriaRegional ?? "",
            NomeUnidade = linha?.NomeUnidade ?? (nomeEscola ?? "").Trim(),
            BrasaoBase64 = comBrasao && linha?.Brasao is { Length: > 0 } b ? Convert.ToBase64String(b) : null,
            BrasaoTipo = linha?.BrasaoTipo
        };
    }

    public async Task<KitCabecalhoDto> SalvarCabecalhoAsync(int idEscola, KitCabecalhoDto dto, string usuario)
    {
        await using var cn = await _conexao.AbrirAsync();
        byte[]? brasao = null;
        var mudarBrasao = dto.BrasaoBase64 is not null;
        if (!string.IsNullOrEmpty(dto.BrasaoBase64))
        {
            try { brasao = Convert.FromBase64String(dto.BrasaoBase64); }
            catch (FormatException) { throw new KitRegraException("Imagem do brasão inválida."); }
            if (brasao.Length > 2_000_000) throw new KitRegraException("A imagem do brasão pode ter no máximo 2 MB.");
        }
        await cn.ExecuteAsync(
            $"""
            INSERT INTO hprof_kit_escolacabecalho (id_escola, prefeitura, secretaria, diretoria_regional, nome_unidade, brasao, brasao_tipo, criado_por)
            VALUES (@e, @pre, @sec, @dre, @uni, @bra, @tipo, @u)
            ON DUPLICATE KEY UPDATE prefeitura = VALUES(prefeitura), secretaria = VALUES(secretaria),
                   diretoria_regional = VALUES(diretoria_regional), nome_unidade = VALUES(nome_unidade),
                   {(mudarBrasao ? "brasao = VALUES(brasao), brasao_tipo = VALUES(brasao_tipo)," : "")}
                   atualizado_por = @u
            """,
            new
            {
                e = idEscola,
                pre = KitTabelas.Cortar(dto.Prefeitura?.Trim(), 200), sec = KitTabelas.Cortar(dto.Secretaria?.Trim(), 200),
                dre = KitTabelas.Cortar(dto.DiretoriaRegional?.Trim(), 200), uni = KitTabelas.Cortar(dto.NomeUnidade?.Trim(), 200),
                bra = brasao, tipo = brasao is null ? null : KitTabelas.Cortar(dto.BrasaoTipo, 50) ?? "image/png",
                u = KitTabelas.Cortar(usuario, 100)
            });
        return await CabecalhoAsync(cn, idEscola, comBrasao: true);
    }

    // ------------------------------ períodos ------------------------------

    public async Task<List<KitPeriodoDto>> ListarPeriodosAsync(int idEscola, int ano, bool somenteAtivos)
    {
        await using var cn = await _conexao.AbrirAsync();
        return await PeriodosAsync(cn, idEscola, ano, somenteAtivos);
    }

    private static async Task<List<KitPeriodoDto>> PeriodosAsync(IDbConnection cn, int idEscola, int ano, bool somenteAtivos) =>
        (await cn.QueryAsync<KitPeriodoDto>(
            $"""
            SELECT periodo AS Periodo, quantidade_aulas AS QuantidadeAulas, ativo AS Ativo
              FROM hprof_kit_escolaperiodo
             WHERE id_escola = @e AND ano_letivo = @a {(somenteAtivos ? "AND ativo = 1" : "")}
             ORDER BY FIELD(periodo, 'Manha', 'Tarde', 'Noite', 'Integral')
            """, new { e = idEscola, a = ano })).ToList();

    public async Task<List<KitPeriodoDto>> SalvarPeriodosAsync(int idEscola, KitPeriodosPedido p)
    {
        ValidarAno(p.AnoLetivo);
        await using var cn = await _conexao.AbrirAsync();
        foreach (var per in p.Periodos)
        {
            var periodo = KitUtil.Periodo(per.Periodo);
            if (!PeriodosValidos.Contains(periodo)) throw new KitRegraException($"Período inválido: {per.Periodo}.");
            if (per.QuantidadeAulas is < 1 or > 15) throw new KitRegraException("A quantidade de aulas por dia deve ficar entre 1 e 15.");
            await cn.ExecuteAsync(
                """
                INSERT INTO hprof_kit_escolaperiodo (id_escola, ano_letivo, periodo, quantidade_aulas, ativo, criado_por)
                VALUES (@e, @a, @p, @q, @at, @u)
                ON DUPLICATE KEY UPDATE quantidade_aulas = VALUES(quantidade_aulas), ativo = VALUES(ativo), atualizado_por = @u
                """, new { e = idEscola, a = p.AnoLetivo, p = periodo, q = per.QuantidadeAulas, at = per.Ativo, u = KitTabelas.Cortar(p.Usuario ?? "escola", 100) });
        }
        return await PeriodosAsync(cn, idEscola, p.AnoLetivo, false);
    }

    // ------------------------------ turmas ------------------------------

    public async Task<List<KitTurmaDto>> ListarTurmasAsync(int idEscola, int ano)
    {
        await using var cn = await _conexao.AbrirAsync();
        return await TurmasAsync(cn, idEscola, ano);
    }

    private static async Task<List<KitTurmaDto>> TurmasAsync(IDbConnection cn, int idEscola, int ano) =>
        (await cn.QueryAsync<KitTurmaDto>(
            """
            SELECT id AS Id, ano_letivo AS AnoLetivo, periodo AS Periodo, codigo AS Codigo, ordem AS Ordem,
                   integral AS Integral
              FROM hprof_kit_escolaturma
             WHERE id_escola = @e AND ano_letivo = @a AND ativo = 1
             ORDER BY FIELD(periodo, 'Manha', 'Tarde', 'Noite', 'Integral'), ordem, codigo
            """, new { e = idEscola, a = ano })).ToList();

    public async Task<List<KitTurmaDto>> AdicionarTurmasAsync(int idEscola, KitTurmasPedido p)
    {
        ValidarAno(p.AnoLetivo);
        var periodo = KitUtil.Periodo(p.Periodo);
        if (!PeriodosValidos.Contains(periodo)) throw new KitRegraException("Escolha o período das turmas.");
        var codigos = (p.Codigos ?? "")
            .Split(new[] { ',', ';', ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(c => c.Trim().ToUpperInvariant())
            .Where(c => c.Length > 0)
            .Distinct()
            .ToList();
        if (codigos.Count == 0) throw new KitRegraException("Informe as turmas, por exemplo: 6A, 6B, 6C.");
        var longa = codigos.FirstOrDefault(c => c.Length > 20);
        if (longa is not null) throw new KitRegraException($"Turma com nome longo demais: {longa}.");
        await using var cn = await _conexao.AbrirAsync();
        var ordem = await cn.ExecuteScalarAsync<int>(
            "SELECT COALESCE(MAX(ordem), 0) FROM hprof_kit_escolaturma WHERE id_escola = @e AND ano_letivo = @a", new { e = idEscola, a = p.AnoLetivo });
        foreach (var codigo in codigos)
        {
            ordem++;
            await cn.ExecuteAsync(
                """
                INSERT INTO hprof_kit_escolaturma (id_escola, ano_letivo, periodo, codigo, ordem, criado_por)
                VALUES (@e, @a, @p, @c, @o, @u)
                ON DUPLICATE KEY UPDATE ativo = 1, atualizado_por = @u
                """, new { e = idEscola, a = p.AnoLetivo, p = periodo, c = codigo, o = ordem, u = KitTabelas.Cortar(p.Usuario ?? "escola", 100) });
        }
        // o período passa a existir no ano (com 6 aulas, se ainda não foi configurado)
        await cn.ExecuteAsync(
            """
            INSERT INTO hprof_kit_escolaperiodo (id_escola, ano_letivo, periodo, quantidade_aulas, criado_por)
            VALUES (@e, @a, @p, 6, @u)
            ON DUPLICATE KEY UPDATE ativo = 1
            """, new { e = idEscola, a = p.AnoLetivo, p = periodo, u = KitTabelas.Cortar(p.Usuario ?? "escola", 100) });
        return await TurmasAsync(cn, idEscola, p.AnoLetivo);
    }

    public async Task DesativarTurmaAsync(int idEscola, long idTurma, string usuario)
    {
        await using var cn = await _conexao.AbrirAsync();
        await cn.ExecuteAsync("UPDATE hprof_kit_escolaturma SET ativo = 0, atualizado_por = @u WHERE id = @id AND id_escola = @e",
            new { id = idTurma, e = idEscola, u = KitTabelas.Cortar(usuario, 100) });
    }

    /// <summary>Copia períodos e turmas do último ano cadastrado para o ano informado (o que já existe fica como está).</summary>
    public async Task<int> ImportarAnoAnteriorAsync(int idEscola, KitImportarAnoPedido p)
    {
        ValidarAno(p.AnoLetivo);
        await using var cn = await _conexao.AbrirAsync();
        var anterior = await cn.ExecuteScalarAsync<int?>(
            "SELECT MAX(ano_letivo) FROM hprof_kit_escolaturma WHERE id_escola = @e AND ano_letivo < @a AND ativo = 1",
            new { e = idEscola, a = p.AnoLetivo });
        if (anterior is null) throw new KitRegraException("Não há turmas de anos anteriores para importar.");
        var u = KitTabelas.Cortar(p.Usuario ?? "escola", 100);
        await cn.ExecuteAsync(
            """
            INSERT IGNORE INTO hprof_kit_escolaperiodo (id_escola, ano_letivo, periodo, quantidade_aulas, criado_por)
            SELECT id_escola, @a, periodo, quantidade_aulas, @u FROM hprof_kit_escolaperiodo
             WHERE id_escola = @e AND ano_letivo = @ant AND ativo = 1
            """, new { e = idEscola, a = p.AnoLetivo, ant = anterior, u });
        return await cn.ExecuteAsync(
            """
            INSERT IGNORE INTO hprof_kit_escolaturma (id_escola, ano_letivo, periodo, codigo, ordem, criado_por)
            SELECT id_escola, @a, periodo, codigo, ordem, @u FROM hprof_kit_escolaturma
             WHERE id_escola = @e AND ano_letivo = @ant AND ativo = 1
            """, new { e = idEscola, a = p.AnoLetivo, ant = anterior, u });
    }

    // ------------------------------ disciplinas ------------------------------

    public async Task<List<KitDisciplinaDto>> ListarDisciplinasAsync(int idEscola)
    {
        await using var cn = await _conexao.AbrirAsync();
        return await DisciplinasAsync(cn, idEscola);
    }

    private static async Task<List<KitDisciplinaDto>> DisciplinasAsync(IDbConnection cn, int idEscola) =>
        (await cn.QueryAsync<KitDisciplinaDto>(
            "SELECT id AS Id, nome AS Nome, sigla AS Sigla, ordem AS Ordem FROM hprof_kit_escoladisciplina WHERE id_escola = @e AND ativo = 1 ORDER BY nome",
            new { e = idEscola })).ToList();

    /// <summary>
    /// Matérias de hprof_materiaaulasporano do ano, pra filtrar no cliente por modalidade+período (igual Turmas/Período).
    /// DISTINCT porque a mesma Sigla+Modalidade+Periodo se repete uma vez por série/TodosOsAnos (ex.: ART pra 6A, 6B, 6C...);
    /// pro combo de Matéria do professor isso é uma matéria só, igual a tela clássica de Cadastro de Professor já resolve
    /// (CadastroProfessorController.GetMaterias faz esse mesmo .Distinct() depois de buscar).
    /// </summary>
    private static async Task<List<KitMateriaDto>> MateriasAsync(IDbConnection cn, int idEscola, int ano) =>
        (await cn.QueryAsync<KitMateriaDto>(
            """
            SELECT DISTINCT ModalidadeEscolar AS Modalidade, Periodo AS Periodo, Sigla AS Sigla, Descricao AS Descricao
              FROM hprof_materiaaulasporano
             WHERE EscolaId = @e AND AnoLetivo = @a
             ORDER BY Descricao
            """, new { e = idEscola, a = ano })).ToList();

    public async Task<List<KitDisciplinaDto>> SalvarDisciplinaAsync(int idEscola, KitDisciplinaPedido p)
    {
        var nome = (p.Nome ?? "").Trim();
        var sigla = (p.Sigla ?? "").Trim().ToUpperInvariant();
        if (nome.Length == 0 || sigla.Length == 0) throw new KitRegraException("Informe o nome e a sigla da disciplina.");
        if (sigla.Length > 10 || sigla.Any(c => !char.IsLetterOrDigit(c))) throw new KitRegraException("A sigla deve ter até 10 letras ou números, sem espaço (ex.: HIS).");
        await using var cn = await _conexao.AbrirAsync();
        await cn.ExecuteAsync(
            """
            INSERT INTO hprof_kit_escoladisciplina (id_escola, nome, sigla, criado_por) VALUES (@e, @n, @s, @u)
            ON DUPLICATE KEY UPDATE nome = VALUES(nome), ativo = 1, atualizado_por = @u
            """, new { e = idEscola, n = KitTabelas.Cortar(nome, 100), s = sigla, u = KitTabelas.Cortar(p.Usuario ?? "escola", 100) });
        return await DisciplinasAsync(cn, idEscola);
    }

    public async Task DesativarDisciplinaAsync(int idEscola, long idDisciplina, string usuario)
    {
        await using var cn = await _conexao.AbrirAsync();
        await cn.ExecuteAsync("UPDATE hprof_kit_escoladisciplina SET ativo = 0, atualizado_por = @u WHERE id = @id AND id_escola = @e",
            new { id = idDisciplina, e = idEscola, u = KitTabelas.Cortar(usuario, 100) });
    }

    // ------------------------------ professores ------------------------------

    public async Task<List<KitProfessorEscolaDto>> ListarProfessoresAsync(int idEscola, int ano)
    {
        await using var cn = await _conexao.AbrirAsync();
        return (await cn.QueryAsync<KitProfessorEscolaDto>(
            """
            SELECT c.id AS IdConta, c.nome AS Nome, c.rf AS Rf, c.email AS Email, c.ativo AS Ativo, c.ultimo_acesso_em AS UltimoAcessoEm,
                   ca.id AS IdCadastro, ca.situacao AS Situacao, ca.ultimo_salvamento_em AS UltimoSalvamentoEm,
                   ca.documentos_gerados_em AS DocumentosGeradosEm
              FROM hprof_kit_professorescola pe
              JOIN hprof_kit_professorconta c ON c.id = pe.id_conta
              LEFT JOIN hprof_kit_cadastroanual ca ON ca.id_conta = c.id AND ca.id_escola = pe.id_escola AND ca.ano_referencia = @a
             WHERE pe.id_escola = @e AND pe.ativo = 1
             ORDER BY c.nome
            """, new { e = idEscola, a = ano })).ToList();
    }

    // ------------------------------ apoio do formulário ------------------------------

    public async Task<KitApoioDto> ApoioAsync(IDbConnection cn, int idEscola, int ano)
    {
        await SincronizarComSistemaPrincipalAsync(cn, null, idEscola, ano);
        var escola = await cn.QuerySingleOrDefaultAsync<KitEscolaResumoDto>(
            "SELECT EscolaId AS IdEscola, Nome, Endereco, Bairro, Municipio, Estado FROM hprof_escolas WHERE EscolaId = @e",
            new { e = idEscola }) ?? new KitEscolaResumoDto { IdEscola = idEscola };
        return new KitApoioDto
        {
            Escola = escola,
            Cabecalho = await CabecalhoAsync(cn, idEscola, comBrasao: true),
            Periodos = await PeriodosAsync(cn, idEscola, ano, true),
            Turmas = await TurmasAsync(cn, idEscola, ano),
            Disciplinas = await DisciplinasAsync(cn, idEscola),
            Materias = await MateriasAsync(cn, idEscola, ano)
        };
    }

    /// <summary>
    /// Sincroniza período (quantidade de aulas) e turmas do sistema principal (hprof_escolas e
    /// hprof_turmapadraoescola, a mesma tela "Cadastrar Turmas") pras tabelas do Kit Alegria.
    /// Igual ao que o diretor faria manualmente em "Períodos"/"Turmas" do Kit - só que automático,
    /// pra não ter dois cadastros de turma pra manter. Nada é desativado por aqui; se uma turma
    /// sair do sistema principal, ela só deixa de ser sincronizada, continua existindo no Kit.
    /// </summary>
    public async Task SincronizarComSistemaPrincipalAsync(IDbConnection cn, IDbTransaction? tx, int idEscola, int ano)
    {
        const string usuario = "sincronizacao-automatica";

        // ---- período: quantidade de aulas de hprof_escolas (Manha/Tarde/Noite) ----
        var escolaHorarios = await cn.QuerySingleOrDefaultAsync<EscolaHorariosLinha>(
            "SELECT QuantidadeHorariosManha, QuantidadeHorariosTarde, QuantidadeHorariosNoite FROM hprof_escolas WHERE EscolaId = @e",
            new { e = idEscola }, tx);
        if (escolaHorarios is not null)
        {
            var periodosComAulas = new (string Periodo, int? Qtd)[]
            {
                ("Manha", escolaHorarios.QuantidadeHorariosManha),
                ("Tarde", escolaHorarios.QuantidadeHorariosTarde),
                ("Noite", escolaHorarios.QuantidadeHorariosNoite)
            };
            foreach (var (periodo, qtd) in periodosComAulas)
            {
                if (qtd is null or <= 0) continue;
                await cn.ExecuteAsync(
                    """
                    INSERT INTO hprof_kit_escolaperiodo (id_escola, ano_letivo, periodo, quantidade_aulas, criado_por)
                    VALUES (@e, @a, @p, @q, @u)
                    ON DUPLICATE KEY UPDATE quantidade_aulas = VALUES(quantidade_aulas), ativo = 1
                    """, new { e = idEscola, a = ano, p = periodo, q = qtd, u = usuario }, tx);
            }
        }

        // ---- turmas: hprof_turmapadraoescola (a mesma tela "Cadastrar Turmas") ----
        var turmasSistema = (await cn.QueryAsync<TurmaSistemaLinha>(
            "SELECT Periodo, Turmas AS Codigo, Integral FROM hprof_turmapadraoescola WHERE IdEscola = @e AND AnoLetivo = @a",
            new { e = idEscola, a = ano }, tx)).ToList();
        if (turmasSistema.Count == 0) return;
        var ordem = await cn.ExecuteScalarAsync<int>(
            "SELECT COALESCE(MAX(ordem), 0) FROM hprof_kit_escolaturma WHERE id_escola = @e AND ano_letivo = @a", new { e = idEscola, a = ano }, tx);
        foreach (var t in turmasSistema)
        {
            var periodo = KitUtil.Periodo(t.Periodo);
            var codigo = (t.Codigo ?? "").Trim().ToUpperInvariant();
            if (codigo.Length == 0) continue;
            var jaExiste = await cn.ExecuteScalarAsync<long?>(
                "SELECT id FROM hprof_kit_escolaturma WHERE id_escola = @e AND ano_letivo = @a AND periodo = @p AND codigo = @c",
                new { e = idEscola, a = ano, p = periodo, c = codigo }, tx);
            if (jaExiste is not null)
            {
                // Atualiza também o Integral/Regular aqui - se o diretor corrigir lá no sistema
                // principal, o espelho do Kit acompanha na próxima sincronização.
                await cn.ExecuteAsync(
                    "UPDATE hprof_kit_escolaturma SET ativo = 1, integral = @i WHERE id = @id",
                    new { id = jaExiste.Value, i = t.Integral }, tx);
                continue;
            }
            ordem++;
            await cn.ExecuteAsync(
                """
                INSERT INTO hprof_kit_escolaturma (id_escola, ano_letivo, periodo, codigo, ordem, integral, criado_por)
                VALUES (@e, @a, @p, @c, @o, @i, @u)
                """, new { e = idEscola, a = ano, p = periodo, c = codigo, o = ordem, i = t.Integral, u = usuario }, tx);
        }
    }

    private sealed class EscolaHorariosLinha
    {
        public int? QuantidadeHorariosManha { get; set; }
        public int? QuantidadeHorariosTarde { get; set; }
        public int? QuantidadeHorariosNoite { get; set; }
    }

    private sealed class TurmaSistemaLinha
    {
        public string Periodo { get; set; } = "";
        public string Codigo { get; set; } = "";
        public bool Integral { get; set; }
    }

    private static void ValidarAno(int ano)
    {
        if (ano is < 2000 or > 2100) throw new KitRegraException("Ano letivo inválido.");
    }

    private sealed class CabecalhoLinha
    {
        public string? Prefeitura { get; set; }
        public string? Secretaria { get; set; }
        public string? DiretoriaRegional { get; set; }
        public string? NomeUnidade { get; set; }
        public byte[]? Brasao { get; set; }
        public string? BrasaoTipo { get; set; }
    }
}
