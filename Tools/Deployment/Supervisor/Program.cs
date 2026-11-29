using System.Diagnostics;
using System.Security.Principal;

if(args.Length!=3||!int.TryParse(args[0],out int parentId)||!long.TryParse(args[1],out long parentStart)||!Guid.TryParseExact(args[2],"N",out _))return 2;
var root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../.."));
var session=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PoliticiansNeverLie","Deployment",args[2]);Directory.CreateDirectory(session);
using var lease=new Mutex(false,"Local\\PNL.Portable.Services."+WindowsIdentity.GetCurrent().User!.Value);
bool acquired=false;
try{
 try{acquired=lease.WaitOne(0);}catch(AbandonedMutexException){acquired=true;}
 using var supervisor=new ServiceSupervisor(root,session);
 if(!acquired){supervisor.Status("already-running",true);return 3;}
 using var parent=Process.GetProcessById(parentId);
 if(parent.StartTime.ToUniversalTime().Ticks!=parentStart)return 4;
 using var stop=new CancellationTokenSource();
 _=Task.Run(async()=>{try{await parent.WaitForExitAsync(stop.Token);}catch{}finally{stop.Cancel();}});
 try{supervisor.Run(stop.Token).GetAwaiter().GetResult();}catch(OperationCanceledException){}
 stop.Cancel();supervisor.Status("stopped");return 0;
}catch(Exception e){File.WriteAllText(Path.Combine(session,"supervisor-error.txt"),e.GetType().Name);return 1;}
finally{if(acquired)lease.ReleaseMutex();}
