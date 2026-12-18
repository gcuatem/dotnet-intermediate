using Polly;
using Polly.Retry;
using Ticketing.Notification.Handler;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<INotificationEmailSender, NotificationEmailSender>();
builder.Services.AddSingleton<INotificationRepository, NotificationRepository>();
builder.Services.AddSingleton(_ => new ResiliencePipelineBuilder()
    .AddRetry(new RetryStrategyOptions
    {
        MaxRetryAttempts = 3,
        Delay = TimeSpan.FromSeconds(5),
        BackoffType = DelayBackoffType.Constant
    })
    .Build());
builder.Services.AddHostedService<EmailNotificationWorker>();

var host = builder.Build();
host.Run();
