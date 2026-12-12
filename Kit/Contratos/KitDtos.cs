namespace API_HorarioProfessor.Kit.Contratos;

// ============================== ESCOLA ==============================

public sealed class KitEscolaResumoDto
{
    public int IdEscola { get; set; }
    public string Nome { get; set; } = "";
    public string? Cnpj { get; set; }
    public string? Diretor { get; set; }
    public string? Telefone { get; set; }
    public string? Endereco { get; set; }
    public string? Bairro { get; set; }
    public string? Municipio { get; set; }
    public string? Estado { get; set; }
}

public sealed class KitCabecalhoDto
{
    public int IdEscola { get; set; }
    public string? Prefeitura { get; set; }
    public string? Secretaria { get; set; }
    public string? DiretoriaRegional { get; set; }
    public string? NomeUnidade { get; set; }
    /// <summary>Brasão em base64 (opcional). Na gravação: null mantém, "" remove.</summary>
    public string? BrasaoBase64 { get; set; }
    public string? BrasaoTipo { get; set; }
}

public sealed class KitPeriodoDto
{
    public string Periodo { get; set; } = "";
    public int QuantidadeAulas { get; set; } = 6;
    public bool Ativo { get; set; } = true;
}

public sealed class KitPeriodosPedido
{
    public int AnoLetivo { get; set; }
    public List<KitPeriodoDto> Periodos { get; set; } = new();
    public string? Usuario { get; set; }
}

public sealed class KitTurmaDto
{
    public long Id { get; set; }
    public int AnoLetivo { get; set; }
    public string Periodo { get; set; } = "";
    public string Codigo { get; set; } = "";
    public int Ordem { get; set; }
    // Espelha hprof_turmapadraoescola.Integral do sistema principal - pra "carimbar"
    // Integral/Regular quando o professor lê a turma dele no Kit.
    public bool Integral { get; set; }
}

public sealed class KitTurmasPedido
{
    public int AnoLetivo { get; set; }
    public string Periodo { get; set; } = "";
    /// <summary>Códigos separados por vírgula, espaço ou linha: "6A, 6B, 6C".</summary>
    public string Codigos { get; set; } = "";
    public string? Usuario { get; set; }
}

public sealed class KitImportarAnoPedido
{
    public int AnoLetivo { get; set; }
    public string? Usuario { get; set; }
}

/// <summary>Matéria de hprof_materiaaulasporano (mesma fonte do Cadastro de Professor) - uma por modalidade+período.</summary>
public sealed class KitMateriaDto
{
    public string Modalidade { get; set; } = "";
    public string Periodo { get; set; } = "";
    public string Sigla { get; set; } = "";
    public string Descricao { get; set; } = "";
}

public sealed class KitDisciplinaDto
{
    public long Id { get; set; }
    public string Nome { get; set; } = "";
    public string Sigla { get; set; } = "";
    public int Ordem { get; set; }
}

public sealed class KitDisciplinaPedido
{
    public string Nome { get; set; } = "";
    public string Sigla { get; set; } = "";
    public string? Usuario { get; set; }
}

public sealed class KitProfessorEscolaDto
{
    public long IdConta { get; set; }
    public string Nome { get; set; } = "";
    public string Rf { get; set; } = "";
    public string Email { get; set; } = "";
    public bool Ativo { get; set; }
    public DateTime? UltimoAcessoEm { get; set; }
    public long? IdCadastro { get; set; }
    public string? Situacao { get; set; }
    public DateTime? UltimoSalvamentoEm { get; set; }
    public DateTime? DocumentosGeradosEm { get; set; }
}

// ============================== CONTA ==============================

public sealed class KitCriarContaPedido
{
    public string UsuarioEscola { get; set; } = "";
    public int IdEscola { get; set; }
    public string Nome { get; set; } = "";
    public string Email { get; set; } = "";
    public string Rf { get; set; } = "";
    public string Senha { get; set; } = "";
    public string Rg { get; set; } = "";
    public string NomeMae { get; set; } = "";
    public string PalavraChave { get; set; } = "";
    public bool AceiteLgpd { get; set; }
    public string? Ip { get; set; }
    public string? Navegador { get; set; }
}

public sealed class KitEntrarPedido
{
    public string Email { get; set; } = "";
    public string Rf { get; set; } = "";
    public string Senha { get; set; } = "";
    public string? Ip { get; set; }
    public string? Navegador { get; set; }
}

public sealed class KitRedefinirPedido
{
    public string Rf { get; set; } = "";
    public string Rg { get; set; } = "";
    public string NomeMae { get; set; } = "";
    public string PalavraChave { get; set; } = "";
    public string NovaSenha { get; set; } = "";
    public string? Ip { get; set; }
    public string? Navegador { get; set; }
}

