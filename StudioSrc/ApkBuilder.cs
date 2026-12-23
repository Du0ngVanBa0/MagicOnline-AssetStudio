using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;

namespace MagicOnlineAssetStudio
{
    public enum BgmPlaybackMode
    {
        PureAssetOnly = 0,     // 0% Lua modification
        SingleLoopForever = 1, // 1 track loops forever across battles
        PlaylistSequential = 2,// Multiple tracks 1 -> 2 -> 3 -> 1...
        PlaylistShuffle = 3    // Multiple tracks shuffled forever
    }

    public class PlaylistTrack
    {
        public string FilePath;
        public string Title;
        public int DurationSec;

        public override string ToString()
        {
            int m = DurationSec / 60;
            int s = DurationSec % 60;
            return string.Format("{0} ({1}:{2:00})", Title, m, s);
        }
    }

    public static class ApkBuilder
    {
        private const string LoadingLayerHash = "39bab44c44a1fb2dea723e21ad085a95";

        public static string BuildAndSignApk(
            AssetCatalog catalog,
            BgmPlaybackMode bgmMode,
            List<PlaylistTrack> playlist,
            int volumePercent,
            Action<string> log)
        {
            string kitDir = catalog.KitDir;
            string decompDir = Path.Combine(kitDir, "apk_decompiled");
            string assetsDir = catalog.AssetsDir;
            string toolsDir = catalog.ToolsDir;
            string outputDir = Path.Combine(kitDir, "output");
            string apktoolJar = Path.Combine(toolsDir, "apktool.jar");
            string signerJar = Path.Combine(toolsDir, "uber-apk-signer.jar");

            if (!File.Exists(apktoolJar)) throw new FileNotFoundException("Khong tim thay tools\\apktool.jar");
            if (!File.Exists(signerJar)) throw new FileNotFoundException("Khong tim thay tools\\uber-apk-signer.jar");

            // 1. Always backup & restore clean LoadingLayer & apktool.yml first
            catalog.EnsureBackup(LoadingLayerHash);
            string cleanLoadingBak = Path.Combine(catalog.BackupDir, LoadingLayerHash);
            string loadingDst = Path.Combine(assetsDir, LoadingLayerHash);
            if (File.Exists(cleanLoadingBak))
            {
                File.Copy(cleanLoadingBak, loadingDst, true);
            }

            string cleanYmlBak = Path.Combine(catalog.BackupDir, "apktool.yml");
            string ymlPath = Path.Combine(decompDir, "apktool.yml");
            if (File.Exists(ymlPath) && !File.Exists(cleanYmlBak))
            {
                File.Copy(ymlPath, cleanYmlBak, false);
            }
            if (File.Exists(cleanYmlBak))
            {
                File.Copy(cleanYmlBak, ymlPath, true);
            }

            List<string> extraNoCompress = new List<string>();
            List<string> modifiedHashes = new List<string>();
            HashSet<string> modifiedHashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<AssetItem> heroSkins = new List<AssetItem>();

            // Scan all modified catalog items so:
            // (a) modified audio hashes are added to doNotCompress
            // (b) modified asset hashes are protected from being shadowed by server hot-update files
            for (int i = 0; i < catalog.Items.Count; i++)
            {
                AssetItem it = catalog.Items[i];
                if (it.SkinFile != null)
                {
                    if (catalog.IsModified(it))
                    {
                        heroSkins.Add(it);
                        if (!string.IsNullOrEmpty(it.HashFile)) extraNoCompress.Add("assets/" + it.HashFile);
                        if (!string.IsNullOrEmpty(it.AltHashFile)) extraNoCompress.Add("assets/" + it.AltHashFile);
                    }
                    if (catalog.IsHashModified(it.StockHashFile) && modifiedHashSet.Add(it.StockHashFile))
                        modifiedHashes.Add(it.StockHashFile);
                    if (catalog.IsHashModified(it.StockAltHashFile) && modifiedHashSet.Add(it.StockAltHashFile))
                        modifiedHashes.Add(it.StockAltHashFile);
                    continue;
                }

                bool m1 = catalog.IsHashModified(it.HashFile);
                bool m2 = !string.IsNullOrEmpty(it.AltHashFile) && catalog.IsHashModified(it.AltHashFile);
                if (m1 && modifiedHashSet.Add(it.HashFile)) modifiedHashes.Add(it.HashFile);
                if (m2 && modifiedHashSet.Add(it.AltHashFile)) modifiedHashes.Add(it.AltHashFile);

                if (it.Category == "AmThanh" && (m1 || m2))
                {
                    if (!string.IsNullOrEmpty(it.HashFile)) extraNoCompress.Add("assets/" + it.HashFile);
                    if (!string.IsNullOrEmpty(it.AltHashFile)) extraNoCompress.Add("assets/" + it.AltHashFile);
                }
            }

            // 2. Apply BGM Mode & Hot-Update Skin Shield
            List<string> luaTrackPaths = new List<string>();
            if (bgmMode == BgmPlaybackMode.PureAssetOnly)
            {
                log("[1/4] Che do Nhac: Mac dinh game (khong mod playlist nhac).");
            }
            else
            {
                if (playlist == null || playlist.Count == 0)
                    throw new InvalidOperationException("Hay them it nhat 1 bai MP3 vao Playlist BGM (hoac chon Che do 0% sua Lua).");

                int countToUse = (bgmMode == BgmPlaybackMode.SingleLoopForever) ? 1 : playlist.Count;
                log(string.Format("[1/4] Dang nap {0} bai nhac vao Playlist ({1}, am luong {2}%)...",
                    countToUse, bgmMode.ToString(), volumePercent));

                for (int i = 0; i < countToUse; i++)
                {
                    PlaylistTrack tr = playlist[i];
                    if (!File.Exists(tr.FilePath))
                        throw new FileNotFoundException("Khong tim thay file nhac: " + tr.FilePath);

                    string rel = string.Format("music/mod_bgm_{0}.mp3", i + 1);
                    string h = TamgCrypto.GetMd5Hex(rel);
                    File.Copy(tr.FilePath, Path.Combine(assetsDir, h), true);
                    File.Copy(tr.FilePath, Path.Combine(assetsDir, h + ".mp3"), true);
                    extraNoCompress.Add("assets/" + h);
                    extraNoCompress.Add("assets/" + h + ".mp3");
                    if (modifiedHashSet.Add(h)) modifiedHashes.Add(h);
                    if (modifiedHashSet.Add(h + ".mp3")) modifiedHashes.Add(h + ".mp3");
                    luaTrackPaths.Add(rel);
                }

                // Also replace login/background with track 1 so boot screen plays track 1 cleanly too
                string hLogin = TamgCrypto.GetMd5Hex("music/login.mp3");
                string hBg = TamgCrypto.GetMd5Hex("music/background.mp3");
                catalog.EnsureBackup(hLogin);
                catalog.EnsureBackup(hLogin + ".mp3");
                catalog.EnsureBackup(hBg);
                catalog.EnsureBackup(hBg + ".mp3");
                File.Copy(playlist[0].FilePath, Path.Combine(assetsDir, hLogin), true);
                File.Copy(playlist[0].FilePath, Path.Combine(assetsDir, hLogin + ".mp3"), true);
                File.Copy(playlist[0].FilePath, Path.Combine(assetsDir, hBg), true);
                File.Copy(playlist[0].FilePath, Path.Combine(assetsDir, hBg + ".mp3"), true);
                extraNoCompress.Add("assets/" + hLogin);
                extraNoCompress.Add("assets/" + hBg);
                if (modifiedHashSet.Add(hLogin)) modifiedHashes.Add(hLogin);
                if (modifiedHashSet.Add(hLogin + ".mp3")) modifiedHashes.Add(hLogin + ".mp3");
                if (modifiedHashSet.Add(hBg)) modifiedHashes.Add(hBg);
                if (modifiedHashSet.Add(hBg + ".mp3")) modifiedHashes.Add(hBg + ".mp3");
            }

            if (modifiedHashes.Count > 0)
                log(string.Format("[1/4] Bao ve {0} file tai nguyen tuy bien (chong bi hot-update ghi de).", modifiedHashes.Count));

            // Ensure all audio hashes are listed under doNotCompress in apktool.yml
            UpdateApktoolYmlNoCompress(ymlPath, extraNoCompress);

            // 3. Build APK in isolated temp folder so output\ never contains unsigned APKs
            if (!Directory.Exists(outputDir)) Directory.CreateDirectory(outputDir);
            // Clean up any legacy unsigned/idsig temp files in output\
            TryDelete(Path.Combine(outputDir, "MagicOnline-Custom-unsigned.apk"));
            TryDelete(Path.Combine(outputDir, "MagicOnline-Custom-aligned-debugSigned.apk"));
            TryDelete(Path.Combine(outputDir, "MagicOnline-Custom-aligned-debugSigned.apk.idsig"));

            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string workTemp = Path.Combine(Path.GetTempPath(), "MagicOnline_Build_" + stamp);
            Directory.CreateDirectory(workTemp);
            string unsignedApk = Path.Combine(workTemp, "MagicOnline-build.apk");
            string finalApk = Path.Combine(outputDir, string.Format("MagicOnline-CustomSkin-Signed_{0}.apk", stamp));

            string javaExe = FindJavaExe(kitDir);
            if (string.IsNullOrEmpty(javaExe))
            {
                throw new InvalidOperationException(L10n.T(
                    "Không tìm thấy Java trên máy tính này. Hãy cài Java 17+ (https://adoptium.net) hoặc chọn tự động tải Java Portable khi bấm Xuất APK.",
                    "Java was not found on this PC. Please install Java 17+ (https://adoptium.net) or choose automatic portable Java download when exporting APK."));
            }

            List<string> tempInjectedAssets = new List<string>();
            try
            {
                if (heroSkins.Count > 0)
                {
                    foreach (AssetItem hero in heroSkins)
                    {
                        foreach (string h in new[] { hero.HashFile, hero.AltHashFile })
                        {
                            if (string.IsNullOrEmpty(h)) continue;
                            string src = catalog.GetCurrentAssetPath(h);
                            string dst = Path.Combine(assetsDir, h);
                            if (File.Exists(src) && !string.Equals(Path.GetFullPath(src), Path.GetFullPath(dst), StringComparison.OrdinalIgnoreCase))
                            {
                                if (!File.Exists(dst)) tempInjectedAssets.Add(dst);
                                File.Copy(src, dst, true);
                            }
                        }
                    }
                }

                if (heroSkins.Count > 0 || modifiedHashes.Count > 0 || bgmMode != BgmPlaybackMode.PureAssetOnly)
                    InjectLoadingLayerHooks(loadingDst, modifiedHashes, bgmMode, luaTrackPaths, volumePercent, heroSkins);

                log("[2/4] Dang dong goi APK bang apktool.jar... (" + javaExe + ")");
                RunProcess(javaExe, string.Format("-jar \"{0}\" b \"{1}\" -o \"{2}\"", apktoolJar, decompDir, unsignedApk), kitDir, log);
                if (!File.Exists(unsignedApk)) throw new Exception("apktool build that bai!");

                log("[3/4] Dang ky & can chinh APK bang uber-apk-signer.jar...");
                RunProcess(javaExe, string.Format("-jar \"{0}\" -a \"{1}\" --allowResign -o \"{2}\"", signerJar, unsignedApk, workTemp), kitDir, log);

                string[] signedFiles = Directory.GetFiles(workTemp, "*-aligned-debugSigned.apk");
                if (signedFiles.Length == 0) signedFiles = Directory.GetFiles(workTemp, "*-debugSigned.apk");
                if (signedFiles.Length == 0) throw new Exception("uber-apk-signer ky that bai!");

                if (File.Exists(finalApk)) File.Delete(finalApk);
                File.Move(signedFiles[0], finalApk);
            }
            finally
            {
                try { if (Directory.Exists(workTemp)) Directory.Delete(workTemp, true); } catch { }
                foreach (string f in tempInjectedAssets) TryDelete(f);
                if (File.Exists(cleanLoadingBak))
                    File.Copy(cleanLoadingBak, loadingDst, true);
            }

            log("[4/4] HOAN TAT! File APK da ky: " + finalApk);
            return finalApk;
        }

