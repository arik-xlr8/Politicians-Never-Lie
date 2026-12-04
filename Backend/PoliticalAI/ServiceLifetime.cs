using System.Diagnostics;
// Only packaged owned services set this context. Unmanaged developer servers are unchanged.
public sealed class ServiceLifetime(IHostApplicationLifetime app):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        string? raw=Environment.GetEnvironmentVariable("PNL_SERVICE_PARENT");if(raw==null)return;
        if(!int.TryParse(raw,out int id)||!long.TryParse(Environment.GetEnvironmentVariable("PNL_SERVICE_PARENT_START"),out long start)){app.StopApplication();return;}
        try{
            using var parent=Process.GetProcessById(id);
            if(parent.StartTime.ToUniversalTime().Ticks!=start){app.StopApplication();return;}
            await parent.WaitForExitAsync(ct);
            app.StopApplication();
        }catch(OperationCanceledException)when(ct.IsCancellationRequested){}catch{app.StopApplication();}
    }
}
