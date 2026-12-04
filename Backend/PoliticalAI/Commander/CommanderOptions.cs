namespace PoliticalAI.Commander;

public sealed class CommanderOptions
{
    public string LocalServerUrl { get; set; } = "http://127.0.0.1:5166";
    public int RequestTimeoutSeconds { get; set; } = 180;
    public int ToolTimeoutSeconds { get; set; } = 15;
    public const int MaxToolCalls = 5;
    public const int FinalAnswerTokens = 480;
    public const int MaxEvidenceCharacters = 6000;

    public static bool IsLoopbackUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        uri.Scheme == "http" && uri.IsLoopback &&
        string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) &&
        string.IsNullOrEmpty(uri.Fragment) && uri.AbsolutePath == "/";
}
