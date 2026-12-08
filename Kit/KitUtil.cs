using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace API_HorarioProfessor.Kit;

/// <summary>Senha, normalizações e nomes de coluna do Kit Alegria.</summary>
public static class KitUtil
{
    private const int Iteracoes = 100_000;

    /// <summary>PBKDF2-SHA256 com sal aleatório: "pbkdf2-sha256$iteracoes$sal$hash".</summary>
    public static string GerarHash(string texto)
    {
        var sal = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(texto), sal, Iteracoes, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2-sha256${Iteracoes}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";
    }

    public static bool ConferirHash(string texto, string? guardado)
    {
        if (string.IsNullOrEmpty(guardado)) return false;
        var partes = guardado.Split('$');
        if (partes.Length != 4 || !int.TryParse(partes[1], out var iter)) return false;
        try
        {
            var sal = Convert.FromBase64String(partes[2]);
            var esperado = Convert.FromBase64String(partes[3]);
            var calculado = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(texto), sal, iter, HashAlgorithmName.SHA256, esperado.Length);
            return CryptographicOperations.FixedTimeEquals(calculado, esperado);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>RF só com dígitos (123.456.7 → 1234567).</summary>
    public static string SoDigitos(string? texto) => new((texto ?? "").Where(char.IsDigit).ToArray());

    /// <summary>RG só com letras e dígitos, maiúsculo.</summary>
    public static string NormalizarRg(string? rg) => new((rg ?? "").Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    /// <summary>Sem acento, maiúsculo, espaços simples ("Maria José da Silva" = "MARIA JOSE DA SILVA").</summary>
    public static string NormalizarNome(string? nome)
    {
        var decomposto = (nome ?? "").Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in decomposto)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        var semAcento = sb.ToString().Normalize(NormalizationForm.FormC).ToUpperInvariant();
        return string.Join(' ', semAcento.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Palavra-chave: sem espaços nas pontas, sem diferença de maiúscula e acento.</summary>
    public static string NormalizarPalavraChave(string? palavra) => NormalizarNome(palavra);

    /// <summary>PascalCase → snake_case (RgOrgaoUf → rg_orgao_uf).</summary>
    public static string Snake(string nome)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < nome.Length; i++)
        {
            var c = nome[i];
            if (char.IsUpper(c) && i > 0) sb.Append('_');
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }

    /// <summary>Propriedades simples de um DTO que viram colunas (sem Id e sem listas).</summary>
    public static PropertyInfo[] Colunas(Type tipo) =>
        tipo.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.CanWrite && p.Name != "Id" && Simples(p.PropertyType))
            .ToArray();

    private static bool Simples(Type t)
    {
        var b = Nullable.GetUnderlyingType(t) ?? t;
        return b == typeof(string) || b == typeof(int) || b == typeof(long) || b == typeof(bool) || b == typeof(DateTime) || b == typeof(decimal);
    }

    public static string Periodo(string? periodo)
    {
        var p = NormalizarNome(periodo);
        return p switch
        {
            "MANHA" => "Manha",
            "TARDE" => "Tarde",
            "NOITE" => "Noite",
            "INTEGRAL" => "Integral",
            _ => (periodo ?? "").Trim()
        };
    }
}
