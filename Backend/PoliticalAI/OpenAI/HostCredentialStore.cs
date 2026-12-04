using System.Runtime.InteropServices;
using System.Text;
namespace PoliticalAI.OpenAI;
// Read-only OS-protected store. Users create/replace/delete the item in the OS credential UI.
// No command-line secret, file persistence, network exposure, or gameplay dependency on the store.
public static class HostCredentialStore
{
    public const string Target="PoliticiansNeverLie.OpenAI";
    public static string? Read()=>Read(Target);
    public static string? Read(string target)
    {
        try{return OperatingSystem.IsWindows()?ReadWindows(target):OperatingSystem.IsMacOS()?ReadMac(target):null;}
        catch{return null;}
    }
    static string? ReadWindows(string target)
    {
        if(!CredRead(target,1,0,out var p))return null;
        try{var c=Marshal.PtrToStructure<Credential>(p);if(c.Size==0||c.Size>8192||c.Size%2!=0)return null;
            var bytes=new byte[c.Size];Marshal.Copy(c.Blob,bytes,0,bytes.Length);
            try{return Encoding.Unicode.GetString(bytes).Trim();}finally{Array.Clear(bytes);}}
        finally{CredFree(p);}
    }
    static string? ReadMac(string target)
    {
        byte[] service=Encoding.UTF8.GetBytes(target),account=Encoding.UTF8.GetBytes("OpenAI");
        int status=SecKeychainFindGenericPassword(IntPtr.Zero,(uint)service.Length,service,(uint)account.Length,account,out uint length,out var data,IntPtr.Zero);
        if(status!=0)return null;
        try{if(length==0||length>8192)return null;var bytes=new byte[length];Marshal.Copy(data,bytes,0,bytes.Length);
            try{return Encoding.UTF8.GetString(bytes).Trim();}finally{Array.Clear(bytes);}}
        finally{SecKeychainItemFreeContent(IntPtr.Zero,data);}
    }
    [StructLayout(LayoutKind.Sequential)]struct Credential{public uint Flags,Type;public IntPtr TargetName,Comment;public long LastWritten;public uint Size;public IntPtr Blob;public uint Persist,AttributeCount;public IntPtr Attributes,Alias,User;}
    [DllImport("advapi32.dll",EntryPoint="CredReadW",CharSet=CharSet.Unicode,SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]static extern bool CredRead(string target,uint type,uint flags,out IntPtr credential);
    [DllImport("advapi32.dll")]static extern void CredFree(IntPtr p);
    const string Security="/System/Library/Frameworks/Security.framework/Security";
    [DllImport(Security)]static extern int SecKeychainFindGenericPassword(IntPtr keychain,uint serviceLength,byte[] service,uint accountLength,byte[] account,out uint length,out IntPtr data,IntPtr item);
    [DllImport(Security)]static extern int SecKeychainItemFreeContent(IntPtr attributes,IntPtr data);
}
