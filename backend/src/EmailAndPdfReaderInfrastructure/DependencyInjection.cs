namespace EmailAndPdfReaderInfrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using EmailAndPdfReaderApplication.Abstractions.Messaging;
using EmailAndPdfReaderInfrastructure.DbContext;
using EmailAndPdfReaderInfrastructure.Mail;
using EmailAndPdfReaderInfrastructure.Messaging;
using EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;
using EmailAndPdfReaderInfrastructure.UnitOfWorkImplementation;
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddSingleton<EmailAndPdfReaderDbContext>();
        services.AddSingleton<IUnitOfWorkFactory, UnitOfWorkFactory>();
        services.Configure<MailboxCheckOptions>(configuration.GetSection(MailboxCheckOptions.SectionName));
        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));
        services.AddSingleton<RabbitMqConnection>();
        services.AddSingleton<IEmailMessagePersistedPublisher, RabbitMqEmailMessagePersistedPublisher>();
        services.AddHostedService<OutboxPublisher>();
        services.AddHostedService<EmailMessagePersistedConsumer>();
        services.AddHostedService<MailboxPoller>();
        return services;
    }
}