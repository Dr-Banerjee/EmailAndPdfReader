namespace EmailAndPdfReaderApplication.Mail.Queries.GetAllEmailReadings;

using EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;
using EmailAndPdfReaderApplication.Abstractions.Messaging;
using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderDomain.Models;

public sealed class GetAllEmailReadingsQueryHandler : IQueryHandler<GetAllEmailReadingsQuery, IReadOnlyList<EmailReading>>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public GetAllEmailReadingsQueryHandler(IUnitOfWorkFactory unitOfWorkFactory)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    // Returns every summary. Add a page size before this list grows.
    public async Task<IReadOnlyList<EmailReading>> Handle(
        GetAllEmailReadingsQuery request,
        CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkFactory.CreateUnitOfWork();
        var repository = (IEmailRepository)unitOfWork.ResolveRepository("EmailRepository");
        return await repository.GetAllEmailReadingsAsync(unitOfWork.Connection, cancellationToken);
    }
}
