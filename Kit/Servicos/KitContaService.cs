using System.Security.Cryptography;
using API_HorarioProfessor.Kit.Contratos;
using Dapper;
using MySqlConnector;

namespace API_HorarioProfessor.Kit.Servicos;

public interface IKitContaService
{
    Task<KitEscolaResumoDto?> BuscarEscolaPorUsuarioAsync(string usuarioEscola);
    Task<KitContaDto> CriarAsync(KitCriarContaPedido p);
    Task<KitContaDto> EntrarAsync(KitEntrarPedido p);
    Task<KitContaDto> RedefinirSenhaAsync(KitRedefinirPedido p);
    Task<KitContaDto> ObterAsync(long idConta);
    Task<KitContaDto> VincularEscolaAsync(long idConta, KitVincularPedido p);
    Task<KitSenhaLiberadaDto> LiberarSenhaAsync(int idEscola, long idConta, string usuario);
    Task<bool> PertenceAEscolaAsync(long idConta, int idEscola);
}

/// <summary>Conta do professor: primeiro acesso pelo e-mail (usuário) da escola, login por e-mail + RF + senha, reset por dados pessoais.</summary>
public sealed class KitContaService : IKitContaService
{
    private readonly KitConexao _conexao;

    public KitContaService(KitConexao conexao) => _conexao = conexao;

    private const string SelectEscola = "e.EscolaId AS IdEscola, e.Nome AS Nome, e.CNPJ AS Cnpj, e.Diretor AS Diretor, e.Telefone AS Telefone, "
        + "e.Endereco AS Endereco, e.Bairro AS Bairro, e.Municipio AS Municipio, e.Estado AS Estado";

    public async Task<KitEscolaResumoDto?> BuscarEscolaPorUsuarioAsync(string usuarioEscola)
    {
        var u = (usuarioEscola ?? "").Trim();
        if (u.Length == 0) return null;
        await using var cn = await _conexao.AbrirAsync();
        // só leitura: o mesmo usuário que o diretor usa para entrar (nunca a senha)
        return await cn.QueryFirstOrDefaultAsync<KitEscolaResumoDto>(
            $"""
            SELECT {SelectEscola} FROM hprof_escolas e WHERE e.UsuarioAcesso = @u
            UNION
            SELECT {SelectEscola} FROM hprof_usuariosacesso ua JOIN hprof_escolas e ON e.EscolaId = ua.EscolaId WHERE ua.Usuario = @u
            LIMIT 1
            """, new { u });
    }

    public async Task<KitContaDto> CriarAsync(KitCriarContaPedido p)
    {
        var rf = KitUtil.SoDigitos(p.Rf);
        if (rf.Length < 5) throw new KitRegraException("Informe o RF (registro funcional).");
        if (string.IsNullOrWhiteSpace(p.Nome)) throw new KitRegraException("Informe o seu nome completo.");
        if (string.IsNullOrWhiteSpace(p.Email) || !p.Email.Contains('@')) throw new KitRegraException("Informe um e-mail válido.");
        if ((p.Senha ?? "").Length < 6) throw new KitRegraException("A senha precisa ter pelo menos 6 caracteres.");
        if (KitUtil.NormalizarRg(p.Rg).Length < 4) throw new KitRegraException("Informe o RG.");
        if (KitUtil.NormalizarNome(p.NomeMae).Length < 3) throw new KitRegraException("Informe o nome da mãe.");
        if (KitUtil.NormalizarPalavraChave(p.PalavraChave).Length < 3) throw new KitRegraException("Crie uma palavra-chave com pelo menos 3 letras.");
        if (!p.AceiteLgpd) throw new KitRegraException("É preciso concordar com o uso dos dados para criar a conta.");

        var escola = await BuscarEscolaPorUsuarioAsync(p.UsuarioEscola);
        if (escola is null || escola.IdEscola != p.IdEscola) throw new KitRegraException("Escola não encontrada. Confira o e-mail (usuário) da escola.");

        await using var cn = await _conexao.AbrirAsync();
        var existe = await cn.ExecuteScalarAsync<long?>("SELECT id FROM hprof_kit_professorconta WHERE rf = @rf", new { rf });
        if (existe is not null)
        {
            await KitTabelas.RegistrarAcessoAsync(cn, escola.IdEscola, existe, rf, "CRIAR_CONTA", false, p.Ip, p.Navegador, "RF já tem conta");
            throw new KitRegraException("Este RF já tem conta. Use Entrar ou Esqueci minha senha.");
        }

        await using var tx = await cn.BeginTransactionAsync();
        var id = await cn.ExecuteScalarAsync<long>(
            """
            INSERT INTO hprof_kit_professorconta
                (id_escola, rf, nome, email, senha_hash, senha_texto, palavra_chave_hash, rg, rg_normalizado, nome_mae, nome_mae_normalizado, aceite_lgpd_em, ultimo_acesso_em, criado_por)
            VALUES (@e, @rf, @nome, @email, @senha, @senhaTexto, @chave, @rg, @rgn, @mae, @maen, NOW(3), NOW(3), 'professor');
            SELECT LAST_INSERT_ID();
            """,
            new
            {
                e = escola.IdEscola, rf,
                nome = KitTabelas.Cortar(p.Nome.Trim(), 200),
                email = KitTabelas.Cortar(p.Email.Trim().ToLowerInvariant(), 150),
                senha = KitUtil.GerarHash(p.Senha!),
                senhaTexto = KitTabelas.Cortar(p.Senha!, 100),
                chave = KitUtil.GerarHash(KitUtil.NormalizarPalavraChave(p.PalavraChave)),
                rg = KitTabelas.Cortar(p.Rg.Trim(), 30), rgn = KitTabelas.Cortar(KitUtil.NormalizarRg(p.Rg), 30),
                mae = KitTabelas.Cortar(p.NomeMae.Trim(), 200), maen = KitTabelas.Cortar(KitUtil.NormalizarNome(p.NomeMae), 200)
            }, tx);
        await cn.ExecuteAsync(
            "INSERT INTO hprof_kit_professorescola (id_escola, id_conta, criado_por) VALUES (@e, @c, 'professor')",
            new { e = escola.IdEscola, c = id }, tx);
        await tx.CommitAsync();
        await KitTabelas.RegistrarAcessoAsync(cn, escola.IdEscola, id, rf, "CRIAR_CONTA", true, p.Ip, p.Navegador, null);
        return await ObterAsync(cn, id);
    }

