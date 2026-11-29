namespace EmailAndPdfReaderApplication.Mail.Queries.GetAllMailboxes;

using EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;
using EmailAndPdfReaderApplication.Abstractions.Messaging;
using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderDomain.Models;

public sealed class GetAllMailboxesQueryHandler : IQueryHandler<GetAllMailboxesQuery, IReadOnlyList<Mailbox>>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public GetAllMailboxesQueryHandler(IUnitOfWorkFactory unitOfWorkFactory)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    public async Task<IReadOnlyList<Mailbox>> Handle(
        GetAllMailboxesQuery request,
        CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkFactory.CreateUnitOfWork();
        var repository = (IEmailRepository)unitOfWork.ResolveRepository("EmailRepository");
        return await repository.GetAllMailboxesAsync(unitOfWork.Connection, cancellationToken);
    }
}
