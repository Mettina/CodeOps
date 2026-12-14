using AddisEats.Api.Auth;
using AddisEats.Api.Common;
using AddisEats.Api.Data;
using AddisEats.Api.Events;
using AddisEats.Api.Jobs;
using AddisEats.Api.Models;
using AddisEats.Api.Notifications;
using AddisEats.Api.Services;
using AddisEats.Api.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AddisEats.Api.Tests;

public sealed class BackgroundJobTests
{
    [Fact]
    public async Task BoundedQueueAppliesBackpressureWhenFull()
    {
        var queue = new OrderEventBus();
        for (int i = 0; i < OrderEventBus.Capacity; i++)
            await queue.EnqueueAsync(new SweepOrphanedFilesJob());

        ValueTask pendingWrite = queue.EnqueueAsync(new SweepOrphanedFilesJob());
        Assert.False(pendingWrite.IsCompleted);

        Assert.True(queue.Reader.TryRead(out _));
        await pendingWrite;
        Assert.Equal(OrderEventBus.Capacity, queue.Reader.Count);
    }

    [Fact]
    public void DigestSchedulerTargetsNinePmAddisTime()
    {
        DateTimeOffset beforeNinePmUtc = new(2026, 12, 14, 17, 59, 0, TimeSpan.Zero);
        DateTimeOffset atNinePmUtc = new(2026, 12, 14, 18, 0, 0, TimeSpan.Zero);

        Assert.Equal(
            new DateTimeOffset(2026, 12, 14, 18, 0, 0, TimeSpan.Zero),
            RestaurantDailyDigestScheduler.GetNextRunUtc(beforeNinePmUtc));
        Assert.Equal(
            new DateTimeOffset(2026, 12, 15, 18, 0, 0, TimeSpan.Zero),
            RestaurantDailyDigestScheduler.GetNextRunUtc(atNinePmUtc));
    }

    [Fact]
    public void SingletonCounterKeepsFiftyConcurrentIncrements()
    {
        var counter = new ConcurrentRequestCounter();

        Parallel.For(0, 50, _ => counter.Increment());

        Assert.Equal(50, counter.Current);
    }

