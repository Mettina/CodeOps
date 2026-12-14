namespace AddisEats.Api.Notifications;

public interface IEmailTemplateRenderer
{
    (string HtmlBody, string TextBody) RenderOrderConfirmed(
        string customerName,
        string orderReference,
        string restaurantName,
        string area,
        string totalEtb,
        string localTime);
}