        private static void InjectLoadingLayerHooks(
            string loadingFilePath,
            List<string> modifiedHashes,
            BgmPlaybackMode mode,
            List<string> trackPaths,
            int volumePercent,
            List<AssetItem> heroSkins)
        {
            string lua = File.ReadAllText(loadingFilePath, Encoding.UTF8);

            // Build hot-update shadow cleanup snippet for user-customized MD5 assets
            string shieldSnippet = "";
            if (modifiedHashes != null && modifiedHashes.Count > 0)
            {
                StringBuilder hashList = new StringBuilder();
                for (int i = 0; i < modifiedHashes.Count; i++)
                {
                    if (i > 0) hashList.Append(", ");
                    hashList.Append("\"").Append(modifiedHashes[i]).Append("\"");
                }
                shieldSnippet = string.Format(@"
	-- [ASSET STUDIO SKIN SHIELD - REMOVE HOT-UPDATE SHADOW COPIES OF USER-MODIFIED ASSETS ONLY]
	pcall(function()
		local CUSTOM_HASHES = {{ {0} }}
		local dirs = {{}}
		if system and system.sdPath and system.sdPath ~= """" then
			table.insert(dirs, system.sdPath .. (LoadingLayer.rootPath or ""com.taihai.yaowei/""))
			table.insert(dirs, system.sdPath .. (LoadingLayer.expansionPath or ""com.taihai.yaowei.expansion/""))
		end
		if CCFileUtils and CCFileUtils.sharedFileUtils then
			local wp = CCFileUtils:sharedFileUtils():getWritablePath()
			if wp and wp ~= """" then
				table.insert(dirs, wp .. (LoadingLayer.rootPath or ""com.taihai.yaowei/""))
				table.insert(dirs, wp .. (LoadingLayer.expansionPath or ""com.taihai.yaowei.expansion/""))
			end
		end
		for _, d in ipairs(dirs) do
			for _, h in ipairs(CUSTOM_HASHES) do
				pcall(os.remove, d .. h)
			end
		end
	end)", hashList.ToString());
            }

            // Also run shield inside loadBeforeLua so login/logo skins work immediately on repeat launches
            if (!string.IsNullOrEmpty(shieldSnippet))
            {
                string beforeAnchor = "function LoadingLayer:loadBeforeLua()\r\n\trequire \"script/Config\"";
                string beforeAnchorLf = beforeAnchor.Replace("\r\n", "\n");
                if (!lua.Contains(beforeAnchor) && lua.Contains(beforeAnchorLf)) beforeAnchor = beforeAnchorLf;
                if (lua.Contains(beforeAnchor))
                {
                    lua = lua.Replace(beforeAnchor, "function LoadingLayer:loadBeforeLua()" + shieldSnippet + "\n\trequire \"script/Config\"");
                }
            }

            string anchor = "function LoadingLayer:loadAfterLua()\r\n\trequire \"script/Require\"\r\n\trequire \"script/ui/Require\"\r\n\trequire \"script/model/Require\"\r\nend";
            string anchorLf = anchor.Replace("\r\n", "\n");
            if (!lua.Contains(anchor) && lua.Contains(anchorLf)) anchor = anchorLf;
            if (!lua.Contains(anchor))
                throw new Exception("Khong tim thay LoadingLayer:loadAfterLua() trong asset LoadingLayer.");

            string bgmSnippet = "";
            if (mode != BgmPlaybackMode.PureAssetOnly && trackPaths != null && trackPaths.Count > 0)
            {
                double volFloat = Math.Max(0.05, Math.Min(1.0, volumePercent / 100.0));
                StringBuilder tracksLua = new StringBuilder();
                for (int i = 0; i < trackPaths.Count; i++)
                {
                    if (i > 0) tracksLua.Append(", ");
                    tracksLua.Append("\"").Append(trackPaths[i]).Append("\"");
                }

                string modeStr = (mode == BgmPlaybackMode.SingleLoopForever) ? "single"
                    : (mode == BgmPlaybackMode.PlaylistShuffle ? "shuffle" : "seq");

                bgmSnippet = string.Format(System.Globalization.CultureInfo.InvariantCulture, @"

	-- [ASSET STUDIO AUDIO ONLY - NO GAMEPLAY / SERVER LOGIC MODIFIED]
	pcall(function()
		if SimpleAudioEngine and SimpleAudioEngine.sharedEngine and not _G.modStudioBgmHooked then
			_G.modStudioBgmHooked = true
			math.randomseed(os.time())
			local PLAYLIST = {{ {0} }}
			local PLAY_MODE = ""{1}""
			local TARGET_VOL = {2:0.##}
			local curIdx = (PLAY_MODE == ""shuffle"" and #PLAYLIST > 1) and math.random(1, #PLAYLIST) or 1
			local realEng = SimpleAudioEngine:sharedEngine()
			local started = false
			local appPaused = false

			local function isMusicMuted()
				local muted = false
				pcall(function()
					if CCUserDefault then
						muted = CCUserDefault:sharedUserDefault():getBoolForKey(""MusicSwitch"")
					end
				end)
				return muted
			end

			local function applyTargetVol()
				if not isMusicMuted() then
					realEng:setBackgroundMusicVolume(TARGET_VOL)
				end
			end

			local function playTrackAt(idx)
				curIdx = idx
				local loopOne = (PLAY_MODE == ""single"" or #PLAYLIST == 1)
				started = true
				appPaused = false
				realEng:playBackgroundMusic(PLAYLIST[curIdx], loopOne)
				applyTargetVol()
			end

			local modAudioProxy = {{}}
			function modAudioProxy:playBackgroundMusic(path, loop)
				applyTargetVol()
				if started and realEng:isBackgroundMusicPlaying() then
					return
				end
				playTrackAt(curIdx)
			end
			function modAudioProxy:stopBackgroundMusic(releaseData)
				return
			end
			function modAudioProxy:pauseBackgroundMusic()
				appPaused = true
				return realEng:pauseBackgroundMusic()
			end
			function modAudioProxy:resumeBackgroundMusic()
				appPaused = false
				return realEng:resumeBackgroundMusic()
			end
			function modAudioProxy:setBackgroundMusicVolume(vol)
				if vol and vol > 0 then
					return realEng:setBackgroundMusicVolume(TARGET_VOL)
				end
				return realEng:setBackgroundMusicVolume(0)
			end
			function modAudioProxy:preloadBackgroundMusic(path)
				return realEng:preloadBackgroundMusic(PLAYLIST[1])
			end

			setmetatable(modAudioProxy, {{
				__index = function(tbl, key)
					local val = realEng[key]
					if type(val) == ""function"" then
						local wrapper = function(_, ...)
							return val(realEng, ...)
						end
						rawset(tbl, key, wrapper)
						return wrapper
					end
					return val
				end
			}})

			SimpleAudioEngine.sharedEngine = function(_)
				return modAudioProxy
			end

			pcall(function() realEng:stopBackgroundMusic(true) end)
			playTrackAt(curIdx)

			if #PLAYLIST > 1 and PLAY_MODE ~= ""single"" and CCDirector then
				local sched = CCDirector:sharedDirector():getScheduler()
				if sched then
					sched:scheduleScriptFunc(function()
						pcall(function()
							if appPaused or isMusicMuted() then return end
							if not realEng:isBackgroundMusicPlaying() then
								local nextIdx = curIdx + 1
								if PLAY_MODE == ""shuffle"" then
									repeat
										nextIdx = math.random(1, #PLAYLIST)
									until nextIdx ~= curIdx
								elseif nextIdx > #PLAYLIST then
									nextIdx = 1
								end
								playTrackAt(nextIdx)
							end
						end)
					end, 0.5, false)
				end
			end
		end
	end)", tracksLua.ToString(), modeStr, volFloat);
            }

            StringBuilder skinSnippet = new StringBuilder();
            if (heroSkins.Count > 0)
            {
                skinSnippet.Append("\n\tif XmlCharacter then");
                foreach (AssetItem hero in heroSkins)
                {
                    int id = int.Parse(hero.Id);
                    skinSnippet.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,
                        "\n\t\tif XmlCharacter[{0}] then XmlCharacter[{0}].body = \"{1}\" end", id, hero.SkinFile);
                }
                skinSnippet.Append("\n\tend");
            }
            string block = "function LoadingLayer:loadAfterLua()" + shieldSnippet + "\n\trequire \"script/Require\"\n\trequire \"script/ui/Require\"\n\trequire \"script/model/Require\"" + skinSnippet + bgmSnippet + "\nend";
            string replaced = lua.Replace(anchor, block);
            File.WriteAllText(loadingFilePath, replaced, new UTF8Encoding(false));
        }

        private static void UpdateApktoolYmlNoCompress(string ymlPath, List<string> entries)
        {
            if (entries == null || entries.Count == 0 || !File.Exists(ymlPath)) return;
            string txt = File.ReadAllText(ymlPath, Encoding.UTF8);
            StringBuilder toAdd = new StringBuilder();
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                string line = "- " + entries[i];
                if (seen.Add(line) && !txt.Contains(line))
                {
                    toAdd.Append("\n").Append(line);
                }
            }
            if (toAdd.Length > 0)
            {
                string marker = "- assets/253ac4d0346968b3f23128545bd27cb3";
                if (txt.Contains(marker))
                {
                    txt = txt.Replace(marker, marker + toAdd.ToString());
                }
                else
                {
                    txt = txt.Replace("doNotCompress:", "doNotCompress:" + toAdd.ToString());
                }
                File.WriteAllText(ymlPath, txt, new UTF8Encoding(false));
            }
        }

        public static string FindJavaExe(string kitDir)
        {
            // 1. Portable bundled JRE inside tools\jre
            if (!string.IsNullOrEmpty(kitDir))
            {
                string portable = Path.Combine(kitDir, "tools", "jre", "bin", "java.exe");
                if (File.Exists(portable)) return portable;

                string jreRoot = Path.Combine(kitDir, "tools", "jre");
                if (Directory.Exists(jreRoot))
                {
                    try
                    {
                        string[] subs = Directory.GetDirectories(jreRoot);
                        for (int i = 0; i < subs.Length; i++)
                        {
                            string cand = Path.Combine(subs[i], "bin", "java.exe");
                            if (File.Exists(cand)) return cand;
                        }
                    }
                    catch { }
                }
            }

            // 2. JAVA_HOME
            try
            {
                string jh = Environment.GetEnvironmentVariable("JAVA_HOME");
                if (!string.IsNullOrEmpty(jh))
                {
                    string cand = Path.Combine(jh.Trim('"', ' '), "bin", "java.exe");
                    if (File.Exists(cand)) return cand;
                }
            }
            catch { }

            // 3. PATH directories
            try
            {
                string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
                string[] dirs = pathEnv.Split(';');
                for (int i = 0; i < dirs.Length; i++)
                {
                    string d = dirs[i].Trim('"', ' ');
                    if (string.IsNullOrEmpty(d)) continue;
                    string cand = Path.Combine(d, "java.exe");
                    if (File.Exists(cand)) return cand;
                }
            }
            catch { }

            // 4. Common Windows JDK/JRE locations
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            string[] directCands = new string[]
            {
                Path.Combine(pf, "Android", "Android Studio", "jbr", "bin", "java.exe"),
                Path.Combine(pf, "Android", "Android Studio", "jre", "bin", "java.exe")
            };
            for (int i = 0; i < directCands.Length; i++)
            {
                if (File.Exists(directCands[i])) return directCands[i];
            }

            string[] parentRoots = new string[]
            {
                Path.Combine(pf, "Eclipse Adoptium"),
                Path.Combine(pf, "Java"),
                Path.Combine(pf, "Microsoft"),
                Path.Combine(pf, "Amazon Corretto"),
                Path.Combine(pf, "Zulu"),
                Path.Combine(pf, "BellSoft"),
                Path.Combine(pf86, "Java"),
                Path.Combine(localApp, "Programs", "Eclipse Adoptium"),
                Path.Combine(localApp, "Programs", "Microsoft")
            };

            for (int r = 0; r < parentRoots.Length; r++)
            {
                string root = parentRoots[r];
                if (!Directory.Exists(root)) continue;
                try
                {
                    string[] subs = Directory.GetDirectories(root);
                    Array.Sort(subs);
                    Array.Reverse(subs); // prefer newest version first
                    for (int i = 0; i < subs.Length; i++)
                    {
                        string cand = Path.Combine(subs[i], "bin", "java.exe");
                        if (File.Exists(cand)) return cand;
                    }
                }
                catch { }
            }

            return null;
        }

        public static string DownloadPortableJre(string kitDir, Action<string> log)
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
            }
            catch { }

            string jreUrl = "https://api.adoptium.net/v3/binary/latest/17/ga/windows/x64/jre/hotspot/normal/eclipse?project=jdk";
            string tmpZip = Path.Combine(Path.GetTempPath(), "magiconline_temurin_jre17.zip");
            string jreDir = Path.Combine(kitDir, "tools", "jre");

            if (log != null) log("[Java] Dang tai Java 17 Portable (Eclipse Temurin ~45 MB)...");

            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(jreUrl);
            req.Method = "GET";
            req.UserAgent = "MagicOnline-AssetStudio/" + UpdateManager.CurrentVersion;
            req.AllowAutoRedirect = true;
            req.Timeout = 30000;
            req.ReadWriteTimeout = 60000;

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream rs = resp.GetResponseStream())
            using (FileStream fs = File.Create(tmpZip))
            {
                long total = resp.ContentLength;
                byte[] buf = new byte[32768];
                long got = 0;
                int n;
                int lastStep = -1;
                while ((n = rs.Read(buf, 0, buf.Length)) > 0)
                {
                    fs.Write(buf, 0, n);
                    got += n;
                    int step = (int)(got / (5 * 1024 * 1024));
                    if (step != lastStep)
                    {
                        lastStep = step;
                        if (total > 0 && log != null)
                            log(string.Format("[Java] Dang tai... {0:0.0} MB / {1:0.0} MB", got / 1048576.0, total / 1048576.0));
                        else if (log != null)
                            log(string.Format("[Java] Dang tai... {0:0.0} MB", got / 1048576.0));
                    }
                }
            }

            if (log != null) log("[Java] Dang giai nen vao tools\\jre...");
            if (Directory.Exists(jreDir))
            {
                try { Directory.Delete(jreDir, true); } catch { }
            }
            Directory.CreateDirectory(jreDir);

            using (ZipArchive za = ZipFile.OpenRead(tmpZip))
            {
                for (int i = 0; i < za.Entries.Count; i++)
                {
                    ZipArchiveEntry ent = za.Entries[i];
                    if (string.IsNullOrEmpty(ent.Name)) continue;
                    string norm = ent.FullName.Replace('\\', '/').TrimStart('/');
                    int slash = norm.IndexOf('/');
                    if (slash > 0) norm = norm.Substring(slash + 1); // strip top jdk-17... folder
                    if (string.IsNullOrEmpty(norm) || norm.Contains("..")) continue;

                    string dst = Path.Combine(jreDir, norm.Replace('/', Path.DirectorySeparatorChar));
                    string parent = Path.GetDirectoryName(dst);
                    if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent)) Directory.CreateDirectory(parent);
                    ent.ExtractToFile(dst, true);
                }
            }

