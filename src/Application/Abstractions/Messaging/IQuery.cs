using EnglishSprint.Application.Common;
using MediatR;

namespace EnglishSprint.Application.Abstractions.Messaging;

public interface IQuery<TResponse> : IRequest<Result<TResponse>>;
