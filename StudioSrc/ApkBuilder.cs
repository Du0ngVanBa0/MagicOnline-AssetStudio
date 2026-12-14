using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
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

            // 1. Restore clean LoadingLayer & apktool.yml first
            string cleanLoadingBak = Path.Combine(catalog.BackupDir, LoadingLayerHash);
            string loadingDst = Path.Combine(assetsDir, LoadingLayerHash);
            if (File.Exists(cleanLoadingBak))
            {
                File.Copy(cleanLoadingBak, loadingDst, true);
            }

            string cleanYmlBak = Path.Combine(catalog.BackupDir, "apktool.yml");
            string ymlPath = Path.Combine(decompDir, "apktool.yml");
            if (File.Exists(cleanYmlBak))
            {
                File.Copy(cleanYmlBak, ymlPath, true);
            }

            List<string> extraNoCompress = new List<string>();

            // Also scan catalog AmThanh items that were modified so every replaced mp3 hash is in doNotCompress
            for (int i = 0; i < catalog.Items.Count; i++)
            {
                AssetItem it = catalog.Items[i];
                if (it.Category == "AmThanh" && catalog.IsModified(it))
                {
                    if (!string.IsNullOrEmpty(it.HashFile)) extraNoCompress.Add("assets/" + it.HashFile);
                    if (!string.IsNullOrEmpty(it.AltHashFile)) extraNoCompress.Add("assets/" + it.AltHashFile);
                }
            }

            // 2. Apply BGM Mode
            if (bgmMode == BgmPlaybackMode.PureAssetOnly)
            {
                log("[1/4] Che do Nhac: 0% sua Lua (Giu nguyen 100% code & giao thuc goc).");
            }
            else
            {
                if (playlist == null || playlist.Count == 0)
                    throw new InvalidOperationException("Hay them it nhat 1 bai MP3 vao Playlist BGM (hoac chon Che do 0% sua Lua).");

                int countToUse = (bgmMode == BgmPlaybackMode.SingleLoopForever) ? 1 : playlist.Count;
                log(string.Format("[1/4] Dang nap {0} bai nhac vao Playlist ({1}, am luong {2}%)...",
                    countToUse, bgmMode.ToString(), volumePercent));

                List<string> luaTrackPaths = new List<string>();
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

                InjectBgmPlaylistLua(loadingDst, bgmMode, luaTrackPaths, volumePercent);
            }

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

            try
            {
                log("[2/4] Dang dong goi APK bang apktool.jar...");
                RunProcess("java", string.Format("-jar \"{0}\" b \"{1}\" -o \"{2}\"", apktoolJar, decompDir, unsignedApk), kitDir, log);
                if (!File.Exists(unsignedApk)) throw new Exception("apktool build that bai!");

                log("[3/4] Dang ky & can chinh APK bang uber-apk-signer.jar...");
                RunProcess("java", string.Format("-jar \"{0}\" -a \"{1}\" --allowResign -o \"{2}\"", signerJar, unsignedApk, workTemp), kitDir, log);

                string[] signedFiles = Directory.GetFiles(workTemp, "*-aligned-debugSigned.apk");
                if (signedFiles.Length == 0) signedFiles = Directory.GetFiles(workTemp, "*-debugSigned.apk");
                if (signedFiles.Length == 0) throw new Exception("uber-apk-signer ky that bai!");

                if (File.Exists(finalApk)) File.Delete(finalApk);
                File.Move(signedFiles[0], finalApk);
            }
            finally
            {
                try { if (Directory.Exists(workTemp)) Directory.Delete(workTemp, true); } catch { }
            }

            log("[4/4] HOAN TAT! File APK da ky: " + finalApk);
            return finalApk;
        }

        private static void InjectBgmPlaylistLua(string loadingFilePath, BgmPlaybackMode mode, List<string> trackPaths, int volumePercent)
        {
            string lua = File.ReadAllText(loadingFilePath, Encoding.UTF8);
            string anchor = "function LoadingLayer:loadAfterLua()\r\n\trequire \"script/Require\"\r\n\trequire \"script/ui/Require\"\r\n\trequire \"script/model/Require\"\r\nend";
            string anchorLf = anchor.Replace("\r\n", "\n");
            if (!lua.Contains(anchor) && lua.Contains(anchorLf)) anchor = anchorLf;
            if (!lua.Contains(anchor))
                throw new Exception("Khong tim thay LoadingLayer:loadAfterLua() trong asset LoadingLayer.");

            double volFloat = Math.Max(0.05, Math.Min(1.0, volumePercent / 100.0));
            StringBuilder tracksLua = new StringBuilder();
            for (int i = 0; i < trackPaths.Count; i++)
            {
                if (i > 0) tracksLua.Append(", ");
                tracksLua.Append("\"").Append(trackPaths[i]).Append("\"");
            }

            string modeStr = (mode == BgmPlaybackMode.SingleLoopForever) ? "single"
                : (mode == BgmPlaybackMode.PlaylistShuffle ? "shuffle" : "seq");

            string block = string.Format(System.Globalization.CultureInfo.InvariantCulture, @"function LoadingLayer:loadAfterLua()
	require ""script/Require""
	require ""script/ui/Require""
	require ""script/model/Require""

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
	end)
end", tracksLua.ToString(), modeStr, volFloat);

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