    public async Task<KitContaDto> EntrarAsync(KitEntrarPedido p)
    {
        var rf = KitUtil.SoDigitos(p.Rf);
        await using var cn = await _conexao.AbrirAsync();
        var conta = await cn.QuerySingleOrDefaultAsync<ContaLinha>(
            "SELECT id AS Id, id_escola AS IdEscola, email AS Email, senha_hash AS SenhaHash, ativo AS Ativo FROM hprof_kit_professorconta WHERE rf = @rf",
            new { rf });
        var ok = conta is not null && conta.Ativo
                 && string.Equals(conta.Email, (p.Email ?? "").Trim(), StringComparison.OrdinalIgnoreCase)
                 && KitUtil.ConferirHash(p.Senha ?? "", conta.SenhaHash);
        await KitTabelas.RegistrarAcessoAsync(cn, conta?.IdEscola, conta?.Id, rf, "ENTRAR", ok, p.Ip, p.Navegador, ok ? null : "e-mail, RF ou senha não conferem");
        if (!ok) throw new KitRegraException("E-mail, RF ou senha não conferem.");
        await cn.ExecuteAsync("UPDATE hprof_kit_professorconta SET ultimo_acesso_em = NOW(3) WHERE id = @id", new { id = conta!.Id });
        return await ObterAsync(cn, conta.Id);
    }

    public async Task<KitContaDto> RedefinirSenhaAsync(KitRedefinirPedido p)
    {
        var rf = KitUtil.SoDigitos(p.Rf);
        if ((p.NovaSenha ?? "").Length < 6) throw new KitRegraException("A nova senha precisa ter pelo menos 6 caracteres.");
        await using var cn = await _conexao.AbrirAsync();
        // Reset só por RF + RG + nome da mãe — a palavra-chave não entra aqui (não é algo que a pessoa precise guardar de cabeça).
        var conta = await cn.QuerySingleOrDefaultAsync<ContaLinha>(
            """
            SELECT id AS Id, id_escola AS IdEscola, rg_normalizado AS RgNormalizado, nome_mae_normalizado AS NomeMaeNormalizado, ativo AS Ativo
              FROM hprof_kit_professorconta WHERE rf = @rf
            """, new { rf });
        // O nome da mãe não precisa bater 100%: a pessoa pode digitar só parte do nome (ex.: sem o nome do meio).
        // Basta um dos dois conter o outro, com um mínimo de caracteres pra não aceitar coisa qualquer.
        var nomeMaeDigitado = KitUtil.NormalizarNome(p.NomeMae);
        var nomeMaeOk = nomeMaeDigitado.Length >= 3 && conta is not null &&
                        (conta.NomeMaeNormalizado.Contains(nomeMaeDigitado) || nomeMaeDigitado.Contains(conta.NomeMaeNormalizado));
        var ok = conta is not null && conta.Ativo
                 && conta.RgNormalizado == KitUtil.NormalizarRg(p.Rg)
                 && nomeMaeOk;
        await KitTabelas.RegistrarAcessoAsync(cn, conta?.IdEscola, conta?.Id, rf, "REDEFINIR_SENHA", ok, p.Ip, p.Navegador, ok ? null : "dados pessoais não conferem");
        if (!ok) throw new KitRegraException("Os dados não conferem. Confira o RF, o RG e o nome da mãe.");
        await cn.ExecuteAsync(
            "UPDATE hprof_kit_professorconta SET senha_hash = @s, senha_texto = @st, ultimo_acesso_em = NOW(3), atualizado_por = 'professor' WHERE id = @id",
            new { s = KitUtil.GerarHash(p.NovaSenha!), st = KitTabelas.Cortar(p.NovaSenha!, 100), id = conta!.Id });
        return await ObterAsync(cn, conta.Id);
    }