public sealed class KitVincularPedido
{
    public string UsuarioEscola { get; set; } = "";
    public string? Ip { get; set; }
}

public sealed class KitContaDto
{
    public long IdConta { get; set; }
    public string Rf { get; set; } = "";
    public string Nome { get; set; } = "";
    public string Email { get; set; } = "";
    public List<KitEscolaResumoDto> Escolas { get; set; } = new();
}

public sealed class KitSenhaLiberadaDto
{
    public string SenhaTemporaria { get; set; } = "";
}

// ============================== CADASTRO ANUAL ==============================

public sealed class KitAnoDto
{
    public long Id { get; set; }
    public int IdEscola { get; set; }
    public int AnoReferencia { get; set; }
    public string Situacao { get; set; } = "";
    public DateTime? UltimoSalvamentoEm { get; set; }
    public DateTime? DocumentosGeradosEm { get; set; }
}

public sealed class KitIniciarPedido
{
    public long IdConta { get; set; }
    public int IdEscola { get; set; }
    public int Ano { get; set; }
    public bool ImportarAnoAnterior { get; set; }
    public string? Ip { get; set; }
}

public sealed class KitIniciarResposta
{
    public long IdCadastro { get; set; }
    public bool JaExistia { get; set; }
    public int? AnoImportado { get; set; }
    public List<string> Avisos { get; set; } = new();
}

public sealed class KitAnoAnteriorDto
{
    public bool Existe { get; set; }
    public int? Ano { get; set; }
    public long? IdCadastro { get; set; }
}

/// <summary>Identificação pessoal — hprof_kit_dadospessoais.</summary>
public sealed class KitPessoaisDto
{
    public string? Nome { get; set; }
    public string? Rg { get; set; }
    public string? RgOrgaoUf { get; set; }
    public DateTime? RgDataExpedicao { get; set; }
    public string? Cpf { get; set; }
    public string? EstadoCivil { get; set; }
    public DateTime? DataNascimento { get; set; }
    public string? Naturalidade { get; set; }
    public string? TituloEleitor { get; set; }
    public string? TituloZona { get; set; }
    public string? TituloSecao { get; set; }
    public string? CertificadoReservista { get; set; }
    public string? PisPasep { get; set; }
    public string? Logradouro { get; set; }
    public string? Numero { get; set; }
    public string? Complemento { get; set; }
    public string? Bairro { get; set; }
    public string? Cidade { get; set; }
    public string? Uf { get; set; }
    public string? Cep { get; set; }
    public string? Telefone { get; set; }
    public string? Celular { get; set; }
    public string? Email { get; set; }
}

/// <summary>Identificação funcional — hprof_kit_dadosfuncionais.</summary>
public sealed class KitFuncionaisDto
{
    public string? Cargo { get; set; }
    public string? Funcao { get; set; }
    public string? OpcaoJornada { get; set; }
    public string? Rf { get; set; }
    public string? Vinculo { get; set; }
    public string? Qpe { get; set; }
    public string? CategoriaFuncional { get; set; }
    public string? ComponenteCurricular { get; set; }
    public string? Banco { get; set; }
    public string? Agencia { get; set; }
    public string? ContaCorrente { get; set; }
    public string? UnidadeLotacao { get; set; }
    public string? UnidadeExercicio { get; set; }
    public DateTime? DataInicioPrefeitura { get; set; }
    public DateTime? DataInicioCargo { get; set; }
    public DateTime? DataInicioUnidade { get; set; }
}

/// <summary>Escolaridade — hprof_kit_escolaridade.</summary>
public sealed class KitEscolaridadeDto
{
    public string? MaiorEscolarizacao { get; set; }
    public string? CursoCompleto { get; set; }
    public string? Habilitacao { get; set; }
    public string? Outros { get; set; }
}

/// <summary>Acúmulo de cargos — hprof_kit_acumulo.</summary>
public sealed class KitAcumuloDto
{
    public bool? AcumulaCargos { get; set; }
    public bool? AcumulaProventos { get; set; }
    public string? CargoFuncao { get; set; }
    public bool? DoMunicipio { get; set; }
    public string? Municipio { get; set; }
    public bool? DoEstado { get; set; }
    public string? Estado { get; set; }
    public bool? DaUnidade { get; set; }
    public string? Unidade { get; set; }
    public int? AnoCompromisso { get; set; }
    public string? Esfera { get; set; }
}

