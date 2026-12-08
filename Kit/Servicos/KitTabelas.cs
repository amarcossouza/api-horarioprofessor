using System.Data;
using System.Reflection;
using System.Text.Json;
using Dapper;
using MySqlConnector;

namespace API_HorarioProfessor.Kit.Servicos;

/// <summary>
/// Leitura e gravação genéricas das tabelas do cadastro anual (uma linha por cadastro ou listas),
/// a partir das propriedades dos DTOs (PascalCase → snake_case). Textos vazios viram NULL e
/// textos longos são cortados no tamanho real da coluna (lido do information_schema).
/// </summary>
public static class KitTabelas
{
    private static readonly SemaphoreSlim Trava = new(1, 1);
    private static Dictionary<string, Dictionary<string, int>>? _tamanhos;
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static async Task<Dictionary<string, int>> TamanhosAsync(IDbConnection cn, IDbTransaction? tx, string tabela)
    {
        if (_tamanhos is null)
        {
            await Trava.WaitAsync();
            try
            {
                if (_tamanhos is null)
                {
                    var linhas = await cn.QueryAsync<ColunaTamanho>(
                        """
                        SELECT TABLE_NAME AS Tabela, COLUMN_NAME AS Coluna, CAST(CHARACTER_MAXIMUM_LENGTH AS SIGNED) AS Tamanho
                          FROM information_schema.COLUMNS
                         WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME LIKE 'hprof\_kit\_%'
                        """, transaction: tx);
                    var mapa = new Dictionary<string, Dictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
                    foreach (var l in linhas)
                    {
                        if (!mapa.TryGetValue(l.Tabela, out var cols)) mapa[l.Tabela] = cols = new(StringComparer.OrdinalIgnoreCase);
                        if (l.Tamanho is > 0 and < int.MaxValue) cols[l.Coluna] = (int)l.Tamanho.Value;
                    }
                    _tamanhos = mapa;
                }
            }
            finally
            {
                Trava.Release();
            }
        }
        return _tamanhos.TryGetValue(tabela, out var t) ? t : new Dictionary<string, int>();
    }

    private sealed class ColunaTamanho
    {
        public string Tabela { get; set; } = "";
        public string Coluna { get; set; } = "";
        public long? Tamanho { get; set; }
    }

    private static object? Limpar(object? valor, string coluna, Dictionary<string, int> tamanhos)
    {
        if (valor is not string s) return valor;
        s = s.Trim();
        if (s.Length == 0) return null;
        return tamanhos.TryGetValue(coluna, out var max) && s.Length > max ? s[..max] : s;
    }

    private static string Select(Type tipo, bool comId)
    {
        var cols = KitUtil.Colunas(tipo).Select(p => $"{KitUtil.Snake(p.Name)} AS {p.Name}");
        return string.Join(", ", comId ? cols.Prepend("id AS Id") : cols);
    }

    private static async Task<DynamicParameters> ParametrosAsync(IDbConnection cn, IDbTransaction? tx, string tabela, object dto, PropertyInfo[] props)
    {
        var tamanhos = await TamanhosAsync(cn, tx, tabela);
        var p = new DynamicParameters();
        foreach (var prop in props) p.Add(prop.Name, Limpar(prop.GetValue(dto), KitUtil.Snake(prop.Name), tamanhos));
        return p;
    }

    // ------------------------------ uma linha por cadastro ------------------------------

    public static async Task<T> LerUmAsync<T>(IDbConnection cn, IDbTransaction? tx, string tabela, long idCadastro) where T : new() =>
        await cn.QuerySingleOrDefaultAsync<T>($"SELECT {Select(typeof(T), false)} FROM {tabela} WHERE id_cadastro = @c", new { c = idCadastro }, tx) ?? new T();

