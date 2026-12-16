using System.ComponentModel.DataAnnotations;

namespace Serveur.Domain.Entities;

/// <summary>
/// Représente une alarme émise par un client.
/// </summary>
public class Alarm
{
    public const int MaximumMessageLength = 500;

    /// <summary>
    /// L'identifiant unique du client émetteur. Utilisé pour l'exclusion.
    /// </summary>
    [Required]
    public Guid ClientId { get; set; }

    /// <summary>
    /// Le message de l'alarme. Doit être non vide.
    /// </summary>

    [Required, MinLength(1), MaxLength(MaximumMessageLength)]
    public string Message { get; set; } = string.Empty;
}
