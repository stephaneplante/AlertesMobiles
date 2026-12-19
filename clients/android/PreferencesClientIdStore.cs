using AlertesMobiles.Client.Application;
using AlertesMobiles.Client.Domain;

namespace AlertesMobiles.Client.Android;

public sealed class PreferencesClientIdStore : IClientIdStore
{
	private const string ClientIdKey = "client.id";

	public ClientId? GetClientId()
	{
		var value = Preferences.Default.Get(ClientIdKey, string.Empty);
		return ClientId.TryParse(value, out var clientId) ? clientId : null;
	}

	public void SaveClientId(ClientId clientId)
	{
		if (clientId.Value == Guid.Empty)
		{
			throw new ArgumentException("L’identifiant client ne peut pas être vide.", nameof(clientId));
		}

		Preferences.Default.Set(ClientIdKey, clientId.ToString());
	}
}
