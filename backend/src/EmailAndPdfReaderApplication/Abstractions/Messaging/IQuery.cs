namespace EmailAndPdfReaderApplication.Abstractions.Messaging;

using MediatR;

public interface IQuery<out TResponse> : IRequest<TResponse>
{
}