    public static async Task GravarUmAsync(IDbConnection cn, IDbTransaction tx, string tabela, int idEscola, long idCadastro, object dto, string usuario)
    {
        var props = KitUtil.Colunas(dto.GetType());
        var p = await ParametrosAsync(cn, tx, tabela, dto, props);
        p.Add("e", idEscola); p.Add("c", idCadastro); p.Add("u", usuario);
        var id = await cn.ExecuteScalarAsync<long?>($"SELECT id FROM {tabela} WHERE id_cadastro = @c", new { c = idCadastro }, tx);
        if (id is null)
        {
            var cols = string.Join(", ", props.Select(x => KitUtil.Snake(x.Name)));
            var vals = string.Join(", ", props.Select(x => "@" + x.Name));
            await cn.ExecuteAsync($"INSERT INTO {tabela} (id_escola, id_cadastro, criado_por, {cols}) VALUES (@e, @c, @u, {vals})", p, tx);
        }
        else
        {
            p.Add("id", id.Value);
            var sets = string.Join(", ", props.Select(x => $"{KitUtil.Snake(x.Name)} = @{x.Name}"));
            await cn.ExecuteAsync($"UPDATE {tabela} SET {sets}, atualizado_por = @u WHERE id = @id", p, tx);
        }
    }

    // ------------------------------ listas (beneficiários, bens, sindicatos, atribuições) ------------------------------

    public static async Task<List<T>> LerListaAsync<T>(IDbConnection cn, IDbTransaction? tx, string tabela, long idCadastro) =>
        (await cn.QueryAsync<T>($"SELECT {Select(typeof(T), true)} FROM {tabela} WHERE id_cadastro = @c AND ativo = 1 ORDER BY ordem, id",
            new { c = idCadastro }, tx)).ToList();

    /// <summary>
    /// Sincroniza a lista: item com Id existente é atualizado, item novo é inserido e o que saiu da lista
    /// fica com ativo = 0 (nada é apagado). Devolve os ids na mesma ordem dos itens.
    /// </summary>
    public static async Task<List<long>> SincronizarListaAsync<T>(IDbConnection cn, IDbTransaction tx, string tabela,
        int idEscola, long idCadastro, IReadOnlyList<T> itens, string usuario) where T : notnull
    {
        var propId = typeof(T).GetProperty("Id") ?? throw new InvalidOperationException($"{typeof(T).Name} sem Id.");
        var props = KitUtil.Colunas(typeof(T));
        var existentes = (await cn.QueryAsync<long>($"SELECT id FROM {tabela} WHERE id_cadastro = @c AND ativo = 1", new { c = idCadastro }, tx)).ToHashSet();
        var ids = new List<long>();
        for (var i = 0; i < itens.Count; i++)
        {
            var item = itens[i];
            var p = await ParametrosAsync(cn, tx, tabela, item, props);
            p.Add("e", idEscola); p.Add("c", idCadastro); p.Add("u", usuario); p.Add("ordem", i + 1);
            var id = Convert.ToInt64(propId.GetValue(item) ?? 0L);
            if (id > 0 && existentes.Contains(id))
            {
                p.Add("id", id);
                var sets = string.Join(", ", props.Select(x => $"{KitUtil.Snake(x.Name)} = @{x.Name}"));
                await cn.ExecuteAsync($"UPDATE {tabela} SET {sets}, ordem = @ordem, ativo = 1, atualizado_por = @u WHERE id = @id", p, tx);
                existentes.Remove(id);
            }
            else
            {
                var cols = string.Join(", ", props.Select(x => KitUtil.Snake(x.Name)));
                var vals = string.Join(", ", props.Select(x => "@" + x.Name));
                id = await cn.ExecuteScalarAsync<long>(
                    $"INSERT INTO {tabela} (id_escola, id_cadastro, ordem, criado_por, {cols}) VALUES (@e, @c, @ordem, @u, {vals}); SELECT LAST_INSERT_ID();", p, tx);
            }
            ids.Add(id);
        }
        if (existentes.Count > 0)
            await cn.ExecuteAsync($"UPDATE {tabela} SET ativo = 0, atualizado_por = @u WHERE id IN @ids", new { ids = existentes.ToList(), u = usuario }, tx);
        return ids;
    }

    // ------------------------------ cópia de um ano para outro ------------------------------

