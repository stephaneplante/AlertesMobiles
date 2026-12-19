namespace AlertesMobiles.Client.Application;

internal static class ServerAddressValidator
{
    public static bool TryParse(string? value, out Uri? address, out string error)
    {
        address = null;
        if (string.IsNullOrWhiteSpace(value))
        {
            error = "Saisissez l’adresse du serveur, par exemple http://192.168.1.50:5000.";
            return false;
        }

        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var parsed)
            || string.IsNullOrWhiteSpace(parsed.Host))
        {
            error = "L’adresse doit être une URL complète, par exemple http://192.168.1.50:5000.";
            return false;
        }

        if (parsed.Scheme is not ("http" or "https"))
        {
            error = "L’adresse du serveur doit utiliser le schéma http ou https, par exemple http://192.168.1.50:5000.";
            return false;
        }

        if (parsed.AbsolutePath != "/" || parsed.Query.Length > 0 || parsed.Fragment.Length > 0
            || parsed.UserInfo.Length > 0)
        {
            error = "Saisissez uniquement l’adresse de base du serveur, sans chemin ni identifiants, par exemple http://192.168.1.50:5000.";
            return false;
        }

        address = new Uri(parsed.GetLeftPart(UriPartial.Authority) + "/", UriKind.Absolute);
        error = string.Empty;
        return true;
    }
}
