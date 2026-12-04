using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

// Assign suspended children before executing them. Closing the job also stops descendants.
public sealed class OwnedJob : IDisposable
{
    IntPtr job;
    public readonly List<Process> Children = new();
    public OwnedJob()
    {
        if (!OperatingSystem.IsWindows()) return;
        job = CreateJobObject(IntPtr.Zero, null);
        if (job == IntPtr.Zero) throw new Win32Exception();
        var info = new Extended { Basic = new Basic { LimitFlags = 0x2000 } };
        int size = Marshal.SizeOf<Extended>(); var ptr = Marshal.AllocHGlobal(size);
        try { Marshal.StructureToPtr(info, ptr, false); if (!SetInformationJobObject(job, 9, ptr, (uint)size)) throw new Win32Exception(); }
        finally { Marshal.FreeHGlobal(ptr); }
    }
    public static string Quote(string value) => "\"" + System.Text.RegularExpressions.Regex.Replace(value, "(\\\\*)\"", "$1$1\\\"").TrimEnd('\\') + new string('\\', value.Reverse().TakeWhile(c => c == '\\').Count() * 2) + "\"";
    public Process Start(string exe, IEnumerable<string> args, string cwd, Dictionary<string,string> env)
    {
        if (!OperatingSystem.IsWindows()) return StartUnix(exe,args,cwd,env);
        if (!File.Exists(exe)) throw new FileNotFoundException("Packaged runtime missing", exe);
        var variables = Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!, StringComparer.OrdinalIgnoreCase);
        foreach (string key in new[]{"PYTHONHOME","PYTHONPATH","DOTNET_ROOT","DOTNET_ROOT_X64","OPENAI_API_KEY"}) variables.Remove(key);
        foreach (var item in env) variables[item.Key] = item.Value;
        string block = string.Join('\0', variables.OrderBy(p=>p.Key,StringComparer.OrdinalIgnoreCase).Select(p=>p.Key+"="+p.Value)) + "\0\0";
        IntPtr environment = Marshal.StringToHGlobalUni(block);
        var startup = new Startup { Size = Marshal.SizeOf<Startup>() };
        ProcessInfo child = default;
        try
        {
            var command = new StringBuilder(Quote(exe)+" "+string.Join(" ",args.Select(Quote)));
            if (!CreateProcess(exe, command, IntPtr.Zero, IntPtr.Zero, false, 0x08000000|0x4|0x400, environment, cwd, ref startup, out child)) throw new Win32Exception();
            if (!AssignProcessToJobObject(job,child.Process)) { TerminateProcess(child.Process,1); throw new Win32Exception(); }
            var process=Process.GetProcessById((int)child.Id); Children.Add(process);
            if (ResumeThread(child.Thread)==uint.MaxValue) throw new Win32Exception();
            return process;
        }
        finally { Marshal.FreeHGlobal(environment); if(child.Thread!=IntPtr.Zero)CloseHandle(child.Thread);if(child.Process!=IntPtr.Zero)CloseHandle(child.Process); }
    }
    Process StartUnix(string exe,IEnumerable<string> args,string cwd,Dictionary<string,string> env)
    {
        if(!File.Exists(exe))throw new FileNotFoundException("Packaged runtime missing");
        var info=new ProcessStartInfo(exe){WorkingDirectory=cwd,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
        foreach(string key in new[]{"PYTHONHOME","PYTHONPATH","DOTNET_ROOT","DOTNET_ROOT_X64","DOTNET_ROOT_ARM64","OPENAI_API_KEY"})info.Environment.Remove(key);
        foreach(var pair in env)info.Environment[pair.Key]=pair.Value;
        foreach(string arg in args)info.ArgumentList.Add(arg);
        var p=Process.Start(info)??throw new InvalidOperationException("Start failed");Children.Add(p);
        p.OutputDataReceived+=(_,_)=>{};p.ErrorDataReceived+=(_,_)=>{};p.BeginOutputReadLine();p.BeginErrorReadLine();return p;
    }
    public void Dispose(){if(!OperatingSystem.IsWindows())foreach(var p in Children){try{if(!p.HasExited)p.Kill(entireProcessTree:true);}catch{try{if(!p.HasExited)p.Kill();}catch{}}}if(job!=IntPtr.Zero){CloseHandle(job);job=IntPtr.Zero;}foreach(var p in Children)p.Dispose();Children.Clear();}
    [StructLayout(LayoutKind.Sequential)] struct Basic { public long ProcessTime,JobTime;public uint LimitFlags;public UIntPtr Min,Max;public uint Active;public UIntPtr Affinity;public uint Priority,Scheduling; }
    [StructLayout(LayoutKind.Sequential)] struct Extended {public Basic Basic;public ulong ReadOps,WriteOps,OtherOps,ReadBytes,WriteBytes,OtherBytes;public UIntPtr ProcessMemory,JobMemory,PeakProcess,PeakJob;}
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct Startup {public int Size;public string? Reserved,Desktop,Title;public int X,Y,XSize,YSize,XChars,YChars,Fill,Flags;public short Show,ReservedSize;public IntPtr Reserved2,Input,Output,Error;}
    [StructLayout(LayoutKind.Sequential)] struct ProcessInfo {public IntPtr Process,Thread;public uint Id,ThreadId;}
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateJobObject(IntPtr attributes,string? name);
    [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetInformationJobObject(IntPtr job,int info,IntPtr data,uint size);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateProcess(string app,StringBuilder cmd,IntPtr pa,IntPtr ta,bool inherit,uint flags,IntPtr env,string cwd,ref Startup startup,out ProcessInfo process);
    [DllImport("kernel32.dll",SetLastError=true)]static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
    [DllImport("kernel32.dll",SetLastError=true)]static extern uint ResumeThread(IntPtr thread);
    [DllImport("kernel32.dll")]static extern bool TerminateProcess(IntPtr process,uint code);
    [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
}
