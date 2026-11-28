namespace EmailAndPdfReaderApplication.Mail.Queries.GetAllEmailMessages;

using EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;
using EmailAndPdfReaderApplication.Abstractions.Messaging;
using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderDomain.Models;

public sealed class GetAllEmailMessagesQueryHandler : IQueryHandler<GetAllEmailMessagesQuery, IReadOnlyList<EmailMessage>>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public GetAllEmailMessagesQueryHandler(IUnitOfWorkFactory unitOfWorkFactory)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    // Returns every message, including bodyText. Add a page size before this list grows.
    public async Task<IReadOnlyList<EmailMessage>> Handle(
        GetAllEmailMessagesQuery request,
        CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkFactory.CreateUnitOfWork();
        var repository = (IEmailRepository)unitOfWork.ResolveRepository("EmailRepository");
        return await repository.GetAllEmailMessagesAsync(unitOfWork.Connection, cancellationToken);
    }
}
