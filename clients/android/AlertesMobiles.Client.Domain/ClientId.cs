namespace AlertesMobiles.Client.Domain;

public readonly record struct ClientId(Guid Value)
{
    public static ClientId New() => new(Guid.NewGuid());

    public static bool TryParse(string? value, out ClientId clientId)
    {
        if (Guid.TryParse(value, out var guid) && guid != Guid.Empty)
        {
            clientId = new ClientId(guid);
            return true;
        }

        clientId = default;
        return false;
    }

    public override string ToString() => Value.ToString("D");
}
