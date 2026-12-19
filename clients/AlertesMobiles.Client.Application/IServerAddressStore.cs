namespace AlertesMobiles.Client.Application;

public interface IServerAddressStore
{
    string? GetAddress();

    void SaveAddress(string address);
}
