using System.Security.Claims;
using AddisEats.Api.Authorization;
using AddisEats.Api.Common;
using AddisEats.Api.Data;
using AddisEats.Api.Hubs;
using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AddisEats.Api.Tests;

public sealed class OrderHubTests
{
    [Fact]
    public async Task WatchJoinsTheOrderGroupForAnAuthorizedCustomer()
    {
        var order = new Order { Id = 91, CustomerId = 1 };
        var groups = new RecordingGroupManager();
        using ServiceProvider provider = CreateAuthorizationProvider();
        var hub = CreateHub(order, Customer(1), groups, provider);

        await hub.Watch(order.Id);

        Assert.Equal(new[] { ("connection-1", "order-91") }, groups.Added);
    }

    [Fact]
    public async Task WatchRefusesAnotherCustomersOrderWithoutJoiningItsGroup()
    {
        var order = new Order { Id = 91, CustomerId = 1 };
        var groups = new RecordingGroupManager();
        using ServiceProvider provider = CreateAuthorizationProvider();
        var hub = CreateHub(order, Customer(2), groups, provider);

        HubException exception = await Assert.ThrowsAsync<HubException>(() => hub.Watch(order.Id));

        Assert.Equal("Not permitted.", exception.Message);
        Assert.Empty(groups.Added);
    }

    [Fact]
    public async Task WatchRefusesAnAnonymousCaller()
    {
        var order = new Order { Id = 91, CustomerId = 1 };
        var groups = new RecordingGroupManager();
        using ServiceProvider provider = CreateAuthorizationProvider();
        var hub = CreateHub(order, new ClaimsPrincipal(new ClaimsIdentity()), groups, provider);

        await Assert.ThrowsAsync<HubException>(() => hub.Watch(order.Id));

        Assert.Empty(groups.Added);
    }

    private static ServiceProvider CreateAuthorizationProvider()
        => new ServiceCollection()
            .AddLogging()
            .AddAuthorizationCore()
            .AddSingleton(new InMemoryDb())
            .AddSingleton<IAuthorizationHandler, OrderReadHandler>()
            .BuildServiceProvider();

    private static OrderHub CreateHub(
        Order order,
        ClaimsPrincipal user,
        RecordingGroupManager groups,
        ServiceProvider provider)
    {
        var hub = new OrderHub(new StubOrderService(order), provider.GetRequiredService<IAuthorizationService>())
        {
            Context = new TestHubCallerContext(user),
            Groups = groups
        };
        return hub;
    }

    private static ClaimsPrincipal Customer(int id)
        => new(new ClaimsIdentity(
        [
            new Claim("sub", id.ToString()),
            new Claim("role", "Customer")
        ],
        "test",
        "name",
        "role"));

    private sealed class RecordingGroupManager : IGroupManager
    {
        public List<(string ConnectionId, string GroupName)> Added { get; } = [];

        public Task AddToGroupAsync(
            string connectionId,
            string groupName,
            CancellationToken cancellationToken = default)
        {
            Added.Add((connectionId, groupName));
            return Task.CompletedTask;
        }

        public Task RemoveFromGroupAsync(
            string connectionId,
            string groupName,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class TestHubCallerContext(ClaimsPrincipal user) : HubCallerContext
    {
        public override string ConnectionId => "connection-1";
        public override string? UserIdentifier => user.FindFirstValue("sub");
        public override ClaimsPrincipal User => user;
        public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();
        public override IFeatureCollection Features { get; } = new FeatureCollection();
        public override CancellationToken ConnectionAborted => CancellationToken.None;
        public override void Abort() { }
    }

    private sealed class StubOrderService(Order order) : IOrderService
    {
        public Result<Order> GetById(int id)
            => id == order.Id
                ? Result<Order>.Ok(order)
                : Result<Order>.Fail("ORDER_NOT_FOUND", "Not found.", StatusCodes.Status404NotFound);

        public Task<Result<Order>> PlaceAsync(CreateOrderRequest request, int customerId)
            => Task.FromResult(NotSupported());

        public Task<Result<Order>> UpdateStatusAsync(int id, OrderStatus status)
            => Task.FromResult(NotSupported());

        public Task<Result<Order>> AssignCourierAsync(int id, int courierUserId)
            => Task.FromResult(NotSupported());

        public bool SetConfirmationPhoto(int id, PhotoMetadata photo, out PhotoMetadata? previous)
        {
            previous = null;
            return false;
        }

        private static Result<Order> NotSupported()
            => Result<Order>.Fail("NOT_SUPPORTED", "Not supported in this test.", StatusCodes.Status501NotImplemented);
    }
}