    public async Task<KitContaDto> ObterAsync(long idConta)
    {
        await using var cn = await _conexao.AbrirAsync();
        return await ObterAsync(cn, idConta);
    }

    private static async Task<KitContaDto> ObterAsync(MySqlConnection cn, long idConta)
    {
        var conta = await cn.QuerySingleOrDefaultAsync<KitContaDto>(
            "SELECT id AS IdConta, rf AS Rf, nome AS Nome, email AS Email FROM hprof_kit_professorconta WHERE id = @id AND ativo = 1",
            new { id = idConta }) ?? throw new KitRegraException("Conta não encontrada.");
        conta.Escolas = (await cn.QueryAsync<KitEscolaResumoDto>(
            $"""
            SELECT {SelectEscola}
              FROM hprof_kit_professorescola pe JOIN hprof_escolas e ON e.EscolaId = pe.id_escola
             WHERE pe.id_conta = @id AND pe.ativo = 1
             ORDER BY pe.id
            """, new { id = idConta })).ToList();
        return conta;
    }

    public async Task<KitContaDto> VincularEscolaAsync(long idConta, KitVincularPedido p)
    {
        var escola = await BuscarEscolaPorUsuarioAsync(p.UsuarioEscola) ?? throw new KitRegraException("Escola não encontrada. Confira o e-mail (usuário) da escola.");
        await using var cn = await _conexao.AbrirAsync();
        await cn.ExecuteAsync(
            """
            INSERT INTO hprof_kit_professorescola (id_escola, id_conta, criado_por) VALUES (@e, @c, 'professor')
            ON DUPLICATE KEY UPDATE ativo = 1, atualizado_por = 'professor'
            """, new { e = escola.IdEscola, c = idConta });
        await KitTabelas.RegistrarAcessoAsync(cn, escola.IdEscola, idConta, null, "VINCULAR_ESCOLA", true, p.Ip, null, escola.Nome);
        return await ObterAsync(cn, idConta);
    }

    public async Task<KitSenhaLiberadaDto> LiberarSenhaAsync(int idEscola, long idConta, string usuario)
    {
        if (!await PertenceAEscolaAsync(idConta, idEscola)) throw new KitRegraException("Professor não vinculado a esta escola.");
        var senha = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        await using var cn = await _conexao.AbrirAsync();
        await cn.ExecuteAsync("UPDATE hprof_kit_professorconta SET senha_hash = @s, senha_texto = @st, atualizado_por = @u WHERE id = @id",
            new { s = KitUtil.GerarHash(senha), st = senha, u = KitTabelas.Cortar(usuario, 100), id = idConta });
        await KitTabelas.RegistrarAcessoAsync(cn, idEscola, idConta, null, "LIBERAR_SENHA", true, null, null, $"liberada pela escola ({usuario})");
        return new KitSenhaLiberadaDto { SenhaTemporaria = senha };
    }

    public async Task<bool> PertenceAEscolaAsync(long idConta, int idEscola)
    {
        await using var cn = await _conexao.AbrirAsync();
        return await cn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM hprof_kit_professorescola WHERE id_conta = @c AND id_escola = @e AND ativo = 1",
            new { c = idConta, e = idEscola }) > 0;
    }

    private sealed class ContaLinha
    {
        public long Id { get; set; }
        public int IdEscola { get; set; }
        public string Email { get; set; } = "";
        public string SenhaHash { get; set; } = "";
        public string RgNormalizado { get; set; } = "";
        public string NomeMaeNormalizado { get; set; } = "";
        public string PalavraChaveHash { get; set; } = "";
        public bool Ativo { get; set; }
    }
}
