using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;

namespace MagicOnlineAssetStudio
{
    public class AssetItem
    {
        public string Category;
        public string Id;
        public int Star;
        public string Name;
        public string SubType;
        public string RelPath;
        public string HashFile;
        public string AltRelPath;
        public string AltHashFile;
        public string ExpectSize;
        public string Notes;
        public string SkinFile;
        public string StockHashFile;
        public string StockAltHashFile;

        public string DisplayLabel
        {
            get
            {
                if (Category == "NhanVat")
                    return string.Format("[{0}★] {1} ({2})", Star, Name, SubType);
                if (Category == "TrangBi" || Category == "DaoCu")
                    return string.Format("[{0}★] {1}", Star, Name);
                if (Category == "KhungSao")
                    return string.Format("{0} ({1})", Name, RelPath);
                return Name;
            }
        }
    }

    public class AssetCatalog
    {
        public string KitDir { get; private set; }
        public string AssetsDir { get; private set; }
        public string BackupDir { get; private set; }
        public string SkinsDir { get; private set; }
        public string ToolsDir { get; private set; }
        public List<AssetItem> Items { get; private set; }
        private readonly Dictionary<string, string> _stockSkinHashes = new Dictionary<string, string>();

        public AssetCatalog(string kitDir)
        {
            KitDir = kitDir;
            ToolsDir = Path.Combine(kitDir, "tools");
            AssetsDir = Path.Combine(kitDir, "apk_decompiled", "assets");
            BackupDir = Path.Combine(ToolsDir, "orig_backup");
            SkinsDir = Path.Combine(kitDir, "skins");
            Items = new List<AssetItem>();
            if (!Directory.Exists(BackupDir)) Directory.CreateDirectory(BackupDir);
        }

        public void Load()
        {
            Items.Clear();
            _stockSkinHashes.Clear();
            string tsvPath = Path.Combine(ToolsDir, "asset_catalog.tsv");
            if (!File.Exists(tsvPath)) return;

            string[] lines = File.ReadAllLines(tsvPath, Encoding.UTF8);
            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                string[] cols = lines[i].Split('\t');
                if (cols.Length < 7) continue;

                AssetItem item = new AssetItem();
                item.Category = cols[0];
                item.Id = cols[1];
                int st = 0;
                int.TryParse(cols[2], out st);
                item.Star = st;
                item.Name = cols[3];
                item.SubType = cols[4];
                item.RelPath = cols[5];
                item.HashFile = cols[6];
                item.AltRelPath = cols.Length > 7 ? cols[7] : "";
                item.AltHashFile = cols.Length > 8 ? cols[8] : "";
                item.ExpectSize = cols.Length > 9 ? cols[9] : "auto";
                item.Notes = cols.Length > 10 ? cols[10] : "";
                Items.Add(item);
            }

            var sharedArt = Items.Where(item => item.Category == "NhanVat" &&
                !string.IsNullOrEmpty(item.HashFile) && !string.IsNullOrEmpty(item.AltHashFile))
                .GroupBy(item => new { item.HashFile, item.AltHashFile })
                .Where(group => group.Select(item => item.Star).Distinct().Count() > 1)
                .SelectMany(group => group).ToList();
            foreach (AssetItem item in sharedArt)
            {
                int id;
                if (!int.TryParse(item.Id, out id) || id <= 0) continue;
                item.SkinFile = "studio_hero_" + id.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".png";
                item.StockHashFile = item.HashFile;
                item.StockAltHashFile = item.AltHashFile;
                item.HashFile = TamgCrypto.GetMd5Hex("images/bigFace/" + item.SkinFile);
                item.AltHashFile = TamgCrypto.GetMd5Hex("images/face/" + item.SkinFile);
                _stockSkinHashes[item.HashFile] = item.StockHashFile;
                _stockSkinHashes[item.AltHashFile] = item.StockAltHashFile;
            }
        }

        public string GetAssetPath(string hashFile)
        {
            if (string.IsNullOrEmpty(hashFile)) return null;
            return Path.Combine(AssetsDir, hashFile);
        }

        public string GetBackupPath(string hashFile)
        {
            if (string.IsNullOrEmpty(hashFile)) return null;
            return Path.Combine(BackupDir, hashFile);
        }

        private string GetSkinOverridePath(string hashFile)
        {
            return Path.Combine(ToolsDir, "hero_skins", hashFile);
        }

        public string GetCurrentAssetPath(string hashFile)
        {
            string stockHash;
            if (string.IsNullOrEmpty(hashFile) || !_stockSkinHashes.TryGetValue(hashFile, out stockHash))
                return GetAssetPath(hashFile);

            string skinPath = GetSkinOverridePath(hashFile);
            return File.Exists(skinPath) ? skinPath : GetAssetPath(stockHash);
        }

        public bool IsModified(AssetItem item)
        {
            if (item == null) return false;
            if (IsHashModified(item.HashFile)) return true;
            if (!string.IsNullOrEmpty(item.AltHashFile) && IsHashModified(item.AltHashFile)) return true;
            return false;
        }

        public bool IsHashModified(string hashFile)
        {
            if (string.IsNullOrEmpty(hashFile)) return false;
            if (_stockSkinHashes.ContainsKey(hashFile)) return File.Exists(GetSkinOverridePath(hashFile));
            string cur = GetAssetPath(hashFile);
            string bak = GetBackupPath(hashFile);
            if (!File.Exists(bak)) return false;
            return !TamgCrypto.FilesByteEqual(cur, bak);
        }

