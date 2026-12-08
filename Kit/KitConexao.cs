using MySqlConnector;

namespace API_HorarioProfessor.Kit;

/// <summary>
/// Abre conexões MySQL para o Kit Alegria (Dapper com SQL explícito, tabelas hprof_kit_*).
/// Registrada como singleton com a mesma string de conexão da API.
/// </summary>
public sealed class KitConexao
{
    public KitConexao(string connectionString, string? chaveApi)
    {
        if (connectionString is null) throw new ArgumentNullException(nameof(connectionString));
        var cs = new MySqlConnectionStringBuilder(connectionString);
        if (cs.DefaultCommandTimeout < 120) cs.DefaultCommandTimeout = 120;
        ConnectionString = cs.ConnectionString;
        ChaveApi = string.IsNullOrWhiteSpace(chaveApi) ? null : chaveApi.Trim();
    }

    public string ConnectionString { get; }

    /// <summary>Chave compartilhada com o site (Kit:ChaveApi). Quando configurada, as rotas api/kit exigem o cabeçalho X-Kit-Chave.</summary>
    public string? ChaveApi { get; }

    public async Task<MySqlConnection> AbrirAsync()
    {
        var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }
}
