namespace starter_code.Api.V2;

/// <summary>
/// Route prefix for Assessment 2 Web API (PDF: all endpoints under <c>/api/v2/*</c>).
/// </summary>
public static class ApiV2Routes
{
    public const string Prefix = "api/v2";

    public static string Combine(string relativePath)
    {
        var r = relativePath.TrimStart('/');
        return $"{Prefix}/{r}";
    }
}
