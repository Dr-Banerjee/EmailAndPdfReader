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
    private bool _transactionDisposed;
    private bool _disposed;

    public IDbConnection Connection => _connection;

    public IDbTransaction Transaction => _transaction;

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

        if (repositoryName == "OutboxRepository")
        {
            return new OutboxRepository();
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
            DisposeTransaction();
        }
    }

    public void Rollback()
    {
        _transaction.Rollback();
        DisposeTransaction();
    }

    public void Dispose()
    {
        if (_disposed) return;
        DisposeTransaction();
        _connection.Dispose();
        _disposed = true;
    }

    private void DisposeTransaction()
    {
        if (_transactionDisposed) return;
        _transaction.Dispose();
        _transactionDisposed = true;
    }
}