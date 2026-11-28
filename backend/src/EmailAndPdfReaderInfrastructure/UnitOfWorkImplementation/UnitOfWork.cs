namespace EmailAndPdfReaderInfrastructure.UnitOfWorkImplementation;

using EmailAndPdfReaderInfrastructure.DbContext;
using EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;
using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderInfrastructure.Repository;
using System.Data;

public class UnitOfWork : IUnitOfWork
{
    private readonly IDbConnection _connection;
    private readonly IDbTransaction _transaction;
    private bool _disposed;

    public UnitOfWork(EmailAndPdfReaderDbContext dbContext)
    {
        _connection = dbContext.CreateConnection();
        _connection.Open();
        _transaction = _connection.BeginTransaction();
    }

    public IRepository ResolveRepository(string repositoryName)
    {
        if (repositoryName == "EmailRepository")
        {
            return new EmailRepository();
        }

        throw new ArgumentException($"Unknown repository '{repositoryName}'.", nameof(repositoryName));
    }
    public void Commit()
    {
        try
        {
            _transaction.Commit();
        }
        catch
        {
            _transaction.Rollback();
            throw;
        }
        finally
        {
            _transaction.Dispose();
        }
    }

    public void Rollback()
    {
        _transaction.Rollback();
        _transaction.Dispose();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _transaction.Dispose();
        _connection.Dispose();
        _disposed = true;
    }
}