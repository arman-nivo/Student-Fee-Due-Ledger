namespace StudentFeeLedger.Api.Common;

/// <summary>An error that is safe to show to the user, with a Bangla explanation.</summary>
public class ApiException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }
    public IReadOnlyList<string>? Details { get; }

    public ApiException(int statusCode, string code, string message, IReadOnlyList<string>? details = null)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
        Details = details;
    }

    public static ApiException BadRequest(string code, string message, IReadOnlyList<string>? details = null)
        => new(400, code, message, details);

    public static ApiException NotFound(string code, string message)
        => new(404, code, message);

    public static ApiException Conflict(string code, string message)
        => new(409, code, message);

    public static ApiException Unprocessable(string code, string message)
        => new(422, code, message);
}
