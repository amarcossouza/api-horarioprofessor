using System.Text.Json;
using API_HorarioProfessor.Kit.Contratos;
using API_HorarioProfessor.Kit.Servicos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace API_HorarioProfessor.Kit.Controllers;

/// <summary>
/// Kit Alegria — conta do professor, cadastro anual, configuração da escola e documentos.
/// Usado pelo site (HorarioProfessorMVC). Quando Kit:ChaveApi está configurada, exige o cabeçalho X-Kit-Chave.
/// </summary>
[ApiController]
[Route("api/kit")]
public sealed class KitController : ControllerBase, IAsyncActionFilter
{
    private readonly KitConexao _conexao;
    private readonly IKitContaService _conta;
    private readonly IKitEscolaService _escola;
    private readonly IKitCadastroService _cadastro;
    private readonly IKitDocumentoService _documentos;
    private readonly IKitIntegracaoService _integracao;
    private readonly ILogger<KitController> _logger;

    public KitController(KitConexao conexao, IKitContaService conta, IKitEscolaService escola, IKitCadastroService cadastro,
        IKitDocumentoService documentos, IKitIntegracaoService integracao, ILogger<KitController> logger)
    {
        _conexao = conexao;
        _conta = conta;
        _escola = escola;
        _cadastro = cadastro;
        _documentos = documentos;
        _integracao = integracao;
        _logger = logger;
    }

