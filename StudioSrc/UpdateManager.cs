using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace MagicOnlineAssetStudio
{
    public class UpdateInfo
    {
        public bool Success;
        public bool HasUpdate;
        public string CurrentVersion;
        public string LatestVersion;
        public string ReleaseTitle;
        public string ReleaseNotes;
        public string ReleasePageUrl;
        public string DownloadUrl;
        public string DownloadKind; // "exe", "zip", or "page"
        public string RepoSlug;
        public string StatusMessage;
    }

    public static class UpdateManager
    {
        public const string CurrentVersion = "0.12.14";
        public const string DefaultRepo = "Du0ngVanBa0/MagicOnline-AssetStudio";

        // Read-only game XML data tables safe to refresh on auto-update (never user skins)
        private static readonly HashSet<string> SafeXmlAssetHashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "57f93f1f14559cd6d2d3af6637f68920", // XmlCharacter
            "a91459e1d0251542b2d0453bdce098ce", // XmlRole
            "c4f0d3d59288ed866274f22f16067bcc", // XmlUltimateSkill
            "2c4bfc3f9ef78ecc17d97556c0e7ee7f", // XmlTalentSkill
            "dfbf16e8d4f739828ec951325226ddbd", // XmlAwakenSkill
            "1b3f5585f152fb727854937366f4ed6f", // XmlRelation
            "d75f3e5e90ac42027d9d6fb2f0c2a018", // XmlEquipment
            "5f8c74c8e06c70bcdc8eb244bb5329e2", // XmlStatus
            "2577d80d65e5c1bd226d96865fbfe562", // XmlChapter
            "6d39debb596318975a22f16a89f497a1", // XmlProp
            "cc47a738c0f26150700b6a14a227d9f8", // XmlQuest
            "769bcd1664174be385119f7463bb0d68"  // XmlBox
        };

        static UpdateManager()
        {
            try
            {
                // Enable TLS 1.2 on .NET Framework 4.x for GitHub HTTPS
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
            }
            catch { }
        }

        public static string GetRepoSlug(string kitDir)
        {
            try
            {
                string cfg = Path.Combine(kitDir, "tools", "update_repo.txt");
                if (File.Exists(cfg))
                {
                    string s = File.ReadAllText(cfg, Encoding.UTF8).Trim();
                    if (!string.IsNullOrEmpty(s) && s.Contains("/")) return s;
                }
            }
            catch { }
            return DefaultRepo;
        }

        public static int CompareVersions(string a, string b)
        {
            int[] va = ParseVersionParts(a);
            int[] vb = ParseVersionParts(b);
            int len = Math.Max(va.Length, vb.Length);
            for (int i = 0; i < len; i++)
            {
                int pa = (i < va.Length) ? va[i] : 0;
                int pb = (i < vb.Length) ? vb[i] : 0;
                if (pa != pb) return pa.CompareTo(pb);
            }
            return 0;
        }

        private static int[] ParseVersionParts(string ver)
        {
            if (string.IsNullOrEmpty(ver)) return new int[] { 0 };
            string s = ver.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int dash = s.IndexOf('-');
            if (dash > 0) s = s.Substring(0, dash);
            string[] parts = s.Split('.');
            int[] nums = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int n = 0;
                int.TryParse(parts[i], out n);
                nums[i] = n;
            }
            return nums;
        }

        public static UpdateInfo CheckForUpdate(string kitDir)
        {
            string repo = GetRepoSlug(kitDir);
            UpdateInfo info = new UpdateInfo
            {
                CurrentVersion = CurrentVersion,
                LatestVersion = CurrentVersion,
                RepoSlug = repo,
                ReleasePageUrl = "https://github.com/" + repo + "/releases",
                DownloadKind = "page"
            };

            // Step 1: Rate-limit-free redirect check on /releases/latest first!
            if (TryCheckViaRedirect(repo, info))
            {
                // Enrich with release notes & exact asset URL via GitHub API if available (best-effort)
                if (info.HasUpdate)
                {
                    TryEnrichFromApi(repo, info);
                }
                return info;
            }

            // Step 2: Direct GitHub Releases API fallback
            string apiUrl = "https://api.github.com/repos/" + repo + "/releases/latest";
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(apiUrl);
                req.Method = "GET";
                req.UserAgent = "MagicOnline-AssetStudio/" + CurrentVersion;
                req.Accept = "application/vnd.github+json";
                req.KeepAlive = false;
                req.Timeout = 8000;
                req.ReadWriteTimeout = 8000;

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string json = sr.ReadToEnd();
                    ParseGitHubReleaseJson(json, info);
                }
                FinalizeStatus(info);
                return info;
            }
            catch (WebException wex)
            {
                HttpWebResponse errResp = wex.Response as HttpWebResponse;
                if (errResp != null && (int)errResp.StatusCode == 404)
                {
                    info.Success = true;
                    info.HasUpdate = false;
                    info.StatusMessage = string.Format("Chưa có bản Release trên GitHub ({0}) — Đang dùng v{1}", repo, CurrentVersion);
                    return info;
                }
                info.Success = false;
                info.StatusMessage = "Không thể kết nối GitHub để kiểm tra cập nhật (kiểm tra mạng hoặc thử lại sau).";
                return info;
            }
            catch (Exception ex)
            {
                info.Success = false;
                info.StatusMessage = "Lỗi kiểm tra cập nhật: " + ex.Message;
                return info;
            }
        }

        private static void TryEnrichFromApi(string repo, UpdateInfo info)
        {
            try
            {
                string apiUrl = "https://api.github.com/repos/" + repo + "/releases/latest";
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(apiUrl);
                req.Method = "GET";
                req.UserAgent = "MagicOnline-AssetStudio/" + CurrentVersion;
                req.Accept = "application/vnd.github+json";
                req.KeepAlive = false;
                req.Timeout = 5000;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    ParseGitHubReleaseJson(sr.ReadToEnd(), info);
                    FinalizeStatus(info);
                }
            }
            catch { }
        }

        private static bool TryCheckViaRedirect(string repo, UpdateInfo info)
        {
            try
            {
                string latestUrl = "https://github.com/" + repo + "/releases/latest";
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(latestUrl);
                req.Method = "GET";
                req.UserAgent = "MagicOnline-AssetStudio/" + CurrentVersion;
                req.AllowAutoRedirect = false;
                req.KeepAlive = false;
                req.Timeout = 8000;

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    string loc = resp.Headers["Location"];
                    if (!string.IsNullOrEmpty(loc) && loc.Contains("/releases/tag/"))
                    {
                        int idx = loc.IndexOf("/releases/tag/", StringComparison.OrdinalIgnoreCase);
                        string tag = loc.Substring(idx + "/releases/tag/".Length).Trim('/');
                        info.LatestVersion = tag.TrimStart('v', 'V');
                        info.ReleaseTitle = "Release " + tag;
                        info.ReleasePageUrl = loc;
                        info.DownloadUrl = string.Format("https://github.com/{0}/releases/download/{1}/MagicOnline-Patch-{1}.zip", repo, tag);
                        info.DownloadKind = "zip";
                        FinalizeStatus(info);
                        return true;
                    }
                    else
                    {
                        info.Success = true;
                        info.HasUpdate = false;
                        info.StatusMessage = string.Format("Chưa có bản Release trên GitHub ({0}) — Đang dùng v{1}", repo, CurrentVersion);
                        return true;
                    }
                }
            }
            catch (WebException wex)
            {
                HttpWebResponse errResp = wex.Response as HttpWebResponse;
                if (errResp != null && (int)errResp.StatusCode == 404)
                {
                    info.Success = true;
                    info.HasUpdate = false;
                    info.StatusMessage = string.Format("Chưa có bản Release trên GitHub ({0}) — Đang dùng v{1}", repo, CurrentVersion);
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        private static void ParseGitHubReleaseJson(string json, UpdateInfo info)
        {
            string tag = ExtractJsonString(json, "tag_name");
            string title = ExtractJsonString(json, "name");
            string htmlUrl = ExtractJsonString(json, "html_url");
            string body = ExtractJsonString(json, "body");

            if (!string.IsNullOrEmpty(tag)) info.LatestVersion = tag.TrimStart('v', 'V');
            info.ReleaseTitle = !string.IsNullOrEmpty(title) ? title : ("v" + info.LatestVersion);
            if (!string.IsNullOrEmpty(htmlUrl)) info.ReleasePageUrl = htmlUrl;
            info.ReleaseNotes = body ?? "";

            // Search asset download URLs (lightweight Patch .zip preferred, then .exe, then full .zip)
            MatchCollection urls = Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"");
            string patchZipUrl = null;
            string exeUrl = null;
            string zipUrl = null;
            for (int i = 0; i < urls.Count; i++)
            {
                string u = UnescapeJson(urls[i].Groups[1].Value);
                if (u.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
                    u.IndexOf("Patch", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    patchZipUrl == null)
                {
                    patchZipUrl = u;
                }
                else if (u.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && exeUrl == null) exeUrl = u;
                else if (u.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && zipUrl == null) zipUrl = u;
            }

            if (patchZipUrl != null)
            {
                info.DownloadUrl = patchZipUrl;
                info.DownloadKind = "zip";
            }
            else if (exeUrl != null)
            {
                info.DownloadUrl = exeUrl;
                info.DownloadKind = "exe";
            }
            else if (zipUrl != null)
            {
                info.DownloadUrl = zipUrl;
                info.DownloadKind = "zip";
            }
            else
            {
                info.DownloadUrl = info.ReleasePageUrl;
                info.DownloadKind = "page";
            }
        }

        public static string PickLocalizedReleaseNotes(string rawBody)
        {
            if (string.IsNullOrWhiteSpace(rawBody)) return "";
            string text = rawBody.Replace("\r\n", "\n").Trim();
            int sepIdx = text.IndexOf("\n---", StringComparison.Ordinal);
            if (sepIdx < 0) return text;
            string viPart = text.Substring(0, sepIdx).Trim();
            string enRaw = text.Substring(sepIdx + 4).Trim().TrimStart('-').Trim();
            string enPart = Regex.Replace(enRaw, @"^##\s*English Release Notes\s*\n*", "", RegexOptions.IgnoreCase).Trim();
            string chosen = (L10n.IsEn && !string.IsNullOrWhiteSpace(enPart)) ? enPart : viPart;
            return chosen.Replace("\n", Environment.NewLine);
        }

        private static void FinalizeStatus(UpdateInfo info)
        {
            info.Success = true;
            info.HasUpdate = (CompareVersions(info.LatestVersion, CurrentVersion) > 0);
            if (info.HasUpdate)
            {
                info.StatusMessage = L10n.T(
                    string.Format("Đã có phiên bản mới v{0} (hiện tại: v{1}) — Cập nhật an toàn, giữ nguyên 100% skin & dữ liệu!", info.LatestVersion, CurrentVersion),
                    string.Format("New version v{0} available (current: v{1}) — Safe update preserving 100% of your skins & data!", info.LatestVersion, CurrentVersion));
            }
            else
            {
                info.StatusMessage = string.Format("Bạn đang dùng phiên bản mới nhất (v{0})", CurrentVersion);
            }
        }

        private static string ExtractJsonString(string json, string key)
        {
            Match m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            return m.Success ? UnescapeJson(m.Groups[1].Value) : "";
        }

        private static string UnescapeJson(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\r\\n", "\r\n")
                    .Replace("\\n", "\r\n")
                    .Replace("\\t", "\t")
                    .Replace("\\\"", "\"")
                    .Replace("\\/", "/")
                    .Replace("\\\\", "\\");
        }

        /// <summary>
        /// Downloads and stages update WITHOUT touching user skins, apk_decompiled, orig_backup, or playlists.
        /// Returns true if the self-updater script has been launched and the current app should exit.
        /// </summary>
        public static bool DownloadAndApplyUpdate(string kitDir, UpdateInfo info, Action<int, string> onProgress)
        {
            if (info == null || string.IsNullOrEmpty(info.DownloadUrl)) return false;
            if (info.DownloadKind == "page")
            {
                Process.Start(info.ReleasePageUrl);
                return false;
            }

            string currentExe = Process.GetCurrentProcess().MainModule.FileName;
            string stagedExe = currentExe + ".new";

            if (info.DownloadKind == "exe")
            {
                if (onProgress != null) onProgress(5, "Đang tải MagicOnline-AssetStudio v" + info.LatestVersion + "...");
                DownloadFileWithProgress(info.DownloadUrl, stagedExe, onProgress);

                byte[] magic = new byte[2];
                using (FileStream fs = File.OpenRead(stagedExe))
                {
                    if (fs.Read(magic, 0, 2) < 2 || magic[0] != 0x4D || magic[1] != 0x5A)
                    {
                        try { File.Delete(stagedExe); } catch { }
                        throw new InvalidOperationException("File tải về không phải định dạng .exe hợp lệ. Vui lòng kiểm tra file đính kèm trên GitHub Release.");
                    }
                }
            }
            else if (info.DownloadKind == "zip")
            {
                string tmpZip = Path.Combine(Path.GetTempPath(), "magiconline_studio_update.zip");
                if (onProgress != null) onProgress(5, "Đang tải gói cập nhật ZIP v" + info.LatestVersion + "...");
                try
                {
                    DownloadFileWithProgress(info.DownloadUrl, tmpZip, onProgress);
                }
                catch
                {
                    // Fallback to direct .exe download if lightweight Patch ZIP is missing on an older release
                    if (info.DownloadUrl.IndexOf("MagicOnline-Patch-", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        string fallbackExe = Regex.Replace(info.DownloadUrl, "MagicOnline-Patch-[^/]+\\.zip$", "MagicOnline-AssetStudio.exe", RegexOptions.IgnoreCase);
                        if (onProgress != null) onProgress(5, "Đang tải MagicOnline-AssetStudio v" + info.LatestVersion + "...");
                        DownloadFileWithProgress(fallbackExe, stagedExe, onProgress);
                        byte[] magic = new byte[2];
                        using (FileStream fs = File.OpenRead(stagedExe))
                        {
                            if (fs.Read(magic, 0, 2) < 2 || magic[0] != 0x4D || magic[1] != 0x5A)
                            {
                                try { File.Delete(stagedExe); } catch { }
                                throw new InvalidOperationException("File tải về không phải định dạng .exe hợp lệ.");
                            }
                        }
                        if (onProgress != null) onProgress(98, L10n.T("Đang khởi động lại phiên bản mới...", "Restarting updated version..."));
                        LaunchSelfSwapScript(currentExe, stagedExe, Process.GetCurrentProcess().Id);
                        return true;
                    }
                    throw;
                }

                if (onProgress != null) onProgress(88, "Đang giải nén file chương trình & dữ liệu game (bảo toàn 100% skin)...");
                bool foundExe = false;
                using (ZipArchive za = ZipFile.OpenRead(tmpZip))
                {
                    for (int i = 0; i < za.Entries.Count; i++)
                    {
                        ZipArchiveEntry ent = za.Entries[i];
                        if (string.IsNullOrEmpty(ent.Name)) continue;
                        string norm = ent.FullName.Replace('\\', '/').TrimStart('/');
                        // Strip optional single root folder inside zip
                        if (norm.StartsWith("MagicOnline-SkinKit/", StringComparison.OrdinalIgnoreCase))
                            norm = norm.Substring("MagicOnline-SkinKit/".Length);

                        // NEVER allow touching user data directories or APKs!
                        string low = norm.ToLowerInvariant();
                        if (low.Contains("..") ||
                            low.StartsWith("skins/") ||
                            low.StartsWith("output/") ||
                            low.StartsWith("tools/orig_backup/") ||
                            low.StartsWith("tools/playlist_cache/") ||
                            low.StartsWith("tools/jre/") ||
                            low.EndsWith(".apk"))
                        {
                            continue;
                        }

                        if (norm.Equals("MagicOnline-AssetStudio.exe", StringComparison.OrdinalIgnoreCase))
                        {
                            ent.ExtractToFile(stagedExe, true);
                            foundExe = true;
                        }
                        else if (low.StartsWith("apk_decompiled/assets/"))
                        {
                            string relAsset = norm.Substring("apk_decompiled/assets/".Length);
                            if (relAsset.Contains("/")) continue;
                            string dst = Path.Combine(kitDir, "apk_decompiled", "assets", relAsset);
                            string parent = Path.GetDirectoryName(dst);
                            if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent)) Directory.CreateDirectory(parent);

                            if (SafeXmlAssetHashes.Contains(relAsset))
                            {
                                // Refresh stock XML data tables (never user-edited skins)
                                ent.ExtractToFile(dst, true);
                                string bakPath = Path.Combine(kitDir, "tools", "orig_backup", relAsset);
                                if (File.Exists(bakPath))
                                {
                                    try { File.Copy(dst, bakPath, true); } catch { }
                                }
                            }
                            else if (!File.Exists(dst))
                            {
                                // Only add newly introduced stock assets (e.g. new heroes like Misaki); NEVER overwrite existing user assets
                                ent.ExtractToFile(dst, false);
                            }
                        }
                        else if (low.StartsWith("studiosrc/") ||
                                 low.Equals("huong_dan.txt") ||
                                 low.Equals("danh_sach_tuong.txt") ||
                                 low.Equals("build_and_sign.bat") ||
                                 low.Equals("tools/asset_catalog.tsv"))
                        {
                            string dst = Path.Combine(kitDir, norm.Replace('/', Path.DirectorySeparatorChar));
                            string parent = Path.GetDirectoryName(dst);
                            if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent)) Directory.CreateDirectory(parent);
                            ent.ExtractToFile(dst, true);
                        }
                    }
                }
                try { File.Delete(tmpZip); } catch { }
                if (!foundExe)
                {
                    throw new InvalidOperationException("Gói ZIP không chứa MagicOnline-AssetStudio.exe.");
                }
            }

            if (onProgress != null) onProgress(98, L10n.T("Đang khởi động lại phiên bản mới...", "Restarting updated version..."));
            LaunchSelfSwapScript(currentExe, stagedExe, Process.GetCurrentProcess().Id);
            return true;
        }

        private static void DownloadFileWithProgress(string url, string dstPath, Action<int, string> onProgress)
        {
            Exception lastEx = null;
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                    req.Method = "GET";
                    req.UserAgent = "MagicOnline-AssetStudio/" + CurrentVersion;
                    req.AllowAutoRedirect = true;
                    req.KeepAlive = false;
                    req.Timeout = 30000;
                    req.ReadWriteTimeout = 60000;

                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream rs = resp.GetResponseStream())
                    using (FileStream fs = File.Create(dstPath))
                    {
                        long total = resp.ContentLength;
                        byte[] buf = new byte[32768];
                        long got = 0;
                        int n;
                        int lastPct = -1;
                        while ((n = rs.Read(buf, 0, buf.Length)) > 0)
                        {
                            fs.Write(buf, 0, n);
                            got += n;
                            if (total > 0 && onProgress != null)
                            {
                                int pct = 5 + (int)((got * 80L) / total);
                                if (pct != lastPct)
                                {
                                    lastPct = pct;
                                    onProgress(pct, L10n.T(
                                        string.Format("Đang tải... {0:0.0} MB / {1:0.0} MB", got / 1048576.0, total / 1048576.0),
                                        string.Format("Downloading... {0:0.0} MB / {1:0.0} MB", got / 1048576.0, total / 1048576.0)));
                                }
                            }
                        }
                    }
                    return;
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                    if (attempt < 3)
                    {
                        if (onProgress != null) onProgress(5, string.Format("Kết nối gián đoạn, thử lại ({0}/3)...", attempt + 1));
                        System.Threading.Thread.Sleep(1200);
                    }
                }
            }
            if (lastEx != null) throw lastEx;
        }

        private static void LaunchSelfSwapScript(string currentExe, string stagedExe, int pid)
        {
            string batPath = Path.Combine(Path.GetTempPath(), "magiconline_studio_updater.bat");
            string bakExe = currentExe + ".bak";
            string script =
                "@echo off\r\n" +
                ":waitloop\r\n" +
                "tasklist /FI \"PID eq " + pid + "\" 2>nul | find \"" + pid + "\" >nul\r\n" +
                "if not errorlevel 1 (\r\n" +
                "    ping 127.0.0.1 -n 2 >nul\r\n" +
                "    goto waitloop\r\n" +
                ")\r\n" +
                "if exist \"" + bakExe + "\" del /f /q \"" + bakExe + "\" >nul 2>&1\r\n" +
                "if exist \"" + currentExe + "\" move /y \"" + currentExe + "\" \"" + bakExe + "\" >nul 2>&1\r\n" +
                "move /y \"" + stagedExe + "\" \"" + currentExe + "\" >nul 2>&1\r\n" +
                "start \"\" \"" + currentExe + "\"\r\n" +
                "del /f /q \"%~f0\" >nul 2>&1\r\n";

            File.WriteAllText(batPath, script, Encoding.Default);

            ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + batPath + "\"");
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            Process.Start(psi);
        }
    }

    /// <summary>
    /// Mandatory blocking update gate shown on startup whenever a newer release exists.
    /// Users must either update automatically or exit the outdated application.
    /// </summary>
    public class ForceUpdateDialog : Form
    {
        private readonly string _kitDir;
        private readonly UpdateInfo _info;
        private bool _isDownloading = false;
        private bool _updateLaunched = false;

        private readonly ProgressBar _prg;
        private readonly Label _lblStatus;
        private readonly ModernButton _btnUpdate;
        private readonly ModernButton _btnManual;
        private readonly ModernButton _btnExit;

        public bool UpdateLaunched { get { return _updateLaunched; } }

        public ForceUpdateDialog(string kitDir, UpdateInfo info, Icon appIcon)
        {
            _kitDir = kitDir;
            _info = info;
            if (appIcon != null) Icon = appIcon;

            Text = L10n.T("Bắt Buộc Cập Nhật — MagicOnline Asset Studio", "Mandatory Update Required — MagicOnline Asset Studio");
            Size = new Size(560, 440);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = UiTheme.AppBg;
            Font = new Font("Segoe UI", 9.25f);

            CardPanel card = new CardPanel
            {
                Location = new Point(16, 16),
                Size = new Size(512, 370),
                CornerRadius = 14,
                FillColor = Color.White,
                BorderColor = UiTheme.CardBorder
            };

            Panel headerBar = new Panel
            {
                Location = new Point(1, 1),
                Size = new Size(510, 68),
                BackColor = UiTheme.Primary
            };
            Label lblTitle = new Label
            {
                Text = L10n.T("Cập nhật bắt buộc lên v" + info.LatestVersion, "Mandatory Update to v" + info.LatestVersion),
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(18, 12),
                AutoSize = true
            };
            Label lblSub = new Label
            {
                Text = L10n.T(
                    string.Format("Phiên bản hiện tại: v{0}  →  Phiên bản mới: v{1}", UpdateManager.CurrentVersion, info.LatestVersion),
                    string.Format("Current version: v{0}  →  Latest version: v{1}", UpdateManager.CurrentVersion, info.LatestVersion)),
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = Color.FromArgb(219, 234, 254),
                Location = new Point(19, 40),
                AutoSize = true
            };
            headerBar.Controls.AddRange(new Control[] { lblTitle, lblSub });

            Label lblNotice = new Label
            {
                Text = L10n.T(
                    "Phiên bản bạn đang dùng đã cũ. Vui lòng cập nhật để tiếp tục sử dụng dữ liệu tướng, ải và công cụ mới nhất.\n✓ 100% skin, ảnh và nhạc nền đã tùy biến của bạn được GIỮ NGUYÊN an toàn.",
                    "Your current version is outdated. Please update to continue using the latest hero data, stage lookups, and tools.\n✓ 100% of your custom skins, images, and BGM are safely PRESERVED."),
                Font = new Font("Segoe UI", 8.75f),
                ForeColor = UiTheme.TextMain,
                Location = new Point(18, 80),
                Size = new Size(476, 56)
            };

            string notes = UpdateManager.PickLocalizedReleaseNotes(info.ReleaseNotes);
            if (string.IsNullOrWhiteSpace(notes))
                notes = L10n.T("Cập nhật dữ liệu & sửa lỗi mới nhất.", "Latest data sync and bug fixes.");

            TextBox txtNotes = new TextBox
            {
                Location = new Point(18, 142),
                Size = new Size(476, 118),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.5f),
                Text = notes
            };

            _prg = new ProgressBar
            {
                Location = new Point(18, 270),
                Size = new Size(476, 14),
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Visible = false
            };

            _lblStatus = new Label
            {
                Location = new Point(18, 288),
                Size = new Size(476, 22),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UiTheme.Primary,
                Text = L10n.T("Bấm 'Cập nhật ngay' để tự động tải và khởi động lại.", "Click 'Update Now' to download and restart automatically.")
            };

            _btnUpdate = new ModernButton
            {
                Text = L10n.T("Cập nhật ngay v" + info.LatestVersion, "Update Now v" + info.LatestVersion),
                Kind = ModernButtonKind.Success,
                Location = new Point(18, 316),
                Size = new Size(194, 38),
                CornerRadius = 10
            };
            _btnUpdate.Click += BtnUpdate_Click;

            _btnManual = new ModernButton
            {
                Text = L10n.T("Tải thủ công ↗", "Manual Download ↗"),
                Kind = ModernButtonKind.Soft,
                Location = new Point(222, 316),
                Size = new Size(146, 38),
                CornerRadius = 10
            };
            _btnManual.Click += delegate
            {
                try { Process.Start(info.ReleasePageUrl); } catch { }
            };

            _btnExit = new ModernButton
            {
                Text = L10n.T("Thoát app", "Exit App"),
                Kind = ModernButtonKind.DangerSoft,
                Location = new Point(378, 316),
                Size = new Size(116, 38),
                CornerRadius = 10
            };
            _btnExit.Click += delegate
            {
                if (_isDownloading) return;
                DialogResult = DialogResult.Cancel;
                Close();
            };

            card.Controls.AddRange(new Control[] { headerBar, lblNotice, txtNotes, _prg, _lblStatus, _btnUpdate, _btnManual, _btnExit });
            Controls.Add(card);

            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (_isDownloading)
                {
                    e.Cancel = true;
                }
            };
            Shown += delegate
            {
                if (_info.DownloadKind != "page" && !_isDownloading)
                {
                    BtnUpdate_Click(null, EventArgs.Empty);
                }
            };
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (_isDownloading) return;
            _isDownloading = true;
            _btnUpdate.Enabled = false;
            _btnExit.Enabled = false;
            _prg.Value = 0;
            _prg.Visible = true;
            _lblStatus.ForeColor = UiTheme.Primary;
            _lblStatus.Text = L10n.T("Đang bắt đầu tải bản cập nhật...", "Starting update download...");

            Thread th = new Thread(delegate()
            {
                try
                {
                    bool launched = UpdateManager.DownloadAndApplyUpdate(_kitDir, _info, delegate(int pct, string st)
                    {
                        try
                        {
                            BeginInvoke(new Action(delegate
                            {
                                _prg.Value = Math.Max(0, Math.Min(100, pct));
                                _lblStatus.Text = st;
                            }));
                        }
                        catch { }
                    });

                    BeginInvoke(new Action(delegate
                    {
                        _isDownloading = false;
                        if (launched)
                        {
                            _updateLaunched = true;
                            DialogResult = DialogResult.OK;
                            Close();
                        }
                        else
                        {
                            _prg.Visible = false;
                            _btnUpdate.Enabled = true;
                            _btnExit.Enabled = true;
                            _lblStatus.Text = L10n.T("Đã mở trang tải thủ công trên trình duyệt.", "Opened Releases page in browser.");
                        }
                    }));
                }
                catch (Exception ex)
                {
                    try
                    {
                        BeginInvoke(new Action(delegate
                        {
                            _isDownloading = false;
                            _prg.Visible = false;
                            _btnUpdate.Enabled = true;
                            _btnExit.Enabled = true;
                            _lblStatus.ForeColor = UiTheme.DangerSoftFg;
                            _lblStatus.Text = L10n.T("Lỗi tải: ", "Download failed: ") + ex.Message;
                            MessageBox.Show(
                                L10n.T(
                                    "Không thể tự động tải bản cập nhật:\n" + ex.Message + "\n\nBạn có thể bấm 'Tải thủ công' hoặc thử lại.",
                                    "Automatic update failed:\n" + ex.Message + "\n\nYou can click 'Manual Download' or retry."),
                                L10n.T("Lỗi cập nhật", "Update Error"),
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                        }));
                    }
                    catch { }
                }
            });
            th.IsBackground = true;
            th.Start();
        }
    }
}
