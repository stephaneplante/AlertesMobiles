namespace Serveur.Application.Tests;

public class AlarmServiceTests
{
    private readonly Mock<IConnectionManager> _mockConnectionManager;
    private readonly AlarmService _alarmService;

    public AlarmServiceTests()
    {
        // Setup des dépendances (mocks)
        _mockConnectionManager = new Mock<IConnectionManager>();
        _alarmService = new AlarmService(_mockConnectionManager.Object);
    }

    [Fact]
    public async Task PostAlarm_ShouldPushAlarmToAllClientsExceptSender()
    {
        // Arrange
        var senderId = Guid.NewGuid().ToString();
        var message = "Test Alarm";
        var alarmDto = new AlarmRequestDto { ClientId = senderId, Message = message };

        // Simuler l'existence de 3 autres clients connectés
        var otherClientIds = new List<string> { "uuid1", "uuid2", "uuid3" };
        _mockConnectionManager.Setup(m => m.GetAllActiveClients())
                             .ReturnsAsync([.. otherClientIds, senderId]);

        // Mettre en place la méthode pour simuler l'envoi de l'alarme
        _mockConnectionManager.Setup(m => m.PushAlarm(It.IsAny<string>(), It.IsAny<string>()))
                             .Returns(Task.CompletedTask);

        // Act
        var result = await _alarmService.EmitAlarm(alarmDto);

        // Assert
        Assert.Equal(3, result.RecipientCount);

        // Vérifier que la méthode PushAlarm a été appelée EXACTEMENT 3 fois
        _mockConnectionManager.Verify(m => m.PushAlarm(
            It.Is<string>(id => !id.Equals(senderId)),
            It.IsAny<string>()),
            Times.Exactly(3));
    }

    [Fact]
    public async Task PostAlarm_ShouldReturnZeroRecipientsIfOnlySenderIsConnected()
    {
        // Arrange
        var senderId = Guid.NewGuid().ToString();
        var message = "Only Me";
        var alarmDto = new AlarmRequestDto { ClientId = senderId, Message = message };

        // Simuler l'existence du client émetteur uniquement
        _mockConnectionManager.Setup(m => m.GetAllActiveClients())
                             .ReturnsAsync([senderId]);

        // Act
        var result = await _alarmService.EmitAlarm(alarmDto);

        // Assert
        Assert.Equal(0, result.RecipientCount);
    }

    [Theory]
#pragma warning disable xUnit1012 // Null should only be used for nullable parameters
    [InlineData(null, "Test")]
    [InlineData("uuid1", null)]
#pragma warning restore xUnit1012 // Null should only be used for nullable parameters
    [InlineData("", "Test")]
    public async Task PostAlarm_ShouldReturnBadRequestIfMessageOrClientIdIsMissing(string clientId, string message)
    {
        // Arrange
        var invalidDto = new AlarmRequestDto { ClientId = clientId, Message = message };

        // Act & Assert
        // On teste ici que l'exception ou le résultat d'erreur est généré.
        await Assert.ThrowsAsync<ValidationException>(() => _alarmService.EmitAlarm(invalidDto));
    }
}

// NOTE: Ces classes (AlarmRequestDto, ValidationException, IConnectionManager, AlarmService)
// doivent être définies dans les couches Domain et Application respectives.
public class AlarmRequestDto {
    public string ClientId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class ValidationException : Exception
{
    public ValidationException(string message) : base(message) { }
}

// Interfaces et implémentations (à définir dans les fichiers correspondants)
public interface IConnectionManager
{
    Task<IEnumerable<string>> GetAllActiveClients();
    Task PushAlarm(string clientId, string alarmPayload);
}

// Cette classe représente la logique métier de l'Application
public class AlarmService
{
    private readonly IConnectionManager _connectionManager;

    public AlarmService(IConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task<AlarmResponseDto> EmitAlarm(AlarmRequestDto alarmDto)
    {
        // Validation (Répond au critère d'acceptation #31)
        if (string.IsNullOrWhiteSpace(alarmDto.ClientId) || string.IsNullOrWhiteSpace(alarmDto.Message))
        {
            throw new ValidationException("Both ClientId and Message must be provided.");
        }

        // 1. Obtenir tous les clients
        var allClients = (await _connectionManager.GetAllActiveClients()).ToList();

        // 2. Filtrer l'émetteur
        var recipients = allClients.Where(id => !id.Equals(alarmDto.ClientId)).ToList();

        // 3. Préparer le payload (dépend du format-sse.md)
        var alarmPayload = $"data: {alarmDto.Message}\n\r\n"; // Simplification

        // 4. Envoyer l'alarme
        foreach (var recipientId in recipients)
        {
            await _connectionManager.PushAlarm(recipientId, alarmPayload);
        }

        // 5. Retourner le nombre de destinataires (Répond au critère d'acceptation #29)
        return new AlarmResponseDto { RecipientCount = recipients.Count };
    }
}

public class AlarmResponseDto {
    public int RecipientCount { get; set; }
}