namespace EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;

public interface IUnitOfWorkFactory
{
    IUnitOfWork CreateUnitOfWork();
}
