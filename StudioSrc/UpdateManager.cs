using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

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
        public const string CurrentVersion = "0.12.6";
        public const string DefaultRepo = "Du0ngVanBa0/MagicOnline-AssetStudio";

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
                        info.DownloadUrl = string.Format("https://github.com/{0}/releases/download/{1}/MagicOnline-SkinKit-{1}.zip", repo, tag);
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

            // Search asset download URLs (.exe preferred, .zip fallback)
            MatchCollection urls = Regex.Matches(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"");
            string exeUrl = null;
            string zipUrl = null;
            for (int i = 0; i < urls.Count; i++)
            {
                string u = UnescapeJson(urls[i].Groups[1].Value);
                if (u.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && exeUrl == null) exeUrl = u;
                else if (u.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && zipUrl == null) zipUrl = u;
            }

            if (exeUrl != null)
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

        private static void FinalizeStatus(UpdateInfo info)
        {
            info.Success = true;
            info.HasUpdate = (CompareVersions(info.LatestVersion, CurrentVersion) > 0);
            if (info.HasUpdate)
            {
                info.StatusMessage = string.Format("Đã có phiên bản mới v{0} (hiện tại: v{1}) — Cập nhật an toàn, giữ nguyên 100% skin & dữ liệu!",
                    info.LatestVersion, CurrentVersion);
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
                DownloadFileWithProgress(info.DownloadUrl, tmpZip, onProgress);

                if (onProgress != null) onProgress(88, "Đang giải nén file chương trình (bảo toàn 100% dữ liệu skin)...");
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
                            low.StartsWith("apk_decompiled/") ||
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

            if (onProgress != null) onProgress(98, "Đang khởi động lại phiên bản mới...");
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
                                    onProgress(pct, string.Format("Đang tải... {0:0.0} MB / {1:0.0} MB", got / 1048576.0, total / 1048576.0));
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
}
