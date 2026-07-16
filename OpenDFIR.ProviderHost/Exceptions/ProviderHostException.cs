namespace OpenDFIR.ProviderHost.Exceptions;

public sealed class ProviderHostException : Exception
{
    public ProviderHostException(string message)
        : base(message)
    {
    }

    public ProviderHostException(
        string message,
        Exception innerException)
        : base(message, innerException)
    {
    }
}
