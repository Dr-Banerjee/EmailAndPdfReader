namespace EmailAndPdfReaderInfrastructure.UnitOfWorkImplementation;

using EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;
using EmailAndPdfReaderInfrastructure.DbContext;

public sealed class UnitOfWorkFactory : IUnitOfWorkFactory
{
    private readonly EmailAndPdfReaderDbContext _dbContext;

    public UnitOfWorkFactory(EmailAndPdfReaderDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public IUnitOfWork CreateUnitOfWork() => new UnitOfWork(_dbContext);
}
