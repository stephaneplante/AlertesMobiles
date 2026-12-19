using AlertesMobiles.Client.Domain;

namespace AlertesMobiles.Client.Application;

public interface IClientIdentity
{
    ClientId Id { get; }
}
