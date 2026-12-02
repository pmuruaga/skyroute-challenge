namespace SkyRoute.Application.Common;

public sealed class NotFoundException : Exception
{
    public NotFoundException(string message)
        : base(message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
    }
}

public sealed class AllProvidersFailedException : Exception
{
    public AllProvidersFailedException()
        : base("No airline provider is available right now. Please try again.")
    {
    }
}
