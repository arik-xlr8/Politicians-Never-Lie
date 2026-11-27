namespace PoliticalAI.Retrieval;

public sealed class KnowledgeOptions
{
    public string RootDirectory { get; set; } = "KnowledgeBase";
    public string[] Documents { get; set; } = ["TestData/project.md", "TestData/backend.txt", "TestData/multiplayer.md"];
}

public static class KnowledgeRegistration
{
    public static void AddLocalKnowledge(this WebApplicationBuilder builder)
    {
        var options = builder.Configuration.GetSection("KnowledgeRetrieval").Get<KnowledgeOptions>() ?? new();
        string contentRoot = Path.GetFullPath(builder.Environment.ContentRootPath);
        string root = Path.GetFullPath(Path.Combine(contentRoot, options.RootDirectory));
        if (!root.StartsWith(contentRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The knowledge directory must remain inside the backend content root.");
        // Build eagerly: invalid paths or unlabelled documents fail visibly at startup.
        builder.Services.AddSingleton(new KnowledgeIndex(root, options.Documents));
    }
}
