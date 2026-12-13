using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace MagicOnlineAssetStudio
{
    public static class TamgCrypto
    {
        private static readonly byte[] Header = Encoding.ASCII.GetBytes("tamgtaihai");
        private static readonly byte[] XorKey = Encoding.ASCII.GetBytes("emagv5 play ol i");

        public static bool IsTamgEncrypted(byte[] data)
        {
            if (data == null || data.Length <= Header.Length) return false;
            for (int i = 0; i < Header.Length; i++)
            {
                if (data[i] != Header[i]) return false;
            }
            return true;
        }

        public static byte[] DecodeAssetBytes(byte[] raw)
        {
            if (!IsTamgEncrypted(raw)) return raw;
            int len = raw.Length - Header.Length;
            byte[] decoded = new byte[len];
            int klen = XorKey.Length;
            for (int i = 0; i < len; i++)
            {
                decoded[i] = (byte)(raw[Header.Length + i] ^ XorKey[i % klen]);
            }
            return decoded;
        }

        public static string DetectFormat(byte[] raw)
        {
            if (raw == null || raw.Length < 4) return "Trống";
            if (IsTamgEncrypted(raw)) return "Mã hóa (tamgtaihai)";
            if (raw[0] == 0x89 && raw[1] == 0x50 && raw[2] == 0x4E && raw[3] == 0x47) return "PNG";
            if (raw[0] == 0xFF && raw[1] == 0xD8 && raw[2] == 0xFF) return "JPG";
            if ((raw[0] == 'I' && raw[1] == 'D' && raw[2] == '3') ||
                (raw[0] == 0xFF && (raw[1] == 0xFB || raw[1] == 0xF3 || raw[1] == 0xF2)))
                return "MP3";
            return "Khác";
        }

        public static Bitmap LoadBitmapFromAssetFile(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return null;
            byte[] raw = File.ReadAllBytes(filePath);
            byte[] decoded = DecodeAssetBytes(raw);
            return BytesToIndependentBitmap(decoded);
        }

        public static Bitmap BytesToIndependentBitmap(byte[] imgBytes)
        {
            if (imgBytes == null || imgBytes.Length < 8) return null;
            using (MemoryStream ms = new MemoryStream(imgBytes))
            using (Image tmp = Image.FromStream(ms, false, false))
            {
                Bitmap bmp = new Bitmap(tmp.Width, tmp.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.DrawImage(tmp, 0, 0, tmp.Width, tmp.Height);
                }
                return bmp;
            }
        }

        public static Bitmap RemoveOuterBlackBackground(Bitmap source, int threshold)
        {
            if (source == null) return null;
            int w = source.Width;
            int h = source.Height;
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.DrawImage(source, 0, 0, w, h);
            }

            Rectangle rect = new Rectangle(0, 0, w, h);
            BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                int totalBytes = Math.Abs(stride) * h;
                byte[] buf = new byte[totalBytes];
                Marshal.Copy(data.Scan0, buf, 0, totalBytes);

                byte[] visited = new byte[w * h];
                Queue<int> queue = new Queue<int>(w * 2 + h * 2);

                Action<int, int> tryEnqueue = delegate(int px, int py)
                {
                    int idx = py * w + px;
                    if (visited[idx] != 0) return;
                    int off = py * stride + px * 4;
                    byte b = buf[off];
                    byte gVal = buf[off + 1];
                    byte r = buf[off + 2];
                    byte a = buf[off + 3];
                    if (a == 0 || (r <= threshold && gVal <= threshold && b <= threshold))
                    {
                        visited[idx] = 1;
                        queue.Enqueue(idx);
                    }
                };

                for (int x = 0; x < w; x++)
                {
                    tryEnqueue(x, 0);
                    if (h > 1) tryEnqueue(x, h - 1);
                }
                for (int y = 0; y < h; y++)
                {
                    tryEnqueue(0, y);
                    if (w > 1) tryEnqueue(w - 1, y);
                }

                while (queue.Count > 0)
                {
                    int cur = queue.Dequeue();
                    int cx = cur % w;
                    int cy = cur / w;
                    int off = cy * stride + cx * 4;
                    buf[off] = 0;
                    buf[off + 1] = 0;
                    buf[off + 2] = 0;
                    buf[off + 3] = 0;

                    if (cx > 0) tryEnqueue(cx - 1, cy);
                    if (cx + 1 < w) tryEnqueue(cx + 1, cy);
                    if (cy > 0) tryEnqueue(cx, cy - 1);
                    if (cy + 1 < h) tryEnqueue(cx, cy + 1);
                }

                Marshal.Copy(buf, 0, data.Scan0, totalBytes);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            return bmp;
        }

        public static string GetMd5Hex(string text)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                byte[] hash = md5.ComputeHash(bytes);
                StringBuilder sb = new StringBuilder(32);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        public static bool FilesByteEqual(string pathA, string pathB)
        {
            if (!File.Exists(pathA) || !File.Exists(pathB)) return false;
            FileInfo fa = new FileInfo(pathA);
            FileInfo fb = new FileInfo(pathB);
            if (fa.Length != fb.Length) return false;
            byte[] a = File.ReadAllBytes(pathA);
            byte[] b = File.ReadAllBytes(pathB);
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i]) return false;
            }
            return true;
        }
    }
}