    public static Task CopiarUmAsync(IDbConnection cn, IDbTransaction tx, string tabela, Type tipo, long origem, long destino, string usuario)
    {
        var cols = string.Join(", ", KitUtil.Colunas(tipo).Select(x => KitUtil.Snake(x.Name)));
        return cn.ExecuteAsync(
            $"INSERT INTO {tabela} (id_escola, id_cadastro, criado_por, {cols}) SELECT id_escola, @d, @u, {cols} FROM {tabela} WHERE id_cadastro = @o",
            new { o = origem, d = destino, u = usuario }, tx);
    }

    public static Task CopiarListaAsync(IDbConnection cn, IDbTransaction tx, string tabela, Type tipo, long origem, long destino, string usuario)
    {
        var cols = string.Join(", ", KitUtil.Colunas(tipo).Select(x => KitUtil.Snake(x.Name)));
        return cn.ExecuteAsync(
            $"INSERT INTO {tabela} (id_escola, id_cadastro, ordem, criado_por, {cols}) SELECT id_escola, @d, ordem, @u, {cols} FROM {tabela} WHERE id_cadastro = @o AND ativo = 1 ORDER BY ordem, id",
            new { o = origem, d = destino, u = usuario }, tx);
    }

    // ------------------------------ histórico e acessos ------------------------------

    public static Task RegistrarAlteracaoAsync(IDbConnection cn, IDbTransaction tx, int idEscola, long idCadastro, string secao,
        string operacao, object? antes, object? depois, string? ip, string usuario) =>
        cn.ExecuteAsync(
            """
            INSERT INTO hprof_kit_alteracao (id_escola, id_cadastro, secao, operacao, valor_antes, valor_depois, ip, alterado_por)
            VALUES (@e, @c, @s, @o, @a, @d, @ip, @u)
            """,
            new
            {
                e = idEscola, c = idCadastro, s = secao, o = operacao,
                a = antes is null ? null : JsonSerializer.Serialize(antes, Json),
                d = depois is null ? null : JsonSerializer.Serialize(depois, Json),
                ip = Cortar(ip, 60), u = Cortar(usuario, 100)
            }, tx);

    public static async Task RegistrarAcessoAsync(MySqlConnection cn, int? idEscola, long? idConta, string? rf, string acao, bool sucesso,
        string? ip, string? navegador, string? detalhe)
    {
        try
        {
            await cn.ExecuteAsync(
                """
                INSERT INTO hprof_kit_acesso (id_escola, id_conta, rf, acao, sucesso, ip, navegador, detalhe)
                VALUES (@e, @c, @rf, @a, @s, @ip, @n, @d)
                """,
                new { e = idEscola, c = idConta, rf = Cortar(rf, 20), a = acao, s = sucesso, ip = Cortar(ip, 60), n = Cortar(navegador, 300), d = Cortar(detalhe, 500) });
        }
        catch
        {
            // o registro de acesso nunca impede o professor de seguir
        }
    }

    /// <summary>Tira espaços das pontas e troca texto vazio por null (no DTO e nas listas dentro dele).</summary>
    public static void LimparTextos(object? obj)
    {
        if (obj is null || obj is string) return;
        if (obj is System.Collections.IEnumerable lista)
        {
            foreach (var item in lista) LimparTextos(item);
            return;
        }
        var tipo = obj.GetType();
        if (tipo.IsPrimitive || tipo.IsEnum || tipo == typeof(DateTime) || tipo == typeof(decimal)) return;
        foreach (var prop in tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(x => x.CanRead && x.CanWrite && x.GetIndexParameters().Length == 0))
        {
            var valor = prop.GetValue(obj);
            if (prop.PropertyType == typeof(string))
            {
                var t = (valor as string)?.Trim();
                prop.SetValue(obj, string.IsNullOrEmpty(t) ? null : t);
            }
            else if (valor is not null && !prop.PropertyType.IsValueType)
            {
                LimparTextos(valor);
            }
        }
    }

    public static string? Cortar(string? texto, int max) =>
        string.IsNullOrEmpty(texto) ? texto : texto.Length <= max ? texto : texto[..max];
}
