using AlertesMobiles.Client.Domain;

namespace AlertesMobiles.Client.Application;

public interface IClientIdStore
{
    ClientId? GetClientId();

    void SaveClientId(ClientId clientId);
}
