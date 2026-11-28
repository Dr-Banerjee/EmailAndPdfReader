namespace EmailAndPdfReaderInfrastructure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using EmailAndPdfReaderInfrastructure.DbContext;
using EmailAndPdfReaderInfrastructure.Mail;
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
        services.AddHostedService<MailboxPoller>();
        return services;
    }
}