        public void EnsureBackup(string hashFile)
        {
            if (string.IsNullOrEmpty(hashFile)) return;
            string cur = GetAssetPath(hashFile);
            string bak = GetBackupPath(hashFile);
            if (File.Exists(cur) && !File.Exists(bak))
            {
                File.Copy(cur, bak, false);
            }
        }

        public void SaveBitmapAsset(AssetItem item, bool isAltSlot, Bitmap bmp, bool asJpeg)
        {
            string targetHash = isAltSlot ? item.AltHashFile : item.HashFile;
            if (string.IsNullOrEmpty(targetHash)) throw new InvalidOperationException("Khong tim thay ma hash asset.");

            if (item.SkinFile != null)
            {
                string skinPath = GetSkinOverridePath(targetHash);
                Directory.CreateDirectory(Path.GetDirectoryName(skinPath));
                bmp.Save(skinPath, ImageFormat.Png);
                return;
            }

            EnsureBackup(targetHash);
            string dst = GetAssetPath(targetHash);
            ImageFormat fmt = asJpeg ? ImageFormat.Jpeg : ImageFormat.Png;
            bmp.Save(dst, fmt);

            // Sync into skins/ folder too if this is a NhanVat item so BUILD_AND_SIGN.bat stays consistent
            if (item.Category == "NhanVat" && !string.IsNullOrEmpty(item.SubType))
            {
                SyncToSkinsFolder(item.SubType, isAltSlot ? "face.png" : "bigFace.png", bmp);
            }
        }

        private void SyncToSkinsFolder(string bodyFile, string fileName, Bitmap bmp)
        {
            if (!Directory.Exists(SkinsDir)) return;
            string[] dirs = Directory.GetDirectories(SkinsDir);
            string suffix = "__" + bodyFile;
            for (int i = 0; i < dirs.Length; i++)
            {
                string name = Path.GetFileName(dirs[i]);
                if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, bodyFile, StringComparison.OrdinalIgnoreCase))
                {
                    bmp.Save(Path.Combine(dirs[i], fileName), ImageFormat.Png);
                }
            }
        }

        public bool CanRestore(AssetItem item)
        {
            if (item == null) return false;
            if (item.SkinFile != null) return IsModified(item);
            string b1 = GetBackupPath(item.HashFile);
            string b2 = GetBackupPath(item.AltHashFile);
            return (!string.IsNullOrEmpty(b1) && File.Exists(b1)) ||
                   (!string.IsNullOrEmpty(b2) && File.Exists(b2));
        }

        public bool RestoreOriginal(AssetItem item, bool onlyPrimary, bool onlyAlt)
        {
            if (item.SkinFile != null)
            {
                bool primary = !onlyAlt && IsHashModified(item.HashFile);
                bool alt = !onlyPrimary && IsHashModified(item.AltHashFile);
                if (primary) File.Delete(GetSkinOverridePath(item.HashFile));
                if (alt) File.Delete(GetSkinOverridePath(item.AltHashFile));
                return primary || alt;
            }

            bool restored = false;
            if (!onlyAlt && !string.IsNullOrEmpty(item.HashFile))
            {
                string bak = GetBackupPath(item.HashFile);
                string dst = GetAssetPath(item.HashFile);
                if (File.Exists(bak))
                {
                    File.Copy(bak, dst, true);
                    restored = true;
                }
            }
            if (!onlyPrimary && !string.IsNullOrEmpty(item.AltHashFile))
            {
                string bak = GetBackupPath(item.AltHashFile);
                string dst = GetAssetPath(item.AltHashFile);
                if (File.Exists(bak))
                {
                    File.Copy(bak, dst, true);
                    restored = true;
                }
            }
            if (restored && item.Category == "NhanVat" && !string.IsNullOrEmpty(item.SubType))
            {
                using (Bitmap bMain = TamgCrypto.LoadBitmapFromAssetFile(GetAssetPath(item.HashFile)))
                {
                    if (bMain != null && !onlyAlt) SyncToSkinsFolder(item.SubType, "bigFace.png", bMain);
                }
                if (!string.IsNullOrEmpty(item.AltHashFile) && !onlyPrimary)
                {
                    using (Bitmap bAlt = TamgCrypto.LoadBitmapFromAssetFile(GetAssetPath(item.AltHashFile)))
                    {
                        if (bAlt != null) SyncToSkinsFolder(item.SubType, "face.png", bAlt);
                    }
                }
            }
            return restored;
        }

        public void SaveAudioAsset(AssetItem item, string mp3SourcePath)
        {
            if (item == null || string.IsNullOrEmpty(item.HashFile)) return;
            EnsureBackup(item.HashFile);
            File.Copy(mp3SourcePath, GetAssetPath(item.HashFile), true);
            if (!string.IsNullOrEmpty(item.AltHashFile))
            {
                EnsureBackup(item.AltHashFile);
                File.Copy(mp3SourcePath, GetAssetPath(item.AltHashFile), true);
            }
        }

        public static Size ParseExpectedSize(string spec, Bitmap currentBmp)
        {
            if (!string.IsNullOrEmpty(spec) && spec != "auto" && spec != "mp3")
            {
                string part = spec.Split('|')[0];
                string[] wh = part.Split('x');
                int w, h;
                if (wh.Length == 2 && int.TryParse(wh[0], out w) && int.TryParse(wh[1], out h) && w > 0 && h > 0)
                {
                    return new Size(w, h);
                }
            }
            if (currentBmp != null) return new Size(currentBmp.Width, currentBmp.Height);
            return new Size(159, 159);
        }
    }
}
