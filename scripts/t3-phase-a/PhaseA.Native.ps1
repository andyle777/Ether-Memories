if (-not ("EtherPhaseANative" -as [type])) {
  Add-Type -TypeDefinition @"
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
public static class EtherPhaseANative {
    [StructLayout(LayoutKind.Sequential)] public struct Luid { public uint Low; public int High; }
    [StructLayout(LayoutKind.Sequential)] public struct TokenStatistics { public Luid TokenId,AuthenticationId; public long Expiration; public int TokenType,ImpersonationLevel; public uint Charged,Available,Groups,Privileges; public Luid ModifiedId; }
    [DllImport("advapi32.dll", SetLastError=true)]
    private static extern bool OpenProcessToken(IntPtr h, uint access, out IntPtr token);
    [DllImport("advapi32.dll", SetLastError=true)]
    private static extern bool GetTokenInformation(IntPtr token, int kind, out int value, int length, out int returned);
    [DllImport("advapi32.dll", SetLastError=true, EntryPoint="GetTokenInformation")]
    private static extern bool GetTokenStatistics(IntPtr token, int kind, out TokenStatistics value, int length, out int returned);
    [DllImport("kernel32.dll", SetLastError=true)]
    private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", SetLastError=true)]
    private static extern uint GetProcessId(IntPtr handle);
    [DllImport("kernel32.dll", SetLastError=true)]
    private static extern bool GetProcessTimes(IntPtr handle, out long creation, out long exit, out long kernel, out long user);
    public sealed class TokenRecord {
        public int pid;
        public string sid;
        public bool admin;
        public bool elevated;
        public bool standard;
        public string createdAt;
        public string tokenId, authenticationId, modifiedId;
        public bool primary;
    }
    static string Format(Luid v) { return unchecked((uint)v.High).ToString("x8")+v.Low.ToString("x8"); }
    // The caller retains ownership of the process handle. This method never closes it.
    public static TokenRecord InspectRetainedHandle(IntPtr process, int expectedPid) {
        if (process==IntPtr.Zero || expectedPid<=0) throw new InvalidOperationException("PROCESS_HANDLE_INVALID");
        uint pid=GetProcessId(process);
        if (pid==0 || pid!=(uint)expectedPid) throw new InvalidOperationException("PROCESS_IDENTITY_REJECTED");
        long creation, exit, kernel, user;
        if (!GetProcessTimes(process,out creation,out exit,out kernel,out user)) throw new InvalidOperationException("PROCESS_IDENTITY_QUERY_FAILED");
        string createdAt=DateTime.FromFileTimeUtc(creation).ToString("o");
        IntPtr token;
        if (!OpenProcessToken(process,0x0008,out token)) {
            int error=Marshal.GetLastWin32Error();
            throw new InvalidOperationException(error==5 ? "PROCESS_TOKEN_OPEN_DENIED" : "PROCESS_TOKEN_OPEN_FAILED");
        }
        try {
            int elevation, size;
            if (!GetTokenInformation(token,20,out elevation,sizeof(int),out size)) throw new InvalidOperationException("PROCESS_TOKEN_QUERY_FAILED");
            using (WindowsIdentity identity=new WindowsIdentity(token)) {
                bool admin=false, standard=false;
                foreach (IdentityReference group in identity.Groups) {
                    if (String.Equals(group.Value,"S-1-5-32-544",StringComparison.Ordinal)) admin=true;
                    if (String.Equals(group.Value,"S-1-5-32-545",StringComparison.Ordinal)) standard=true;
                }
                TokenRecord record=InspectTokenHandle(token);
                record.pid=(int)pid; record.sid=identity.User.Value; record.admin=admin;
                record.elevated=elevation!=0; record.standard=standard; record.createdAt=createdAt;
                return record;
            }
        } catch (Win32Exception) { throw new InvalidOperationException("PROCESS_TOKEN_QUERY_FAILED"); }
        finally { if (!CloseHandle(token)) throw new InvalidOperationException("TOKEN_INSPECTION_CLOSE_FAILED"); }
    }
    public static TokenRecord InspectTokenHandle(IntPtr token) {
        TokenStatistics stats; int returned;
        if(token==IntPtr.Zero || !GetTokenStatistics(token,10,out stats,Marshal.SizeOf(typeof(TokenStatistics)),out returned)) throw new Win32Exception(Marshal.GetLastWin32Error());
        return new TokenRecord {tokenId=Format(stats.TokenId),authenticationId=Format(stats.AuthenticationId),modifiedId=Format(stats.ModifiedId),primary=stats.TokenType==1};
    }
    public static TokenRecord Inspect(Process process) { return Inspect(process,false); }
    public static TokenRecord Inspect(Process process, bool requireClose) {
        if (process.HasExited) throw new InvalidOperationException("Process exited");
        IntPtr token;
        if (!OpenProcessToken(process.Handle, 0x0008, out token)) {
            int error=Marshal.GetLastWin32Error();
            if(requireClose) throw new InvalidOperationException(error==5 ? "PROCESS_TOKEN_OPEN_DENIED" : "PROCESS_TOKEN_OPEN_FAILED");
            throw new Win32Exception(error);
        }
        try {
            int elevation, size;
            if (!GetTokenInformation(token, 20, out elevation, sizeof(int), out size)) throw new Win32Exception(Marshal.GetLastWin32Error());
            using (WindowsIdentity identity = new WindowsIdentity(token)) {
                bool admin = false, standard = false;
                foreach (IdentityReference group in identity.Groups) {
                    if (String.Equals(group.Value, "S-1-5-32-544", StringComparison.Ordinal)) admin = true;
                    if (String.Equals(group.Value, "S-1-5-32-545", StringComparison.Ordinal)) standard = true;
                }
                if (process.HasExited) throw new InvalidOperationException("Process exited");
                TokenRecord record=InspectTokenHandle(token); record.pid=process.Id;record.sid=identity.User.Value;record.admin=admin;
                record.elevated=elevation != 0;record.standard=standard;record.createdAt=process.StartTime.ToUniversalTime().ToString("o");return record;
            }
        } catch(Win32Exception) {
            if(requireClose) throw new InvalidOperationException("PROCESS_TOKEN_QUERY_FAILED");
            throw;
        } finally { if(!CloseHandle(token) && requireClose) throw new InvalidOperationException("TOKEN_INSPECTION_CLOSE_FAILED"); }
    }
}
"@
}
function Get-PhaseAProcessToken([Diagnostics.Process]$Process,[bool]$RequireClose=$false) {
  return [EtherPhaseANative]::Inspect($Process,$RequireClose)
}
if (-not ("EtherPhaseAJob" -as [type])) {
  Add-Type -Path (Join-Path $PSScriptRoot 'PhaseA.Job.cs')
}
