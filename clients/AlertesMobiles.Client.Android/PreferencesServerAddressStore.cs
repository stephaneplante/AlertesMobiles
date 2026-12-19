using AlertesMobiles.Client.Application;

namespace AlertesMobiles.Client.Android;

public sealed class PreferencesServerAddressStore : IServerAddressStore
{
	private const string AddressKey = "server.address";

	public string? GetAddress()
	{
		var address = Preferences.Default.Get(AddressKey, string.Empty);
		return string.IsNullOrEmpty(address) ? null : address;
	}

	public void SaveAddress(string address)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(address);
		Preferences.Default.Set(AddressKey, address);
	}
}
