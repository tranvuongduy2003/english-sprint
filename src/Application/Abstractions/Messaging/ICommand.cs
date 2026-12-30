using EnglishSprint.Application.Common;
using MediatR;

namespace EnglishSprint.Application.Abstractions.Messaging;

public interface ICommand : IRequest<Result>, IUnitOfWorkRequest;
public interface ICommand<TResponse> : IRequest<Result<TResponse>>, IUnitOfWorkRequest;
