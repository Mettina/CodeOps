namespace AddisEats.Api.Errors;

public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string RestaurantNotFound = "RESTAURANT_NOT_FOUND";
    public const string OrderNotFound = "ORDER_NOT_FOUND";
    public const string MenuItemNotFound = "MENU_ITEM_NOT_FOUND";
    public const string OrderAlreadyFinalized = "ORDER_ALREADY_FINALIZED";
    public const string AmountInvalid = "AMOUNT_INVALID";
}
