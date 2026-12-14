using AddisEats.Api.Common;
using AddisEats.Api.Notifications;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AddisEats.Api.Tests;

public sealed class NotificationTests
{
    [Fact]
    public void TemplateEncodesHtmlValuesAndFormatsAddisAmountsAndTimes()
    {
        var renderer = new TemplateEmailRenderer(Path.Combine(AppContext.BaseDirectory, "Templates"));
        string customerName = "<script>alert(1)</script>";
        var bodies = renderer.RenderOrderConfirmed(
            customerName,
            "AE-2026-0091",
            "Abay Grill",
            "Bole",
            NotificationFormatting.FormatEtb(530.5m),
            NotificationFormatting.FormatAddisTime(
                new DateTime(2026, 12, 13, 16, 40, 0, DateTimeKind.Utc)));

        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", bodies.HtmlBody);
        Assert.DoesNotContain("<script>", bodies.HtmlBody);
        Assert.DoesNotContain("alert(1)", bodies.TextBody);
        Assert.DoesNotContain("<script>", bodies.TextBody);
        Assert.DoesNotContain("&lt;script&gt;", bodies.TextBody);
        Assert.Contains("530.50 ETB", bodies.TextBody);
        Assert.Contains("19:40, 13 December 2026", bodies.TextBody);
    }

    [Fact]
    public async Task DispatcherRetriesTransientFailuresAndDeduplicatesCompletedNotification()
    {
        string root = CreateTempDirectory();
        try
        {
            var environment = new TestWebHostEnvironment(root);
            var channel = new FakeChannel(failAttempts: 2, failureStatus: 503, throwTimeout: true);
            using ServiceProvider provider = CreateProvider(environment, channel);
            var dispatcher = provider.GetRequiredService<NotificationDispatcher>();
            var notification = CreateNotification("OrderPlaced", "retry-once");

            await dispatcher.DispatchAsync(notification, CancellationToken.None);
            await dispatcher.DispatchAsync(notification, CancellationToken.None);

            Assert.Equal(3, channel.Attempts);
            Assert.Empty(provider.GetRequiredService<NotificationDeadLetterStore>().GetAll());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task DispatcherDoesNotRetryNonRetryableFailuresAndPersistsDeadLetter()
    {
        string root = CreateTempDirectory();
        try
        {
            var environment = new TestWebHostEnvironment(root);
            var channel = new FakeChannel(failAttempts: int.MaxValue, failureStatus: 400);
            using ServiceProvider provider = CreateProvider(environment, channel);
            var dispatcher = provider.GetRequiredService<NotificationDispatcher>();

            await dispatcher.DispatchAsync(CreateNotification("CourierAssigned", "bad-address"), CancellationToken.None);

            Assert.Equal(1, channel.Attempts);
            Assert.Single(provider.GetRequiredService<NotificationDeadLetterStore>().GetAll());
            Assert.True(File.Exists(Path.Combine(root, "outbox", "dead-letters.jsonl")));
            var restored = new NotificationDeadLetterStore(environment);
            Assert.Single(restored.GetAll());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task DispatcherStopsAfterFiveTransientAttempts()
    {
        string root = CreateTempDirectory();
        try
        {
            var environment = new TestWebHostEnvironment(root);
            var channel = new FakeChannel(failAttempts: int.MaxValue, failureStatus: 503);
            using ServiceProvider provider = CreateProvider(environment, channel);

            await provider.GetRequiredService<NotificationDispatcher>()
                .DispatchAsync(CreateNotification("OrderPlaced", "five-attempt-cap"), CancellationToken.None);

            Assert.Equal(5, channel.Attempts);
            Assert.Single(provider.GetRequiredService<NotificationDeadLetterStore>().GetAll());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task FileSenderUsesIdempotencyKeyForStableSingleOutput()
    {
        string root = CreateTempDirectory();
        try
        {
            var sender = new FileEmailSender(
                new TestWebHostEnvironment(root),
                NullLogger<FileEmailSender>.Instance);
            var message = new EmailMessage(
                "test@example.com",
                "Order update",
                "<p>Body</p>",
                "Body",
                "order:91:customer");

            Result<string> first = await sender.SendAsync(message, CancellationToken.None);
            Result<string> second = await sender.SendAsync(message, CancellationToken.None);

            Assert.Equal(first.Value, second.Value);
            Assert.Single(Directory.GetFiles(Path.Combine(root, "outbox"), "*.eml"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task PreferencesSuppressOptionalChannelsButNotTransactionalMessages()
    {
        string root = CreateTempDirectory();
        try
        {
            var environment = new TestWebHostEnvironment(root);
            var channel = new FakeChannel();
            using ServiceProvider provider = CreateProvider(environment, channel);
            NotificationPreferenceStore preferences =
                provider.GetRequiredService<NotificationPreferenceStore>();
            preferences.Set(42, "CourierAssigned", new SetNotificationPreferenceRequest(true, false));
            NotificationDispatcher dispatcher = provider.GetRequiredService<NotificationDispatcher>();

            await dispatcher.DispatchAsync(
                CreateNotification("CourierAssigned", "optional") with { PreferenceKind = "CourierAssigned" },
                CancellationToken.None);
            await dispatcher.DispatchAsync(CreateNotification("OrderPlaced", "required"), CancellationToken.None);

            Assert.Equal(1, channel.Attempts);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static ServiceProvider CreateProvider(TestWebHostEnvironment environment, FakeChannel channel)
        => new ServiceCollection()
            .AddLogging()
            .AddSingleton<IWebHostEnvironment>(environment)
            .AddSingleton(channel)
            .AddSingleton<INotificationChannel>(channel)
            .AddSingleton<NotificationDeadLetterStore>()
            .AddSingleton<NotificationPreferenceStore>()
            .AddSingleton<NotificationDispatcher>()
            .BuildServiceProvider();

    private static Notification CreateNotification(string kind, string key)
        => new(
            kind,
            new Recipient(42, "Example User", "user@example.com", "0911111111"),
            "Order update",
            "Order update",
            key,
            "<p>Order update</p>",
            "test-correlation",
            "sms");

    private static string CreateTempDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), $"AddisEats.NotificationTests.{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed class FakeChannel(
        int failAttempts = 0,
        int failureStatus = 503,
        bool throwTimeout = false) : INotificationChannel
    {
        public int Attempts { get; private set; }
        public string Name => "sms";
        public bool CanHandle(Recipient recipient) => true;

        public Task<Result<string>> SendAsync(Notification notification, CancellationToken ct)
        {
            Attempts++;
            if (throwTimeout && Attempts <= failAttempts)
                throw new TimeoutException("Simulated transient timeout.");

            Result<string> result = Attempts <= failAttempts
                ? Result<string>.Fail("TEST_FAILURE", "Transient test failure.", failureStatus)
                : Result<string>.Ok("fake-provider-id");
            return Task.FromResult(result);
        }
    }

    private sealed class TestWebHostEnvironment(string root) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "AddisEats.Api.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = root;
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
