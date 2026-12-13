using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace MagicOnlineAssetStudio
{
    public static class AudioHelper
    {
        [DllImport("winmm.dll")]
        private static extern long mciSendString(string command, StringBuilder returnValue, int returnLength, IntPtr winHandle);

        private static string _tempPlayFile = null;
        private static bool _isOpen = false;

        public static void PlayMp3File(string sourceFilePath)
        {
            Stop();
            if (string.IsNullOrEmpty(sourceFilePath) || !File.Exists(sourceFilePath)) return;

            _tempPlayFile = Path.Combine(Path.GetTempPath(), "magiconline_preview.mp3");
            File.Copy(sourceFilePath, _tempPlayFile, true);

            string openCmd = string.Format("open \"{0}\" type mpegvideo alias modpreview", _tempPlayFile);
            mciSendString(openCmd, null, 0, IntPtr.Zero);
            mciSendString("play modpreview", null, 0, IntPtr.Zero);
            _isOpen = true;
        }

        public static void Stop()
        {
            if (_isOpen)
            {
                mciSendString("stop modpreview", null, 0, IntPtr.Zero);
                mciSendString("close modpreview", null, 0, IntPtr.Zero);
                _isOpen = false;
            }
        }

        public static int GetLengthMs()
        {
            if (!_isOpen) return 0;
            StringBuilder sb = new StringBuilder(64);
            mciSendString("status modpreview length", sb, sb.Capacity, IntPtr.Zero);
            int val = 0;
            int.TryParse(sb.ToString().Trim(), out val);
            return val;
        }

        public static int GetPositionMs()
        {
            if (!_isOpen) return 0;
            StringBuilder sb = new StringBuilder(64);
            mciSendString("status modpreview position", sb, sb.Capacity, IntPtr.Zero);
            int val = 0;
            int.TryParse(sb.ToString().Trim(), out val);
            return val;
        }

        public static string GetMode()
        {
            if (!_isOpen) return "stopped";
            StringBuilder sb = new StringBuilder(64);
            mciSendString("status modpreview mode", sb, sb.Capacity, IntPtr.Zero);
            return sb.ToString().Trim().ToLowerInvariant();
        }

        public static int ProbeMp3DurationSec(string mp3Path)
        {
            if (string.IsNullOrEmpty(mp3Path) || !File.Exists(mp3Path)) return 0;
            string tmp = Path.Combine(Path.GetTempPath(), "magiconline_probe.mp3");
            try
            {
                File.Copy(mp3Path, tmp, true);
                mciSendString("close modprobe", null, 0, IntPtr.Zero);
                mciSendString(string.Format("open \"{0}\" type mpegvideo alias modprobe", tmp), null, 0, IntPtr.Zero);
                StringBuilder sb = new StringBuilder(64);
                mciSendString("status modprobe length", sb, sb.Capacity, IntPtr.Zero);
                mciSendString("close modprobe", null, 0, IntPtr.Zero);
                int ms = 0;
                int.TryParse(sb.ToString().Trim(), out ms);
                return Math.Max(0, (int)Math.Round(ms / 1000.0));
            }
            catch
            {
                return 0;
            }
        }

        public static string FindFfmpeg(string toolsDir)
        {
            string local = Path.Combine(toolsDir, "ffmpeg.exe");
            if (File.Exists(local)) return local;

            string[] common = new string[]
            {
                @"C:\Users\duong\AppData\Local\Microsoft\WinGet\Packages\Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe\ffmpeg-9.0.1-full_build\bin\ffmpeg.EXE",
                @"C:\ffmpeg\bin\ffmpeg.exe"
            };
            for (int i = 0; i < common.Length; i++)
            {
                if (File.Exists(common[i])) return common[i];
            }

            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            string[] dirs = pathEnv.Split(';');
            for (int i = 0; i < dirs.Length; i++)
            {
                string d = dirs[i].Trim();
                if (string.IsNullOrEmpty(d)) continue;
                try
                {
                    string cand = Path.Combine(d, "ffmpeg.exe");
                    if (File.Exists(cand)) return cand;
                }
                catch { }
            }
            return null;
        }

        public static void ProcessAudioWithFfmpeg(string ffmpegExe, string inputFile, string outputMp3, double volumeDb, bool normalizeLoud, double startSec, double endSec)
        {
            if (string.IsNullOrEmpty(ffmpegExe) || !File.Exists(ffmpegExe))
                throw new FileNotFoundException("Khong tim thay ffmpeg.exe");

            StringBuilder args = new StringBuilder();
            args.Append("-y -hide_banner ");
            if (startSec > 0.01) args.AppendFormat("-ss {0:0.###} ", startSec);
            if (endSec > startSec + 0.1) args.AppendFormat("-to {0:0.###} ", endSec);
            args.AppendFormat("-i \"{0}\" ", inputFile);

            string filter = normalizeLoud
                ? "loudnorm=I=-12.5:TP=-0.8:LRA=8"
                : string.Format(System.Globalization.CultureInfo.InvariantCulture, "volume={0:0.##}dB", volumeDb);
            if (normalizeLoud && Math.Abs(volumeDb) > 0.1)
            {
                filter = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "loudnorm=I=-12.5:TP=-0.8:LRA=8,volume={0:0.##}dB", volumeDb);
            }
            args.AppendFormat("-af \"{0}\" -ar 44100 -ac 2 -b:a 192k \"{1}\"", filter, outputMp3);

            ProcessStartInfo psi = new ProcessStartInfo(ffmpegExe, args.ToString())
            {
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            using (Process p = Process.Start(psi))
            {
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0 || !File.Exists(outputMp3))
                    throw new Exception("FFmpeg loi: " + err);
            }
        }
    }
}
