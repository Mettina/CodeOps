using AddisEats.Api.Common;
using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;

namespace AddisEats.Api.Services;

public interface IOrderService
{
    Task<Result<Order>> PlaceAsync(CreateOrderRequest request, int customerId);
    Result<Order> GetById(int id);
    Task<Result<Order>> UpdateStatusAsync(int id, OrderStatus status);
    Task<Result<Order>> AssignCourierAsync(int id, int courierUserId);
    bool SetConfirmationPhoto(int id, PhotoMetadata photo, out PhotoMetadata? previous);
}
