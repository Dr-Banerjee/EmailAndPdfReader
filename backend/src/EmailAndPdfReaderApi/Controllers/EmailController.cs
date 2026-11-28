namespace EmailAndPdfReaderApi.Controllers;

using EmailAndPdfReaderApplication.Mail.Queries.GetAllEmailMessages;
using EmailAndPdfReaderApplication.Mail.Queries.GetAllMailboxes;
using EmailAndPdfReaderDomain.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

[Route("api/[controller]")]
[ApiController]
public class EmailController : ControllerBase
{
    private readonly IMediator _mediator;

    public EmailController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("mailboxes")]
    public async Task<IReadOnlyList<Mailbox>> GetMailboxes(CancellationToken cancellationToken)
    {
        return await _mediator.Send(new GetAllMailboxesQuery(), cancellationToken);
    }

    [HttpGet("emailMessages")]
    public async Task<IReadOnlyList<EmailMessage>> GetEmailMessages(CancellationToken cancellationToken)
    {
        return await _mediator.Send(new GetAllEmailMessagesQuery(), cancellationToken);
    }
}
