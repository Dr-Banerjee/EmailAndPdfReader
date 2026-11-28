namespace EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;

public interface IUnitOfWork : IDisposable
{
    void Commit();
    void Rollback();
}