    [NonAction]
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (_conexao.ChaveApi is not null &&
            !string.Equals(context.HttpContext.Request.Headers["X-Kit-Chave"].ToString(), _conexao.ChaveApi, StringComparison.Ordinal))
        {
            context.Result = StatusCode(401, new KitMensagem("Acesso não autorizado."));
            return;
        }
        await next();
    }

    private async Task<IActionResult> Executar<T>(Func<Task<T>> acao)
    {
        try
        {
            var r = await acao();
            return r is null ? NotFound(new KitMensagem("Não encontrado.")) : Ok(r);
        }
        catch (KitRegraException ex)
        {
            return BadRequest(new KitMensagem(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kit Alegria: erro em {Rota}", HttpContext.Request.Path);
            return StatusCode(500, new KitMensagem($"Erro ao processar: {ex.Message}"));
        }
    }

    private async Task<IActionResult> Executar(Func<Task> acao) => await Executar(async () => { await acao(); return new KitMensagem("ok"); });

    // ============================== CONTA DO PROFESSOR ==============================

    [HttpGet("conta/escola")]
    public Task<IActionResult> BuscarEscola([FromQuery] string usuario) => Executar(() => _conta.BuscarEscolaPorUsuarioAsync(usuario));

    [HttpPost("conta/criar")]
    public Task<IActionResult> CriarConta([FromBody] KitCriarContaPedido p) => Executar(() => _conta.CriarAsync(p));

    [HttpPost("conta/entrar")]
    public Task<IActionResult> Entrar([FromBody] KitEntrarPedido p) => Executar(() => _conta.EntrarAsync(p));

    [HttpPost("conta/redefinir-senha")]
    public Task<IActionResult> RedefinirSenha([FromBody] KitRedefinirPedido p) => Executar(() => _conta.RedefinirSenhaAsync(p));

    [HttpGet("conta/{idConta:long}")]
    public Task<IActionResult> Conta(long idConta) => Executar(() => _conta.ObterAsync(idConta));

    [HttpPost("conta/{idConta:long}/vincular-escola")]
    public Task<IActionResult> VincularEscola(long idConta, [FromBody] KitVincularPedido p) => Executar(() => _conta.VincularEscolaAsync(idConta, p));

    [HttpGet("conta/{idConta:long}/assinatura")]
    public Task<IActionResult> Assinatura(long idConta) => Executar(async () => (object?)await _documentos.AssinaturaAsync(idConta) ?? new KitMensagem("sem assinatura"));

    [HttpPost("conta/{idConta:long}/assinatura")]
    public Task<IActionResult> SalvarAssinatura(long idConta, [FromBody] KitAssinaturaPedido p) => Executar(() => _documentos.SalvarAssinaturaAsync(idConta, p));

    [HttpPost("conta/{idConta:long}/assinatura/remover")]
    public Task<IActionResult> RemoverAssinatura(long idConta) => Executar(() => _documentos.RemoverAssinaturaAsync(idConta));

    // ============================== CADASTRO ANUAL ==============================

    [HttpGet("cadastro/anos")]
    public Task<IActionResult> Anos([FromQuery] long idConta, [FromQuery] int idEscola) => Executar(() => _cadastro.ListarAnosAsync(idConta, idEscola));

    [HttpGet("cadastro/ano-anterior")]
    public Task<IActionResult> AnoAnterior([FromQuery] long idConta, [FromQuery] int idEscola, [FromQuery] int ano) =>
        Executar(() => _cadastro.AnoAnteriorAsync(idConta, idEscola, ano));

    [HttpPost("cadastro/iniciar")]
    public Task<IActionResult> Iniciar([FromBody] KitIniciarPedido p) => Executar(() => _cadastro.IniciarAsync(p));

    /// <summary>Professor (idConta) ou escola (idEscola): cada um só vê o que é seu.</summary>
    [HttpGet("cadastro/{idCadastro:long}")]
    public Task<IActionResult> Cadastro(long idCadastro, [FromQuery] long? idConta, [FromQuery] int? idEscola) =>
        Executar(() => { ExigirDono(idConta, idEscola); return _cadastro.ObterAsync(idCadastro, idConta, idEscola); });

    [HttpPost("cadastro/{idCadastro:long}/secao/{secao}")]
    public Task<IActionResult> SalvarSecao(long idCadastro, string secao, [FromQuery] long idConta, [FromQuery] string? ip, [FromBody] JsonElement corpo) =>
        Executar(() => _cadastro.SalvarSecaoAsync(idCadastro, idConta, secao, corpo, ip));

    [HttpGet("cadastro/{idCadastro:long}/documentos")]
    public Task<IActionResult> Documentos(long idCadastro, [FromQuery] long? idConta, [FromQuery] int? idEscola) =>
        Executar(() => { ExigirDono(idConta, idEscola); return _documentos.ListarAsync(idCadastro, idConta, idEscola); });

    [HttpPost("cadastro/{idCadastro:long}/documentos")]
    public Task<IActionResult> SalvarDocumentos(long idCadastro, [FromQuery] long? idConta, [FromQuery] int? idEscola, [FromBody] KitDocumentosPedido p) =>
        Executar(() => { ExigirDono(idConta, idEscola); return _documentos.SalvarAsync(idCadastro, idConta, idEscola, p); });

    [HttpGet("documento/{idDocumento:long}")]
    public Task<IActionResult> Documento(long idDocumento, [FromQuery] long? idConta, [FromQuery] int? idEscola) =>
        Executar(() => { ExigirDono(idConta, idEscola); return _documentos.ObterAsync(idDocumento, idConta, idEscola); });

    /// <summary>Botão "Cadastrar professor" do Kit Alegria: tenta integrar a Opção de Horário já salva em hprof_cadastroprofessor.</summary>
    [HttpPost("cadastro/{idCadastro:long}/integrar")]
    public Task<IActionResult> Integrar(long idCadastro, [FromQuery] long idConta, [FromQuery] string? usuario) =>
        Executar(() => _integracao.IntegrarAsync(idCadastro, idConta, usuario ?? "professor"));

    /// <summary>Sem dono informado (professor ou escola), nada é devolvido.</summary>
    private static void ExigirDono(long? idConta, int? idEscola)
    {
        if (idConta is null && idEscola is null) throw new KitRegraException("Informe o professor ou a escola.");
    }

    // ============================== ESCOLA ==============================

    [HttpGet("escola/{idEscola:int}/cabecalho")]
    public Task<IActionResult> Cabecalho(int idEscola) => Executar(() => _escola.ObterCabecalhoAsync(idEscola));

    [HttpPost("escola/{idEscola:int}/cabecalho")]
    public Task<IActionResult> SalvarCabecalho(int idEscola, [FromBody] KitCabecalhoDto dto, [FromQuery] string? usuario) =>
        Executar(() => _escola.SalvarCabecalhoAsync(idEscola, dto, usuario ?? "escola"));

    [HttpGet("escola/{idEscola:int}/periodos")]
    public Task<IActionResult> Periodos(int idEscola, [FromQuery] int ano) => Executar(() => _escola.ListarPeriodosAsync(idEscola, ano, false));

    [HttpPost("escola/{idEscola:int}/periodos")]
    public Task<IActionResult> SalvarPeriodos(int idEscola, [FromBody] KitPeriodosPedido p) => Executar(() => _escola.SalvarPeriodosAsync(idEscola, p));

    [HttpGet("escola/{idEscola:int}/integracao/bloqueio")]
    public Task<IActionResult> ObterBloqueio(int idEscola, [FromQuery] int ano, [FromQuery] string periodo) =>
        Executar(() => _integracao.ObterBloqueioAsync(idEscola, ano, periodo));

    [HttpPost("escola/{idEscola:int}/integracao/bloqueio")]
    public Task<IActionResult> DefinirBloqueio(int idEscola, [FromBody] KitBloqueioPedido p, [FromQuery] string? usuario) =>
        Executar(() => _integracao.DefinirBloqueioAsync(idEscola, p, usuario ?? "escola"));

    [HttpGet("escola/{idEscola:int}/integracao/pendentes")]
    public Task<IActionResult> ListarPendentes(int idEscola, [FromQuery] int ano, [FromQuery] string? periodo) =>
        Executar(() => _integracao.ListarPendentesAsync(idEscola, ano, periodo));

    [HttpPost("escola/{idEscola:int}/integracao/pendentes/{idPendente:long}/aplicar")]
    public Task<IActionResult> AplicarPendente(int idEscola, long idPendente, [FromQuery] string? usuario) =>
        Executar(() => _integracao.AplicarPendenteAsync(idEscola, idPendente, usuario ?? "escola"));

    [HttpPost("escola/{idEscola:int}/integracao/pendentes/{idPendente:long}/descartar")]
    public Task<IActionResult> DescartarPendente(int idEscola, long idPendente, [FromQuery] string? usuario) =>
        Executar(() => _integracao.DescartarPendenteAsync(idEscola, idPendente, usuario ?? "escola"));

    [HttpGet("escola/{idEscola:int}/turmas")]
    public Task<IActionResult> Turmas(int idEscola, [FromQuery] int ano) => Executar(() => _escola.ListarTurmasAsync(idEscola, ano));

    [HttpPost("escola/{idEscola:int}/turmas")]
    public Task<IActionResult> AdicionarTurmas(int idEscola, [FromBody] KitTurmasPedido p) => Executar(() => _escola.AdicionarTurmasAsync(idEscola, p));

    [HttpPost("escola/{idEscola:int}/turmas/{idTurma:long}/desativar")]
    public Task<IActionResult> DesativarTurma(int idEscola, long idTurma, [FromQuery] string? usuario) =>
        Executar(() => _escola.DesativarTurmaAsync(idEscola, idTurma, usuario ?? "escola"));

    [HttpPost("escola/{idEscola:int}/turmas/importar")]
    public Task<IActionResult> ImportarTurmas(int idEscola, [FromBody] KitImportarAnoPedido p) => Executar(() => _escola.ImportarAnoAnteriorAsync(idEscola, p));

    [HttpGet("escola/{idEscola:int}/disciplinas")]
    public Task<IActionResult> Disciplinas(int idEscola) => Executar(() => _escola.ListarDisciplinasAsync(idEscola));

    [HttpPost("escola/{idEscola:int}/disciplinas")]
    public Task<IActionResult> SalvarDisciplina(int idEscola, [FromBody] KitDisciplinaPedido p) => Executar(() => _escola.SalvarDisciplinaAsync(idEscola, p));

    [HttpPost("escola/{idEscola:int}/disciplinas/{idDisciplina:long}/desativar")]
    public Task<IActionResult> DesativarDisciplina(int idEscola, long idDisciplina, [FromQuery] string? usuario) =>
        Executar(() => _escola.DesativarDisciplinaAsync(idEscola, idDisciplina, usuario ?? "escola"));

    [HttpGet("escola/{idEscola:int}/professores")]
    public Task<IActionResult> Professores(int idEscola, [FromQuery] int ano) => Executar(() => _escola.ListarProfessoresAsync(idEscola, ano));

    [HttpPost("escola/{idEscola:int}/professores/{idConta:long}/liberar-senha")]
    public Task<IActionResult> LiberarSenha(int idEscola, long idConta, [FromQuery] string? usuario) =>
        Executar(() => _conta.LiberarSenhaAsync(idEscola, idConta, usuario ?? "escola"));

    [HttpGet("escola/{idEscola:int}/professores/{idConta:long}/cadastro")]
    public Task<IActionResult> CadastroDoProfessor(int idEscola, long idConta, [FromQuery] int ano) => Executar(async () =>
    {
        var anos = await _cadastro.ListarAnosAsync(idConta, idEscola);
        var item = anos.FirstOrDefault(a => a.AnoReferencia == ano) ?? throw new KitRegraException($"O professor ainda não começou o cadastro de {ano}.");
        return await _cadastro.ObterAsync(item.Id, null, idEscola);
    });
}
