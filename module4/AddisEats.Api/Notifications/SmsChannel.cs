using AddisEats.Api.Common;
using System.Security.Cryptography;
using System.Text;

namespace AddisEats.Api.Notifications;

public sealed class SmsChannel : INotificationChannel
{
    private readonly IWebHostEnvironment _environment;

    public SmsChannel(IWebHostEnvironment environment) => _environment = environment;

    public string Name => "sms";
    public bool CanHandle(Recipient recipient) => !string.IsNullOrWhiteSpace(recipient.Mobile);

    public async Task<Result<string>> SendAsync(Notification notification, CancellationToken ct)
    {
        string mobile = NotificationFormatting.NormalizeEthiopianMobile(notification.Recipient.Mobile);
        if (string.IsNullOrWhiteSpace(mobile))
            return Result<string>.Fail("SMS_INVALID_NUMBER", "SMS recipient is invalid.", 400);

        string outbox = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "outbox"));
        Directory.CreateDirectory(outbox);
        string messageId = $"sms-{IdempotencyFileName(notification.IdempotencyKey)}";
        string path = Path.Combine(outbox, $"{messageId}.sms");
        if (File.Exists(path))
            return Result<string>.Ok(messageId);

        string temporaryPath = Path.Combine(outbox, $"{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllTextAsync(
                temporaryPath,
                $"To: {mobile}{Environment.NewLine}{NotificationFormatting.StripControlCharacters(notification.TextBody)}",
                ct);
            try
            {
                File.Move(temporaryPath, path);
            }
            catch (IOException) when (File.Exists(path))
            {
                File.Delete(temporaryPath);
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
        return Result<string>.Ok(messageId);
    }

    private static string IdempotencyFileName(string key)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant();
}