            TryDelete(tmpZip);

            string javaExe = FindJavaExe(kitDir);
            if (string.IsNullOrEmpty(javaExe))
                throw new Exception("Giai nen Java Portable that bai (khong tim thay tools\\jre\\bin\\java.exe).");

            if (log != null) log("[Java] Cai dat Java 17 Portable thanh cong!");
            return javaExe;
        }

        public static string FindAdb()
        {
            string[] cands = new string[]
            {
                @"D:\software\MuMu\emulator\nemu\vmonitor\bin\adb_server.exe",
                @"D:\Program Files\Netease\MuMuPlayerGlobal-12.0\shell\adb.exe",
                @"C:\Program Files\Netease\MuMuPlayerGlobal-12.0\shell\adb.exe"
            };
            for (int i = 0; i < cands.Length; i++)
            {
                if (File.Exists(cands[i])) return cands[i];
            }
            return null;
        }

        public static void RunProcess(string exe, string args, string workDir, Action<string> log)
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe, args)
            {
                WorkingDirectory = workDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using (Process p = Process.Start(psi))
            {
                p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (!string.IsNullOrEmpty(e.Data)) log(e.Data);
                };
                p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (!string.IsNullOrEmpty(e.Data)) log(e.Data);
                };
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                p.WaitForExit();
                if (p.ExitCode != 0)
                    throw new Exception(string.Format("Lenh {0} thoat voi ma {1}", Path.GetFileName(exe), p.ExitCode));
            }
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }
    }
}
