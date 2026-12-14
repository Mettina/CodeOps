using AddisEats.Api.Common;
using System.Text;
using System.Security.Cryptography;

namespace AddisEats.Api.Notifications;

public sealed class FileEmailSender : IEmailSender
{
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<FileEmailSender> _log;

    public FileEmailSender(IWebHostEnvironment environment, ILogger<FileEmailSender> log)
    {
        _environment = environment;
        _log = log;
    }

    public async Task<Result<string>> SendAsync(EmailMessage message, CancellationToken ct)
    {
        string outbox = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "outbox"));
        Directory.CreateDirectory(outbox);
        string messageId = $"eml-{IdempotencyFileName(message.IdempotencyKey)}";
        string path = Path.Combine(outbox, $"{messageId}.eml");
        if (File.Exists(path))
            return Result<string>.Ok(messageId);

        var eml = new StringBuilder()
            .AppendLine($"To: {NotificationFormatting.StripControlCharacters(message.To)}")
            .AppendLine("From: Addis Eats <notifications@example.com>")
            .AppendLine($"Subject: {NotificationFormatting.StripControlCharacters(message.Subject)}")
            .AppendLine("MIME-Version: 1.0")
            .AppendLine("Content-Type: multipart/alternative; boundary=\"addis-eats-boundary\"")
            .AppendLine()
            .AppendLine("--addis-eats-boundary")
            .AppendLine("Content-Type: text/plain; charset=utf-8")
            .AppendLine()
            .AppendLine(message.TextBody)
            .AppendLine("--addis-eats-boundary")
            .AppendLine("Content-Type: text/html; charset=utf-8")
            .AppendLine()
            .AppendLine(message.HtmlBody)
            .AppendLine("--addis-eats-boundary--");

        string temporaryPath = Path.Combine(outbox, $"{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllTextAsync(temporaryPath, eml.ToString(), ct);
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
        _log.LogInformation("Wrote development notification {MessageId} to the outbox", messageId);
        return Result<string>.Ok(messageId);
    }

    private static string IdempotencyFileName(string key)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant();
}
