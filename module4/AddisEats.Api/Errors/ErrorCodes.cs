namespace AddisEats.Api.Errors;

public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string RestaurantNotFound = "RESTAURANT_NOT_FOUND";
    public const string OrderNotFound = "ORDER_NOT_FOUND";
    public const string MenuItemNotFound = "MENU_ITEM_NOT_FOUND";
    public const string OrderAlreadyFinalized = "ORDER_ALREADY_FINALIZED";
    public const string AmountInvalid = "AMOUNT_INVALID";
    public const string RestaurantClosed = "RESTAURANT_CLOSED";
    public const string MenuItemNotInRestaurant = "MENU_ITEM_NOT_IN_RESTAURANT";
    public const string PaymentDeclined = "PAYMENT_DECLINED";
    public const string RouteNotFound = "ROUTE_NOT_FOUND";
    public const string ApiKeyRequired = "API_KEY_REQUIRED";
    public const string Forbidden = "FORBIDDEN";
    public const string InternalError = "INTERNAL_ERROR";
}
