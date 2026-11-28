namespace EmailAndPdfReaderApplication.Abstractions.Repositories;

using System.Data;
using EmailAndPdfReaderDomain.Models;

public interface IEmailRepository : IRepository
{
    Task InsertAsync(
        EmailMessage message,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken);
}
