using Serveur.Domain.Entities;

namespace Serveur.Application;

/// <summary>
/// Contrat pour la logique métier de diffusion des alarmes.
/// </summary>
public interface IAlarmeService
{
    /// <summary>
    /// Émet une alarme et la pousse à tous les clients connectés, sauf l'émetteur.
    /// </summary>
    /// <param name="alarme">L'objet Alarme contenant l'émetteur et le message.</param>
    /// <returns>Le nombre de destinataires qui ont reçu l'alarme.</returns>
    int EmitAlarm(Alarme alarme);
}