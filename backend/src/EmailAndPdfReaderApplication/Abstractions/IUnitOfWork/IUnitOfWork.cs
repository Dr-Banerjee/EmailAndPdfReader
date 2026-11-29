namespace EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;

using System.Data;
using EmailAndPdfReaderApplication.Abstractions.Repositories;

public interface IUnitOfWork : IDisposable
{
    IDbConnection Connection { get; }

    IRepository ResolveRepository(string repositoryName);

    void Commit();
    void Rollback();
}