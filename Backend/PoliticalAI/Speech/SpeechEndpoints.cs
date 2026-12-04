namespace PoliticalAI.Speech;

public static class SpeechEndpoints
{
    public static void MapSpeechEvaluation(this WebApplication app)
    {
        app.MapPost("/api/speech/evaluate", async (SpeechRequest request, SpeechEvaluator evaluator, HttpContext context) =>
            await Execute(() => evaluator.EvaluateAsync(request, context.RequestAborted), context, app.Logger));
        app.MapPost("/api/speech/warmup", async (SpeechEvaluator evaluator, HttpContext context) =>
            await Execute(() => evaluator.WarmupAsync(context.RequestAborted), context, app.Logger));
    }

    private static async Task<IResult> Execute<T>(Func<Task<T>> action, HttpContext context, ILogger logger)
    {
        // Backend stay on Host loopback; remote players use Fusion text delivery.
        if (context.Request.Headers.ContainsKey("Origin")) return Results.StatusCode(403);
        try { return Results.Ok(await action()); }
        catch (PoliticalAI.OpenAI.OpenAiException error) { return Results.Json(new { error = error.Code }, statusCode: error.Status); }
        catch (SpeechException error) { return Results.Problem(error.Message, statusCode: error.Status); }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { return Results.StatusCode(499); }
        catch (OperationCanceledException) { return Results.Problem("Model warm-up timed out. Match must not start.", statusCode: 504); }
        catch (Exception error)
        {
            logger.LogWarning("Speech evaluation rejected: {Type}", error.GetType().Name);
            return Results.Problem("Speech evaluation failed or returned malformed scores. No result substituted.", statusCode: 502);
        }
    }
}
