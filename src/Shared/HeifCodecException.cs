namespace ImageSharp.Heif;

/// <summary>A libheif error, including its native error and suberror codes.</summary>
public sealed class HeifCodecException : Exception
{
    /// <summary>Primary error code returned by libheif.</summary>
    public int ErrorCode { get; }

    /// <summary>Native subcode with details about the failure.</summary>
    public int SuberrorCode { get; }

    internal HeifCodecException(string operation, int code, int subcode, string message)
        : base($"{operation}: {message} (libheif {code}/{subcode}).")
    {
        ErrorCode = code;
        SuberrorCode = subcode;
    }
}
