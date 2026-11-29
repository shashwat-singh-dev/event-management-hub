namespace EventManagement.Domain.Common;

/// <summary>
/// Thrown when a business rule is broken (e.g. booking a full event).
/// The API layer will turn this into a clean 400/409 response.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
