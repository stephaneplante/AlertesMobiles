using System.ComponentModel.DataAnnotations;
using Serveur.Domain.Entities;

namespace Serveur.Domain.Tests;

public class AlarmTests
{
    [Fact]
    public void Message_AtMaximumLength_IsValid()
    {
        var alarm = new Alarm
        {
            ClientId = Guid.NewGuid(),
            Message = new string('a', Alarm.MaximumMessageLength)
        };

        var validationResults = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            alarm,
            new ValidationContext(alarm),
            validationResults,
            validateAllProperties: true);

        Assert.True(isValid);
    }

    [Fact]
    public void Message_OverMaximumLength_IsInvalid()
    {
        var alarm = new Alarm
        {
            ClientId = Guid.NewGuid(),
            Message = new string('a', Alarm.MaximumMessageLength + 1)
        };

        var validationResults = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            alarm,
            new ValidationContext(alarm),
            validationResults,
            validateAllProperties: true);

        Assert.False(isValid);
    }
}
