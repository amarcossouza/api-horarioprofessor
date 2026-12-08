using System.Security.Cryptography;
using API_HorarioProfessor.Kit.Contratos;
using Dapper;

namespace API_HorarioProfessor.Kit.Servicos;

public interface IKitDocumentoService
{
    Task<List<KitDocumentoDto>> SalvarAsync(long idCadastro, long? idConta, int? idEscola, KitDocumentosPedido p);
    Task<List<KitDocumentoDto>> ListarAsync(long idCadastro, long? idConta, int? idEscola);
    Task<KitArquivoDto> ObterAsync(long idDocumento, long? idConta, int? idEscola);
    Task<KitAssinaturaDto?> AssinaturaAsync(long idConta);
    Task<KitAssinaturaDto> SalvarAssinaturaAsync(long idConta, KitAssinaturaPedido p);
    Task RemoverAssinaturaAsync(long idConta);
}

/// <summary>PDFs gerados do kit (guardados para sempre, um por geração) e a imagem da assinatura do professor.</summary>
public sealed class KitDocumentoService : IKitDocumentoService
{
    private static readonly string[] Tipos =
        { "CADASTRO_FUNCIONARIO", "DECLARACAO_FAMILIA", "DECLARACAO_BENS", "DECLARACAO_ACUMULO", "OPCAO_SINDICATO", "OPCAO_HORARIO" };

    private readonly KitConexao _conexao;

    public KitDocumentoService(KitConexao conexao) => _conexao = conexao;

    private static async Task<(int IdEscola, long IdConta)> DonoAsync(System.Data.IDbConnection cn, long idCadastro, long? idConta, int? idEscola)
    {
        var dono = await cn.QuerySingleOrDefaultAsync<DonoLinha>(
            "SELECT id_escola AS IdEscola, id_conta AS IdConta FROM hprof_kit_cadastroanual WHERE id = @id", new { id = idCadastro })
            ?? throw new KitRegraException("Cadastro não encontrado.");
        if (idConta is not null && dono.IdConta != idConta) throw new KitRegraException("Cadastro não encontrado.");
        if (idEscola is not null && dono.IdEscola != idEscola) throw new KitRegraException("Cadastro não encontrado.");
        return (dono.IdEscola, dono.IdConta);
    }

    public async Task<List<KitDocumentoDto>> SalvarAsync(long idCadastro, long? idConta, int? idEscola, KitDocumentosPedido p)
    {
        if (p.Documentos.Count == 0) throw new KitRegraException("Nenhum documento para guardar.");
        await using var cn = await _conexao.AbrirAsync();
        var (escola, conta) = await DonoAsync(cn, idCadastro, idConta, idEscola);
        await using var tx = await cn.BeginTransactionAsync();
        foreach (var d in p.Documentos)
        {
            if (!Tipos.Contains(d.Tipo)) throw new KitRegraException($"Tipo de documento inválido: {d.Tipo}.");
            byte[] pdf;
            try { pdf = Convert.FromBase64String(d.PdfBase64); }
            catch (FormatException) { throw new KitRegraException("Arquivo PDF inválido."); }
            await cn.ExecuteAsync(
                """
                INSERT INTO hprof_kit_documento (id_escola, id_cadastro, tipo, id_atribuicao, id_assinatura, nome_arquivo, arquivo_pdf, hash_sha256, gerado_por)
                VALUES (@e, @c, @t, @a, @s, @n, @pdf, @h, @g)
                """,
                new
                {
                    e = escola, c = idCadastro, t = d.Tipo, a = d.IdAtribuicao, s = p.IdAssinatura,
                    n = KitTabelas.Cortar(d.NomeArquivo, 200), pdf, h = Convert.ToHexString(SHA256.HashData(pdf)).ToLowerInvariant(),
                    g = KitTabelas.Cortar(p.GeradoPor ?? "professor", 100)
                }, tx);
        }
        await cn.ExecuteAsync(
            "UPDATE hprof_kit_cadastroanual SET situacao = 'DOCUMENTOS_GERADOS', documentos_gerados_em = NOW(3) WHERE id = @id",
            new { id = idCadastro }, tx);
        await tx.CommitAsync();
        await KitTabelas.RegistrarAcessoAsync(cn, escola, conta, null, "GERAR_PDF", true, p.Ip, null, $"{p.Documentos.Count} documento(s)");
        return await ListarAsync(idCadastro, idConta, idEscola);
    }

