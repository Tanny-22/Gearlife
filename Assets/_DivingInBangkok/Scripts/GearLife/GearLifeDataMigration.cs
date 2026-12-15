using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>
    /// One-time copy of saved data from the old product name ("Diving in bangkok") to "Gear Life":
    /// PlayerPrefs (Windows registry) and files in persistentDataPath (e.g. mobile relay credentials).
    /// Existing values under the new name are never overwritten.
    /// </summary>
    public static class GearLifeDataMigration
    {
        private const string OldProduct = "Diving in bangkok";
        private const string Flag = "gearlife.migratedFromDivingInBangkok";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Run()
        {
            if (Application.productName == OldProduct || PlayerPrefs.GetInt(Flag, 0) == 1) return;
            try { CopyFiles(); } catch (Exception e) { Debug.LogWarning("Gear Life: file migration skipped: " + e.Message); }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try { CopyRegistry(); } catch (Exception e) { Debug.LogWarning("Gear Life: settings migration skipped: " + e.Message); }
#endif
            PlayerPrefs.SetInt(Flag, 1);
            PlayerPrefs.Save();
        }

        private static void CopyFiles()
        {
            string current = Application.persistentDataPath;
            string parent = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent)) return;
            string old = Path.Combine(parent, OldProduct);
            if (!Directory.Exists(old)) return;
            Directory.CreateDirectory(current);
            foreach (string file in Directory.GetFiles(old))
            {
                string target = Path.Combine(current, Path.GetFileName(file));
                if (!File.Exists(target)) File.Copy(file, target);
            }
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        private static readonly UIntPtr HKCU = new UIntPtr(0x80000001u);
        private const int KEY_READ = 0x20019, KEY_ALL = 0xF003F;

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] private static extern int RegOpenKeyEx(UIntPtr hKey, string sub, int opt, int sam, out UIntPtr result);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] private static extern int RegCreateKeyEx(UIntPtr hKey, string sub, int reserved, string cls, int opt, int sam, IntPtr sec, out UIntPtr result, out int disp);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] private static extern int RegEnumValue(UIntPtr hKey, int index, StringBuilder name, ref int nameLen, IntPtr reserved, out int type, byte[] data, ref int dataLen);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] private static extern int RegQueryValueEx(UIntPtr hKey, string name, IntPtr reserved, out int type, byte[] data, ref int dataLen);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] private static extern int RegSetValueEx(UIntPtr hKey, string name, int reserved, int type, byte[] data, int dataLen);
        [DllImport("advapi32.dll")] private static extern int RegCloseKey(UIntPtr hKey);

        private static void CopyRegistry()
        {
            string company = Application.companyName;
            string root = Application.isEditor ? $@"Software\Unity\UnityEditor\{company}\" : $@"Software\{company}\";
            if (RegOpenKeyEx(HKCU, root + OldProduct, 0, KEY_READ, out UIntPtr src) != 0) return;
            try
            {
                if (RegCreateKeyEx(HKCU, root + Application.productName, 0, null, 0, KEY_ALL, IntPtr.Zero, out UIntPtr dst, out _) != 0) return;
                try
                {
                    for (int i = 0; ; i++)
                    {
                        var name = new StringBuilder(1024); int nameLen = name.Capacity;
                        int dataLen = 1 << 16; var data = new byte[dataLen];
                        int r = RegEnumValue(src, i, name, ref nameLen, IntPtr.Zero, out int type, data, ref dataLen);
                        if (r == 259) break;           // ERROR_NO_MORE_ITEMS
                        if (r != 0) continue;
                        string key = name.ToString();
                        int probe = 0;
                        if (RegQueryValueEx(dst, key, IntPtr.Zero, out _, null, ref probe) == 0) continue; // keep newer value
                        RegSetValueEx(dst, key, 0, type, data, dataLen);
                    }
                }
                finally { RegCloseKey(dst); }
            }
            finally { RegCloseKey(src); }
        }
#endif
    }
}
