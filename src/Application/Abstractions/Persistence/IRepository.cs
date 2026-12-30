using EnglishSprint.Domain.Abstractions;

namespace EnglishSprint.Application.Abstractions.Persistence;

public interface IRepository<TAggregate, TId>
    where TAggregate : class, IAggregateRoot<TId>
    where TId : notnull;