    public async Task<List<KitDocumentoDto>> ListarAsync(long idCadastro, long? idConta, int? idEscola)
    {
        await using var cn = await _conexao.AbrirAsync();
        await DonoAsync(cn, idCadastro, idConta, idEscola);
        // a última geração de cada documento (as anteriores continuam guardadas)
        return (await cn.QueryAsync<KitDocumentoDto>(
            """
            SELECT d.id AS Id, d.tipo AS Tipo, d.id_atribuicao AS IdAtribuicao, d.nome_arquivo AS NomeArquivo, d.gerado_em AS GeradoEm,
                   d.id_assinatura AS IdAssinatura
              FROM hprof_kit_documento d
             WHERE d.id_cadastro = @c
               AND d.id = (SELECT MAX(x.id) FROM hprof_kit_documento x
                            WHERE x.id_cadastro = d.id_cadastro AND x.tipo = d.tipo AND x.id_atribuicao <=> d.id_atribuicao)
             ORDER BY FIELD(d.tipo, 'CADASTRO_FUNCIONARIO', 'DECLARACAO_FAMILIA', 'DECLARACAO_BENS', 'DECLARACAO_ACUMULO', 'OPCAO_SINDICATO', 'OPCAO_HORARIO'), d.id
            """, new { c = idCadastro })).ToList();
    }

    public async Task<KitArquivoDto> ObterAsync(long idDocumento, long? idConta, int? idEscola)
    {
        await using var cn = await _conexao.AbrirAsync();
        var doc = await cn.QuerySingleOrDefaultAsync<ArquivoLinha>(
            "SELECT id_cadastro AS IdCadastro, nome_arquivo AS NomeArquivo, arquivo_pdf AS Pdf FROM hprof_kit_documento WHERE id = @id",
            new { id = idDocumento }) ?? throw new KitRegraException("Documento não encontrado.");
        await DonoAsync(cn, doc.IdCadastro, idConta, idEscola);
        return new KitArquivoDto { NomeArquivo = doc.NomeArquivo, Base64 = Convert.ToBase64String(doc.Pdf ?? Array.Empty<byte>()) };
    }

    public async Task<KitAssinaturaDto?> AssinaturaAsync(long idConta)
    {
        await using var cn = await _conexao.AbrirAsync();
        var linha = await cn.QueryFirstOrDefaultAsync<AssinaturaLinha>(
            "SELECT id AS Id, imagem AS Imagem, tipo_conteudo AS TipoConteudo FROM hprof_kit_assinatura WHERE id_conta = @c AND ativo = 1 ORDER BY id DESC LIMIT 1",
            new { c = idConta });
        return linha is null ? null : new KitAssinaturaDto { Id = linha.Id, ImagemBase64 = Convert.ToBase64String(linha.Imagem ?? Array.Empty<byte>()), TipoConteudo = linha.TipoConteudo };
    }

    public async Task<KitAssinaturaDto> SalvarAssinaturaAsync(long idConta, KitAssinaturaPedido p)
    {
        byte[] imagem;
        try { imagem = Convert.FromBase64String(p.ImagemBase64 ?? ""); }
        catch (FormatException) { throw new KitRegraException("Imagem da assinatura inválida."); }
        if (imagem.Length == 0) throw new KitRegraException("Envie a imagem da assinatura.");
        if (imagem.Length > 3_000_000) throw new KitRegraException("A imagem da assinatura pode ter no máximo 3 MB.");
        var tipo = p.TipoConteudo is "image/jpeg" or "image/jpg" ? "image/jpeg" : "image/png";
        await using var cn = await _conexao.AbrirAsync();
        await using var tx = await cn.BeginTransactionAsync();
        await cn.ExecuteAsync("UPDATE hprof_kit_assinatura SET ativo = 0, atualizado_por = 'professor' WHERE id_conta = @c AND ativo = 1", new { c = idConta }, tx);
        var id = await cn.ExecuteScalarAsync<long>(
            """
            INSERT INTO hprof_kit_assinatura (id_escola, id_conta, imagem, tipo_conteudo, criado_por) VALUES (@e, @c, @i, @t, 'professor');
            SELECT LAST_INSERT_ID();
            """, new { e = p.IdEscola, c = idConta, i = imagem, t = tipo }, tx);
        await tx.CommitAsync();
        return new KitAssinaturaDto { Id = id, ImagemBase64 = Convert.ToBase64String(imagem), TipoConteudo = tipo };
    }

    public async Task RemoverAssinaturaAsync(long idConta)
    {
        await using var cn = await _conexao.AbrirAsync();
        await cn.ExecuteAsync("UPDATE hprof_kit_assinatura SET ativo = 0, atualizado_por = 'professor' WHERE id_conta = @c AND ativo = 1", new { c = idConta });
    }

    private sealed class DonoLinha
    {
        public int IdEscola { get; set; }
        public long IdConta { get; set; }
    }

    private sealed class ArquivoLinha
    {
        public long IdCadastro { get; set; }
        public string NomeArquivo { get; set; } = "";
        public byte[]? Pdf { get; set; }
    }

    private sealed class AssinaturaLinha
    {
        public long Id { get; set; }
        public byte[]? Imagem { get; set; }
        public string TipoConteudo { get; set; } = "";
    }
}
