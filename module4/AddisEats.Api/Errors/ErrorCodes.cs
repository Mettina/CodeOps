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
    public const string FileEmpty = "FILE_EMPTY";
    public const string FileTooLarge = "FILE_TOO_LARGE";
    public const string FileTypeNotAllowed = "FILE_TYPE_NOT_ALLOWED";
    public const string FileContentTypeInvalid = "FILE_CONTENT_TYPE_INVALID";
    public const string FileSignatureInvalid = "FILE_SIGNATURE_INVALID";
    public const string MenuPhotoNotFound = "MENU_PHOTO_NOT_FOUND";
    public const string OrderConfirmationNotFound = "ORDER_CONFIRMATION_NOT_FOUND";
    public const string CourierNotFound = "COURIER_NOT_FOUND";
    public const string CourierAlreadyAssigned = "COURIER_ALREADY_ASSIGNED";
    public const string NotificationPreferenceNotConfigurable = "NOTIFICATION_PREFERENCE_NOT_CONFIGURABLE";
    public const string ComplaintNotFound = "COMPLAINT_NOT_FOUND";
    public const string AiConfigurationInvalid = "AI_CONFIGURATION_INVALID";
    public const string AiProviderRejected = "AI_PROVIDER_REJECTED";
    public const string AiUnavailable = "AI_UNAVAILABLE";
    public const string AiUnparseable = "AI_UNPARSEABLE";
}
