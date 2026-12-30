namespace EnglishSprint.Domain.Abstractions;

public interface IEntity<out TId>
    where TId : notnull
{
    TId Id { get; }
}
