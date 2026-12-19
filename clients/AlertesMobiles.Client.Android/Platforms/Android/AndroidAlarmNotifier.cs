using Android.App;
using Android.Content;
using Android.Media;
using AlertesMobiles.Client.Application;
using AlertesMobiles.Client.Domain;

namespace AlertesMobiles.Client.Android;

public sealed class AndroidAlarmNotifier : IAlarmNotifier
{
    private const string ChannelId = "alarm-alerts";
    private readonly Context _context = global::Android.App.Application.Context;
    private readonly NotificationManager _notificationManager;
    private int _notificationId;

    public AndroidAlarmNotifier()
    {
        _notificationManager = (NotificationManager?)_context.GetSystemService(Context.NotificationService)
            ?? throw new InvalidOperationException("Le gestionnaire de notifications Android est indisponible.");

        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            var channel = new NotificationChannel(
                ChannelId,
                "Alarmes",
                NotificationImportance.High)
            {
                Description = "Alertes reçues par le client."
            };
            channel.EnableVibration(true);
            channel.SetVibrationPattern([0, 500, 250, 500]);
            var audioAttributesBuilder = new AudioAttributes.Builder();
            audioAttributesBuilder.SetUsage(AudioUsageKind.Notification);
            var audioAttributes = audioAttributesBuilder.Build()
                ?? throw new InvalidOperationException("Les attributs audio Android sont indisponibles.");
            channel.SetSound(
                RingtoneManager.GetDefaultUri(RingtoneType.Notification),
                audioAttributes);
            _notificationManager.CreateNotificationChannel(channel);
        }
    }

    public async Task<bool> RequestPermissionAsync()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            return true;
        }

        var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
        if (status != PermissionStatus.Granted)
        {
            status = await Permissions.RequestAsync<Permissions.PostNotifications>();
        }

        return status == PermissionStatus.Granted;
    }

    public bool Notify(Alarme alarm)
    {
        ArgumentNullException.ThrowIfNull(alarm);

        if (OperatingSystem.IsAndroidVersionAtLeast(33) &&
            _context.CheckSelfPermission(global::Android.Manifest.Permission.PostNotifications) !=
            global::Android.Content.PM.Permission.Granted)
        {
            return false;
        }

        var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Notification.Builder(_context, ChannelId)
            : new Notification.Builder(_context);
        if (!OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            builder.SetSound(RingtoneManager.GetDefaultUri(RingtoneType.Notification));
            builder.SetVibrate([0, 500, 250, 500]);
        }

        var notification = builder
            .SetSmallIcon(_context.ApplicationInfo!.Icon)
            .SetContentTitle("Nouvelle alarme")
            .SetContentText(alarm.Message)
            .SetStyle(new Notification.BigTextStyle().BigText(alarm.Message))
            .SetAutoCancel(true)
            .Build();

        _notificationManager.Notify(Interlocked.Increment(ref _notificationId), notification);
        return true;
    }
}
