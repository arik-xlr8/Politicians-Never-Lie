using PoliticalAI.OpenAI;
using Xunit;
using System.Runtime.InteropServices;
public sealed class HostCredentialTests
{
 [Fact]public void MissingCredentialDoesNotThrowOrReturnOtherAccounts(){Assert.Null(HostCredentialStore.Read("PNL.Missing.Test."+Guid.NewGuid().ToString("N")));}
 [Fact]public void CredentialTargetIsStableAndContainsNoSecret(){Assert.Equal("PoliticiansNeverLie.OpenAI",HostCredentialStore.Target);}
 [Fact]public void WindowsVaultRoundTripReplaceAndClearUsesIsolatedFakeCredential(){
  if(!OperatingSystem.IsWindows())return;
  string target="PNL.Isolated.Test."+Guid.NewGuid().ToString("N");
  void Put(string fake){var blob=Marshal.StringToCoTaskMemUni(fake);try{var c=new Credential{Type=1,TargetName=target,Size=(uint)(fake.Length*2),Blob=blob,Persist=1,User="TestOnly"};Assert.True(CredWrite(ref c,0));}finally{Marshal.ZeroFreeCoTaskMemUnicode(blob);}}
  try{Put("not-an-api-key-test-one");Assert.Equal("not-an-api-key-test-one",HostCredentialStore.Read(target));Put("not-an-api-key-test-two");Assert.Equal("not-an-api-key-test-two",HostCredentialStore.Read(target));}
  finally{CredDelete(target,1,0);}
  Assert.Null(HostCredentialStore.Read(target));
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Credential{public uint Flags,Type;public string? TargetName,Comment;public long LastWritten;public uint Size;public IntPtr Blob;public uint Persist,AttributeCount;public IntPtr Attributes;public string? Alias,User;}
 [DllImport("advapi32.dll",EntryPoint="CredWriteW",CharSet=CharSet.Unicode,SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]static extern bool CredWrite(ref Credential credential,uint flags);
 [DllImport("advapi32.dll",EntryPoint="CredDeleteW",CharSet=CharSet.Unicode,SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]static extern bool CredDelete(string target,uint type,uint flags);
}
