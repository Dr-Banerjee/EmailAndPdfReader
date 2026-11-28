namespace EmailAndPdfReaderApi.Controllers;

using EmailAndPdfReaderApplication.Mail.Queries.GetAllEmailMessages;
using EmailAndPdfReaderApplication.Mail.Queries.GetAllEmailReadings;
using EmailAndPdfReaderApplication.Mail.Queries.GetAllMailboxes;
using EmailAndPdfReaderApplication.Mail.Queries.GetEmailReadingByEmailMessageId;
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

    // Returns every message, including bodyText. Add a page size before this list grows.
    [HttpGet("emailMessages")]
    public async Task<IReadOnlyList<EmailMessage>> GetEmailMessages(CancellationToken cancellationToken)
    {
        return await _mediator.Send(new GetAllEmailMessagesQuery(), cancellationToken);
    }

    // Returns every summary. Add a page size before this list grows.
    [HttpGet("emailReadings")]
    public async Task<IReadOnlyList<EmailReading>> GetEmailReadings(CancellationToken cancellationToken)
    {
        return await _mediator.Send(new GetAllEmailReadingsQuery(), cancellationToken);
    }

    [HttpGet("emailReadings/{emailMessageId:guid}")]
    public async Task<ActionResult<EmailReading>> GetEmailReading(
        Guid emailMessageId,
        CancellationToken cancellationToken)
    {
        var reading = await _mediator.Send(
            new GetEmailReadingByEmailMessageIdQuery(emailMessageId),
            cancellationToken);

        if (reading is null)
        {
            return NotFound();
        }

        return reading;
    }
}
