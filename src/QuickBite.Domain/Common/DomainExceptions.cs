namespace QuickBite.Domain.Common;

/// <summary>Base type for the expected failures the API maps to 404 / 409 / 422.</summary>
public abstract class DomainException(string message) : Exception(message);

/// <summary>The resource named by the request does not exist (404).</summary>
public sealed class NotFoundException(string resource, Guid id)
    : DomainException($"{resource} '{id}' was not found.");

/// <summary>The request conflicts with the current state of the resource (409).</summary>
public sealed class ConflictException(string message) : DomainException(message);

/// <summary>The request is well formed but a business rule blocks it (422).</summary>
public class BusinessRuleException(string message) : DomainException(message)
{
    /// <summary>Extra machine-readable details added to the problem response.</summary>
    public virtual IReadOnlyDictionary<string, object?> Details { get; } = new Dictionary<string, object?>();
}
