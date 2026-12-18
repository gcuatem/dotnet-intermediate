
using MailKit;
using MailKit.Net.Smtp;
using MimeKit;
using MimeKit.Text;

//using SendWithBrevo;
using Ticketing.Notifications.Contracts;

namespace Ticketing.Notification.Handler;

public sealed class NotificationEmailSender : INotificationEmailSender
{
    private readonly string _fromName;
    private readonly string _fromEmail;


  public NotificationEmailSender(IConfiguration configuration)
    {
      _fromName = configuration["BREVO_FROM_NAME"] ?? throw new InvalidOperationException("The BREVO_FROM_NAME environment variable is required.");
      _fromEmail = configuration["BREVO_FROM_EMAIL"] ?? throw new InvalidOperationException("The BREVO_FROM_EMAIL environment variable is required.");
    }

    public async Task SendAsync(EmailNotificationRequest notification, CancellationToken cancellationToken)
    {
        var (subject, body) = CreateContent(notification);
        var message = new MimeMessage();
        var fromAddress = new MailboxAddress(_fromName, _fromEmail);
        message.From.Add(fromAddress);

        message.To.Add(new MailboxAddress(notification.CustomerName, notification.CustomerEmail));
        message.Subject = subject;
        message.Body = new TextPart(TextFormat.Plain) { Text = body };

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync("localhost",1025);
        await smtp.SendAsync(message);
        await smtp.DisconnectAsync(true);
    }

    private static (string Subject, string Body) CreateContent(EmailNotificationRequest notification)
    {
        var (subject, opening) = notification.OperationName switch
        {
            NotificationOperationNames.TicketAddedToCheckout =>
                ("Ticket added to your checkout", "The following ticket was added to your checkout."),
            NotificationOperationNames.TicketSuccessfullyCheckedOut =>
                ("Your ticket checkout is complete", "Your ticket checkout was successful."),
            _ => throw new InvalidOperationException(
                $"Unsupported email notification operation '{notification.OperationName}'.")
        };

        var greeting = string.IsNullOrWhiteSpace(notification.CustomerName)
            ? "Hello,"
            : $"Hello {notification.CustomerName},";
        var body = $"{greeting}\n\n{opening}\n\n" +
            $"Order amount: {notification.OrderAmount:F2} {notification.Currency}\n" +
            $"Order summary: {notification.OrderSummary}\n" +
            $"Notification ID: {notification.TrackingId}\n" +
            $"Time: {notification.Timestamp:O}";
        return (subject, body);
    }
}