/// <summary>Colunas de hprof_kit_declaracaofamilia.</summary>
public sealed class KitFamiliaColunas
{
    public string? Observacoes { get; set; }
}

public sealed class KitBeneficiarioDto
{
    public long Id { get; set; }
    public string? Nome { get; set; }
    public string? Parentesco { get; set; }
    public string? EstadoCivil { get; set; }
    public DateTime? DataNascimento { get; set; }
    public string? Profissao { get; set; }
}

public sealed class KitFamiliaDto
{
    public string? Observacoes { get; set; }
    public List<KitBeneficiarioDto> Beneficiarios { get; set; } = new();
}

/// <summary>Colunas de hprof_kit_declaracaobens.</summary>
public sealed class KitBensColunas
{
    public bool? PossuiBens { get; set; }
}

public sealed class KitBemDto
{
    public long Id { get; set; }
    public string? Item { get; set; }
    public string? Discriminacao { get; set; }
}

public sealed class KitBensDto
{
    public bool? PossuiBens { get; set; }
    public List<KitBemDto> Itens { get; set; } = new();
}

/// <summary>Colunas de hprof_kit_declaracaosindicato.</summary>
public sealed class KitSindicatoColunas
{
    public bool? Sindicalizado { get; set; }
    public int? AnoDispensaPonto { get; set; }
    public string? SindicatoDispensa { get; set; }
}

public sealed class KitFiliacaoDto
{
    public long Id { get; set; }
    public string? NomeSindicato { get; set; }
}

public sealed class KitSindicatoDto
{
    public bool? Sindicalizado { get; set; }
    public int? AnoDispensaPonto { get; set; }
    public string? SindicatoDispensa { get; set; }
    public List<KitFiliacaoDto> Filiacoes { get; set; } = new();
}

public sealed class KitCelulaDto
{
    public int Dia { get; set; }
    public int Aula { get; set; }
    /// <summary>HL, HA, ATPC, BL ou AC - igual ao Cadastro de Opções. Null/vazio = célula sem marcação.</summary>
    public string? Tipo { get; set; }
}

/// <summary>Colunas de hprof_kit_atribuicao.</summary>
public sealed class KitAtribuicaoColunas
{
    public long Id { get; set; }
    public long? IdDisciplina { get; set; }
    public string? Modalidade { get; set; }
    public string? MateriaSigla { get; set; }
    public string? MateriaDescricao { get; set; }
    public string? Periodo { get; set; }
    public int? NumeroAulas { get; set; }
    public string? Jornada { get; set; }
}

/// <summary>Uma Opção de Horário: disciplina, turmas, aulas, jornada e os X das opções 1 e 2.</summary>
public sealed class KitAtribuicaoDto
{
    public long Id { get; set; }
    public long? IdDisciplina { get; set; }
    public string? Modalidade { get; set; }
    public string? MateriaSigla { get; set; }
    public string? MateriaDescricao { get; set; }
    public string? Periodo { get; set; }
    public int? NumeroAulas { get; set; }
    public string? Jornada { get; set; }
    public List<long> Turmas { get; set; } = new();
    public List<KitCelulaDto> Opcao1 { get; set; } = new();
    public List<KitCelulaDto> Opcao2 { get; set; } = new();
}

public sealed class KitCadastroDto
{
    public long Id { get; set; }
    public int IdEscola { get; set; }
    public long IdConta { get; set; }
    public int AnoReferencia { get; set; }
    public string Situacao { get; set; } = "";
    public long? IdCadastroOrigem { get; set; }
    public DateTime? UltimoSalvamentoEm { get; set; }
    public DateTime? DocumentosGeradosEm { get; set; }
    public KitPessoaisDto Pessoais { get; set; } = new();
    public KitFuncionaisDto Funcionais { get; set; } = new();
    public KitEscolaridadeDto Escolaridade { get; set; } = new();
    public KitAcumuloDto Acumulo { get; set; } = new();
    public KitFamiliaDto Familia { get; set; } = new();
    public KitBensDto Bens { get; set; } = new();
    public KitSindicatoDto Sindicato { get; set; } = new();
    public List<KitAtribuicaoDto> Atribuicoes { get; set; } = new();
    public KitApoioDto Apoio { get; set; } = new();
}

/// <summary>Listas da escola para o formulário e para os PDFs.</summary>
public sealed class KitApoioDto
{
    public KitEscolaResumoDto Escola { get; set; } = new();
    public KitCabecalhoDto Cabecalho { get; set; } = new();
    public List<KitPeriodoDto> Periodos { get; set; } = new();
    public List<KitTurmaDto> Turmas { get; set; } = new();
    public List<KitDisciplinaDto> Disciplinas { get; set; } = new();
    public List<KitMateriaDto> Materias { get; set; } = new();
}