    [Fact]
    public async Task DailyDigestUsesTheAddisCalendarDayAndTotals()
    {
        var database = new InMemoryDb();
        var orders = new OrderStore();
        orders.Add(
            1, 1, "Bole", "0911111111",
            [new OrderLine(1, "Doro Wat", 1, 450m)],
            450m, 60m, null,
            new DateTime(2026, 12, 14, 20, 59, 0, DateTimeKind.Utc));
        orders.Add(
            1, 1, "Bole", "0911111111",
            [new OrderLine(1, "Doro Wat", 1, 900m)],
            900m, 60m, null,
            new DateTime(2026, 12, 14, 21, 0, 0, DateTimeKind.Utc));
        var channel = new CapturingEmailChannel();
        string contentRoot = Path.Combine(Path.GetTempPath(), $"AddisEatsTests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(contentRoot);
        using var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<INotificationChannel>(channel)
            .AddSingleton<NotificationPreferenceStore>()
            .AddSingleton(new NotificationDeadLetterStore(new TestWebHostEnvironment(contentRoot)))
            .AddSingleton<NotificationDispatcher>()
            .BuildServiceProvider();
        var handler = new RestaurantDailyDigestHandler(
            database,
            orders,
            new AuthStore(),
            services.GetRequiredService<NotificationDispatcher>(),
            NullLogger<RestaurantDailyDigestHandler>.Instance);

        try
        {
            await handler.SendAsync(new DateOnly(2026, 12, 14), CancellationToken.None);

            Notification digest = Assert.Single(channel.Sent);
            Assert.Contains("Orders: 1", digest.TextBody);
            Assert.Contains("Order total: 510.00 ETB", digest.TextBody);
        }
        finally
        {
            Directory.Delete(contentRoot, recursive: true);
        }
    }

    [Fact]
    public async Task OrphanSweepPreservesReferencedAndRecentFiles()
    {
        var database = new InMemoryDb();
        var orders = new OrderStore();
        string menuPhoto = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.jpg";
        string confirmationPhoto = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb.png";
        database.SetMenuItemPhoto(1, new PhotoMetadata(menuPhoto, "menu.jpg", "image/jpeg"), out _);
        Order order = orders.Add(
            1,
            1,
            "Bole",
            "0911111111",
            [new OrderLine(1, "Doro Wat", 1, 450m)],
            450m,
            60m,
            null,
            DateTime.UtcNow);
        orders.SetConfirmationPhoto(
            order.Id,
            new PhotoMetadata(confirmationPhoto, "delivery.png", "image/png"),
            out _);

        string staleOrphan = "cccccccccccccccccccccccccccccccc.tmp";
        string recentOrphan = "dddddddddddddddddddddddddddddddd.webp";
        var storage = new FakeFileStorage(
        [
            new StoredFileInfo(menuPhoto, DateTime.UtcNow.AddHours(-2)),
            new StoredFileInfo(confirmationPhoto, DateTime.UtcNow.AddHours(-2)),
            new StoredFileInfo(staleOrphan, DateTime.UtcNow.AddHours(-2)),
            new StoredFileInfo(recentOrphan, DateTime.UtcNow.AddMinutes(-10))
        ]);
        var handler = new OrphanedFileSweepHandler(
            storage,
            database,
            orders,
            NullLogger<OrphanedFileSweepHandler>.Instance);

        int deleted = await handler.SweepAsync(CancellationToken.None);

        Assert.Equal(1, deleted);
        Assert.Equal(new[] { staleOrphan }, storage.Deleted);
    }

    [Fact]
    public async Task WorkerDrainsAcceptedJobsOnGracefulStop()
    {
        string orphan = "cccccccccccccccccccccccccccccccc.tmp";
        var storage = new FakeFileStorage(
        [
            new StoredFileInfo(orphan, DateTime.UtcNow.AddHours(-2))
        ]);
        var queue = new OrderEventBus();
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IFileStorage>(storage)
            .AddSingleton<InMemoryDb>()
            .AddSingleton<OrderStore>()
            .AddScoped<OrphanedFileSweepHandler>()
            .BuildServiceProvider();
        string contentRoot = Path.Combine(Path.GetTempPath(), $"AddisEatsTests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(contentRoot);

        var worker = new NotificationWorker(
            queue,
            services.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<NotificationWorker>.Instance,
            new NotificationDeadLetterStore(new TestWebHostEnvironment(contentRoot)),
            new ComplaintStore());

        try
        {
            await worker.StartAsync(CancellationToken.None);
            await queue.EnqueueAsync(new SweepOrphanedFilesJob());
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await worker.StopAsync(timeout.Token);

            Assert.Equal(new[] { orphan }, storage.Deleted);
        }
        finally
        {
            worker.Dispose();
            services.Dispose();
            Directory.Delete(contentRoot, recursive: true);
        }
    }

    private sealed class FakeFileStorage(IReadOnlyList<StoredFileInfo> files) : IFileStorage
    {
        public List<string> Deleted { get; } = [];

        public Task SaveAsync(Stream content, string storedName, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<Stream?> OpenAsync(string storedName, CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task DeleteAsync(string storedName, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Deleted.Add(storedName);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<StoredFileInfo>> ListStoredFilesAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(files);
        }
    }

    private sealed class TestWebHostEnvironment(string contentRoot) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = nameof(BackgroundJobTests);
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = contentRoot;
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = contentRoot;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class CapturingEmailChannel : INotificationChannel
    {
        public List<Notification> Sent { get; } = [];
        public string Name => "email";

        public bool CanHandle(Recipient recipient)
            => !string.IsNullOrWhiteSpace(recipient.Email);

        public Task<Result<string>> SendAsync(Notification notification, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Sent.Add(notification);
            return Task.FromResult(Result<string>.Ok("accepted"));
        }
    }
}
