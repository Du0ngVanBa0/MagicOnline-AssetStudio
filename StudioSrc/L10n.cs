using System;
using System.IO;
using System.Text;

namespace MagicOnlineAssetStudio
{
    public static class L10n
    {
        public static bool IsEn { get; set; }

        public static void LoadPreference(string toolsDir)
        {
            try
            {
                string p = Path.Combine(toolsDir, "lang.txt");
                if (File.Exists(p))
                {
                    string v = File.ReadAllText(p, Encoding.UTF8).Trim().ToLowerInvariant();
                    IsEn = (v == "en");
                }
            }
            catch { }
        }

        public static void SavePreference(string toolsDir)
        {
            try
            {
                if (!Directory.Exists(toolsDir)) Directory.CreateDirectory(toolsDir);
                File.WriteAllText(Path.Combine(toolsDir, "lang.txt"), IsEn ? "en" : "vi", Encoding.UTF8);
            }
            catch { }
        }

        public static string T(string vi, string en)
        {
            return IsEn ? en : vi;
        }
    }
}