/// <summary>Resultado de uma tentativa de integração Kit Alegria -> hprof_cadastroprofessor.</summary>
public sealed class KitIntegracaoResultadoDto
{
    public int QuantidadeIntegrada { get; set; }
    public int QuantidadePendente { get; set; }
    public List<string> Avisos { get; set; } = new();
    /// <summary>Status de cada card (atribuicao), na mesma ordem em que o professor preencheu, pra tela
    /// marcar visualmente no grid-resumo o que ja foi lancado, o que ficou pendente e o que deu erro.</summary>
    public List<KitIntegracaoItemResultadoDto> Itens { get; set; } = new();
}

public sealed class KitIntegracaoItemResultadoDto
{
    /// <summary>Posicao do card na lista de atribuicoes (0-based), igual ao indice usado na tela.</summary>
    public int Indice { get; set; }
    public string? MateriaSigla { get; set; }
    /// <summary>"integrado" | "pendente" | "erro".</summary>
    public string Situacao { get; set; } = "";
    public string Mensagem { get; set; } = "";
}

/// <summary>Um registro da fila hprof_kit_integracaopendente (o que ficou represado pela trava do diretor).</summary>
public sealed class KitIntegracaoPendenteDto
{
    public long Id { get; set; }
    public int IdEscola { get; set; }
    public int AnoLetivo { get; set; }
    public string Periodo { get; set; } = "";
    public string NomeProfessor { get; set; } = "";
    public string? Modalidade { get; set; }
    public string? MateriaSigla { get; set; }
    public string? MateriaDescricao { get; set; }
    public int? QuantidadeAula { get; set; }
    public string? TurmasAtribuidas { get; set; }
    public string Situacao { get; set; } = "pendente";
    public DateTime AtualizadoEm { get; set; }
}

/// <summary>Estado da trava (hprof_kit_bloqueiointegracao) pra uma escola+ano+período.</summary>
public sealed class KitBloqueioDto
{
    public int Ano { get; set; }
    public string Periodo { get; set; } = "";
    public bool Bloqueado { get; set; }
}

public sealed class KitBloqueioPedido
{
    public int Ano { get; set; }
    public string Periodo { get; set; } = "";
    public bool Bloqueado { get; set; }
}

public sealed class KitSalvarResposta
{
    public bool Alterado { get; set; }
    public DateTime SalvoEm { get; set; }
    /// <summary>Ids dos itens das listas, na mesma ordem enviada (para os próximos salvamentos atualizarem e não duplicarem).</summary>
    public List<long> Ids { get; set; } = new();
}

// ============================== DOCUMENTOS ==============================

public sealed class KitDocumentoNovo
{
    public string Tipo { get; set; } = "";
    public long? IdAtribuicao { get; set; }
    public string NomeArquivo { get; set; } = "";
    public string PdfBase64 { get; set; } = "";
}

public sealed class KitDocumentosPedido
{
    public long? IdAssinatura { get; set; }
    public string? GeradoPor { get; set; }
    public string? Ip { get; set; }
    public List<KitDocumentoNovo> Documentos { get; set; } = new();
}

public sealed class KitDocumentoDto
{
    public long Id { get; set; }
    public string Tipo { get; set; } = "";
    public long? IdAtribuicao { get; set; }
    public string NomeArquivo { get; set; } = "";
    public DateTime GeradoEm { get; set; }
    public long? IdAssinatura { get; set; }
    public bool ComAssinatura => IdAssinatura is not null;
}

public sealed class KitArquivoDto
{
    public string NomeArquivo { get; set; } = "";
    public string Base64 { get; set; } = "";
    public string TipoConteudo { get; set; } = "application/pdf";
}

public sealed class KitAssinaturaPedido
{
    public int IdEscola { get; set; }
    public string ImagemBase64 { get; set; } = "";
    public string TipoConteudo { get; set; } = "image/png";
}

public sealed class KitAssinaturaDto
{
    public long Id { get; set; }
    public string ImagemBase64 { get; set; } = "";
    public string TipoConteudo { get; set; } = "";
}

public sealed class KitMensagem
{
    public KitMensagem(string mensagem) => Mensagem = mensagem;
    public string Mensagem { get; set; }
}

/// <summary>Erro de regra do Kit (vira 400 com a mensagem para a tela).</summary>
public sealed class KitRegraException : Exception
{
    public KitRegraException(string mensagem) : base(mensagem) { }
}
