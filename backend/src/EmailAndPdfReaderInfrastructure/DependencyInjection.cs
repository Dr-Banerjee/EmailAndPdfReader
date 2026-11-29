namespace EmailAndPdfReaderInfrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using EmailAndPdfReaderApplication.Abstractions.Messaging;
using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderApplication.Abstractions.Summarization;
using EmailAndPdfReaderInfrastructure.DbContext;
using EmailAndPdfReaderInfrastructure.Mail;
using EmailAndPdfReaderInfrastructure.Messaging;
using EmailAndPdfReaderInfrastructure.Ollama;
using EmailAndPdfReaderInfrastructure.Repository;
using EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;
using EmailAndPdfReaderInfrastructure.UnitOfWorkImplementation;
using OllamaSharp;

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
        services.Configure<OllamaOptions>(configuration.GetSection(OllamaOptions.SectionName));
        services.AddSingleton<IOllamaApiClient>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<OllamaOptions>>().Value;
            // The client needs an address at construction. SummarizeAsync throws until Uri and Model are both set.
            var uriString = string.IsNullOrWhiteSpace(options.Uri)
                ? "http://127.0.0.1:11434"
                : options.Uri;
            return new OllamaApiClient(new Uri(uriString), options.Model ?? string.Empty);
        });
        services.AddSingleton<IEmailSummarizer, OllamaEmailSummarizer>();
        services.AddSingleton<IEmailRepository, EmailRepository>();
        services.AddSingleton<RabbitMqConnection>();
        services.AddSingleton<IEmailMessagePersistedPublisher, RabbitMqEmailMessagePersistedPublisher>();
        services.AddHostedService<OutboxPublisher>();
        services.AddHostedService<EmailMessagePersistedConsumer>();
        services.AddHostedService<MailboxPoller>();
        return services;
    }
}