namespace EmailAndPdfReaderApplication.Mail.Queries.GetEmailReadingByEmailMessageId;

using EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;
using EmailAndPdfReaderApplication.Abstractions.Messaging;
using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderDomain.Models;

public sealed class GetEmailReadingByEmailMessageIdQueryHandler : IQueryHandler<GetEmailReadingByEmailMessageIdQuery, EmailReading?>
{
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;

    public GetEmailReadingByEmailMessageIdQueryHandler(IUnitOfWorkFactory unitOfWorkFactory)
    {
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    public async Task<EmailReading?> Handle(
        GetEmailReadingByEmailMessageIdQuery request,
        CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkFactory.CreateUnitOfWork();
        var repository = (IEmailRepository)unitOfWork.ResolveRepository("EmailRepository");
        return await repository.GetEmailReadingByEmailMessageIdAsync(
            request.EmailMessageId,
            unitOfWork.Connection,
            cancellationToken);
    }
}
