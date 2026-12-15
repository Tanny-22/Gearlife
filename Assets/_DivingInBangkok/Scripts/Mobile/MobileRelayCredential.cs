using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace DivingInBangkok
{
    internal static class MobileRelayCredential
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)]
        private struct Blob
        {
            public int Size;
            public IntPtr Data;
        }

        [DllImport("crypt32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CryptUnprotectData(ref Blob input, IntPtr description,
            IntPtr entropy, IntPtr reserved, IntPtr prompt, uint flags, out Blob output);

        [DllImport("crypt32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CryptProtectData(ref Blob input, string description,
            IntPtr entropy, IntPtr reserved, IntPtr prompt, uint flags, out Blob output);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);

        private static byte[] Unprotect(byte[] encrypted)
        {
            var pin = GCHandle.Alloc(encrypted, GCHandleType.Pinned);
            try
            {
                var input = new Blob { Size = encrypted.Length, Data = pin.AddrOfPinnedObject() };
                const uint forbidUi = 1;
                if (!CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero,
                    IntPtr.Zero, forbidUi, out var output)) return null;
                try
                {
                    if (output.Size is < 1 or > 1024) return null;
                    var plain = new byte[output.Size];
                    Marshal.Copy(output.Data, plain, 0, plain.Length);
                    return plain;
                }
                finally
                {
                    if (output.Size is > 0 and <= 1024)
                        Marshal.Copy(new byte[output.Size], 0, output.Data, output.Size);
                    LocalFree(output.Data);
                }
            }
            finally { pin.Free(); }
        }
#endif

        public static string Read(Uri origin) => Read(origin, out _);

        public static string Read(Uri origin, out string status)
        {
            status = "Not configured on this PC. Open PC Connection Setup.";
            string environment = Environment.GetEnvironmentVariable("DIB_RELAY_HOST_SECRET");
            if (!string.IsNullOrEmpty(environment))
            {
                status = "External host credential available (not packaged with game).";
                return environment;
            }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            string path = Path.Combine(Application.persistentDataPath, "mobile-relay-host.dpapi");
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists) return null;
                if (info.Length is < 1 or > 4096) { status = "Invalid credential file. Authorize this PC again."; return null; }
                var plain = Unprotect(File.ReadAllBytes(path));
                if (plain == null) { status = "Cannot unlock credential for this Windows user/PC. Authorize this PC again."; return null; }
                try
                {
                    string value = Encoding.UTF8.GetString(plain);
                    string prefix = origin.GetLeftPart(UriPartial.Authority) + "\n";
                    if (!value.StartsWith(prefix, StringComparison.Ordinal))
                    { status = "Credential belongs to a different HTTPS relay. Authorize this PC again."; return null; }
                    var credential = value.Substring(prefix.Length);
                    if (credential.Length < 32) { status = "Invalid credential. Authorize this PC again."; return null; }
                    bool device = credential.StartsWith("dib1.", StringComparison.Ordinal);
                    if (device && !System.Text.RegularExpressions.Regex.IsMatch(credential, "^dib1\\.[A-Za-z0-9_-]{22}\\.[A-Za-z0-9_-]{43}$"))
                    { status = "Invalid PC credential. Authorize this PC again."; return null; }
                    status = device
                        ? "PC ID " + credential.Split('.')[1] + ". Stored locally; server authorization checked on connect."
                        : "Owner credential stored locally. Server authorization checked when connecting.";
                    return credential;
                }
                finally { Array.Clear(plain, 0, plain.Length); }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                status = "Cannot read the credential file. Check Windows user access.";
                return null;
            }
#else
            return null;
#endif
        }

        public static void Write(Uri origin, string credential, bool pending = false)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (origin.Scheme != Uri.UriSchemeHttps || string.IsNullOrWhiteSpace(credential) || credential.Length > 256)
                throw new ArgumentException("Invalid secure relay credential.");
            var plain = Encoding.UTF8.GetBytes(origin.GetLeftPart(UriPartial.Authority) + "\n" + credential);
            var pin = GCHandle.Alloc(plain, GCHandleType.Pinned);
            try
            {
                var input = new Blob { Size = plain.Length, Data = pin.AddrOfPinnedObject() };
                if (!CryptProtectData(ref input, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, out var output))
                    throw new IOException("Windows could not protect the PC credential.");
                byte[] encrypted;
                try { encrypted = new byte[output.Size]; Marshal.Copy(output.Data, encrypted, 0, encrypted.Length); }
                finally { LocalFree(output.Data); }
                string path = Path.Combine(Application.persistentDataPath, pending ? "mobile-relay-host.pending.dpapi" : "mobile-relay-host.dpapi");
                Directory.CreateDirectory(Application.persistentDataPath);
                string temporary = path + ".new";
                File.WriteAllBytes(temporary, encrypted);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally { pin.Free(); Array.Clear(plain, 0, plain.Length); }
#else
            throw new PlatformNotSupportedException("PC authorization requires Windows.");
#endif
        }

        public static void CommitPending()
        {
            string path = Path.Combine(Application.persistentDataPath, "mobile-relay-host.dpapi");
            string pending = Path.Combine(Application.persistentDataPath, "mobile-relay-host.pending.dpapi");
            if (File.Exists(path)) File.Replace(pending, path, null);
            else File.Move(pending, path);
        }
    }
}
