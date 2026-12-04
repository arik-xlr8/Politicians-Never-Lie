using System.Diagnostics;
if(args.Length!=4||!int.TryParse(args[0],out int parentId)||!long.TryParse(args[1],out long parentStart)||!Guid.TryParseExact(args[2],"N",out _))return 2;
string root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../..")),session=Path.GetFullPath(args[3]);
if(Path.GetFileName(session)!=args[2]||!Path.IsPathFullyQualified(args[3]))return 2;
Directory.CreateDirectory(session);
try{
    using var parent=Process.GetProcessById(parentId);
    if(Math.Abs(parent.StartTime.ToUniversalTime().Ticks-parentStart)>TimeSpan.TicksPerSecond*2)return 4;
    using var stop=new CancellationTokenSource();
    using var supervisor=new ServiceSupervisor(root,session);
    _=Task.Run(async()=>{try{await parent.WaitForExitAsync(stop.Token);}catch{}finally{stop.Cancel();}});
    try{await supervisor.Run(stop.Token);}catch(OperationCanceledException){}
    stop.Cancel();supervisor.Idle();supervisor.Status("stopped");return 0;
}catch(Exception e){File.WriteAllText(Path.Combine(session,"supervisor-error.txt"),e.GetType().Name);return 1;}
