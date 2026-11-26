namespace Esportify.Api.Services;

/// <summary>Regroupe les options de configuration du transport SMTP.</summary>
public sealed class EmailSmtpOptions
{
    /// <summary>Propriété Host de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string Host { get; set; } = string.Empty;
    /// <summary>Propriété Port de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int Port { get; set; } = 587;
    /// <summary>Propriété UserName de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string? UserName { get; set; }
    /// <summary>Propriété Password de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string? Password { get; set; }
    /// <summary>Propriété FromAddress de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string FromAddress { get; set; } = string.Empty;
    /// <summary>Propriété FromName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string FromName { get; set; } = "Esportify+";
    /// <summary>Propriété UseSsl de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool UseSsl { get; set; }
}