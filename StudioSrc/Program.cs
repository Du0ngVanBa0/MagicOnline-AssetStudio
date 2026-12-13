using System;
using System.IO;
using System.Windows.Forms;

namespace MagicOnlineAssetStudio
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string kitDir = FindKitDir(baseDir);
            if (kitDir == null)
            {
                MessageBox.Show(
                    "Không tìm thấy thư mục apk_decompiled\\assets và tools\\asset_catalog.tsv.\nHãy đặt MagicOnline-AssetStudio.exe chung thư mục MagicOnline-SkinKit!",
                    "Thiếu dữ liệu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            Application.Run(new MainForm(kitDir));
        }

        private static string FindKitDir(string startDir)
        {
            DirectoryInfo cur = new DirectoryInfo(startDir);
            for (int i = 0; i < 4 && cur != null; i++)
            {
                string assets = Path.Combine(cur.FullName, "apk_decompiled", "assets");
                string catalog = Path.Combine(cur.FullName, "tools", "asset_catalog.tsv");
                if (Directory.Exists(assets) && File.Exists(catalog))
                {
                    return cur.FullName;
                }
                cur = cur.Parent;
            }
            return null;
        }
    }
}
