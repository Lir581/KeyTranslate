using System.Runtime.InteropServices;
using System.Text;
using KeyTranslate.Core;
using KeyTranslate.Core.Platform;

namespace KeyTranslate.Platform.Windows;

internal sealed class WindowsSecretStore : ISecretStore
{
    private const string Prefix = "KeyTranslate:";
    private const uint CredTypeGeneric = 1;
    private const uint CredPersistLocalMachine = 2;

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredRead(string target, uint type, uint flags, out IntPtr credential);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredWrite(ref Credential credential, uint flags);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredDelete(string target, uint type, uint flags);

    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr credential);

    public string Read(string name)
    {
        if (!CredRead(Prefix + name, CredTypeGeneric, 0, out var pointer)) return "";
        try
        {
            var cred = Marshal.PtrToStructure<Credential>(pointer);
            if (cred.CredentialBlob == IntPtr.Zero || cred.CredentialBlobSize == 0) return "";
            var bytes = new byte[cred.CredentialBlobSize];
            Marshal.Copy(cred.CredentialBlob, bytes, 0, bytes.Length);
            return Encoding.Unicode.GetString(bytes);
        }
        finally { CredFree(pointer); }
    }

    public void Write(string name, string value)
    {
        var target = Prefix + name;
        if (string.IsNullOrWhiteSpace(value))
        {
            CredDelete(target, CredTypeGeneric, 0);
            return;
        }

        var bytes = Encoding.Unicode.GetBytes(value.Trim());
        var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
        try
        {
            var cred = new Credential
            {
                Type = CredTypeGeneric,
                TargetName = target,
                CredentialBlobSize = (uint)bytes.Length,
                CredentialBlob = handle.AddrOfPinnedObject(),
                Persist = CredPersistLocalMachine,
                UserName = Environment.UserName,
            };
            if (!CredWrite(ref cred, 0))
                throw new UserFacingException($"Could not save API key to Windows Credential Manager (error {Marshal.GetLastWin32Error()}).");
        }
        finally { handle.Free(); }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Credential
    {
        public uint Flags;
        public uint Type;
        public string TargetName;
        public string? Comment;
        public long LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        public string? TargetAlias;
        public string? UserName;
    }
}
