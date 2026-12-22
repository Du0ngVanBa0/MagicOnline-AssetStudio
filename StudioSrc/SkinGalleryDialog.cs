using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace MagicOnlineAssetStudio
{
    public class SkinRefItem
    {
        public string Id;
        public string Name;
        public string FileKey;
        public string BigRelUrl;
        public string FaceRelUrl;
        public bool HasFace;
        public bool IsNew;
        public string DisplayLabel { get { return (IsNew ? "[NEW] " : "") + Name + " · " + FileKey; } }
    }

    public class SkinGalleryDialog : Form
    {
        public const string OnlineGalleryUrl = "https://du0ngvanba0.github.io/MagicDB/#/skins";
        private const string OnlineBaseUrl = "https://du0ngvanba0.github.io/MagicDB/";

        private readonly string _kitDir;
        private readonly string _cacheDir;
        private readonly string _localWebPublicDir;
        private readonly string _initialHeroQuery;

        private readonly List<SkinRefItem> _allItems = new List<SkinRefItem>();
        private readonly List<SkinRefItem> _filtered = new List<SkinRefItem>();
        private int _renderGen = 0;
        private bool _closed = false;

        private TextBox _txtSearch;
        private ComboBox _cmbSort;
        private ListView _lvSkins;
        private ImageList _thumbs;
        private PictureBox _picPreview;
        private Label _lblSelName;
        private Label _lblSelPath;
        private Label _lblCount;
        private Label _lblStatus;
        private ModernButton _btnApply;
        private ModernButton _btnOpenDir;

        public string SelectedImagePath { get; private set; }

        public SkinGalleryDialog(string kitDir, string initialHeroName, Icon appIcon)
        {
            _kitDir = kitDir;
            _cacheDir = Path.Combine(kitDir, "tools", "skin_ref_cache");
            _initialHeroQuery = (initialHeroName ?? "").Trim();

            string parentDir = Path.GetDirectoryName(kitDir.TrimEnd('\\', '/')) ?? kitDir;
            string devPublic = Path.Combine(parentDir, "MagicOnline-Web", "public");
            _localWebPublicDir = File.Exists(Path.Combine(devPublic, "data", "skins.json")) ? devPublic : null;

            if (appIcon != null) Icon = appIcon;

            Text = L10n.T(
                "Kho Ảnh Tham Khảo Mod Skin — MagicOnline Asset Studio",
                "Mod Skin Reference Gallery — MagicOnline Asset Studio");
            Size = new Size(1060, 700);
            MinimumSize = new Size(860, 560);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = UiTheme.AppBg;
            Font = new Font("Segoe UI", 9.25f);

            BuildUi();

            Shown += delegate { LoadCatalogAsync(); };
            FormClosed += delegate
            {
                _closed = true;
                Interlocked.Increment(ref _renderGen);
                if (_picPreview != null && _picPreview.Image != null)
                {
                    Image old = _picPreview.Image;
                    _picPreview.Image = null;
                    old.Dispose();
                }
                if (_thumbs != null)
                {
                    _thumbs.Images.Clear();
                    _thumbs.Dispose();
                }
            };
        }

        private void BuildUi()
        {
            Panel root = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                BackColor = UiTheme.AppBg
            };

            // Top Compact Bar
            CardPanel banner = new CardPanel
            {
                Dock = DockStyle.Top,
                Height = 56,
                FillColor = UiTheme.PrimarySoftBg,
                BorderColor = Color.FromArgb(191, 219, 254),
                CornerRadius = 12,
                Padding = new Padding(14, 8, 14, 8)
            };
            Label lBanTitle = new Label
            {
                Text = L10n.T(
                    "Kho Ảnh Tham Khảo Mod — Đồng bộ 100% cùng MagicDB (299 ảnh độc bản)",
                    "Mod Skin Reference Gallery — 100% synced with MagicDB (299 unique skins)"),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UiTheme.PrimarySoftFg,
                Location = new Point(14, 8),
                AutoSize = true
            };
            _lblStatus = new Label
            {
                Text = L10n.T("Đang tải danh sách ảnh...", "Loading skin catalog..."),
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = UiTheme.TextMuted,
                Location = new Point(14, 30),
                AutoSize = true
            };
            ModernButton btnOnline = new ModernButton
            {
                Text = L10n.T("Mở trên Web ↗", "Open on Web ↗"),
                Kind = ModernButtonKind.Primary,
                CornerRadius = 9,
                Size = new Size(148, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(banner.Width - 162, 10)
            };
            btnOnline.Click += delegate
            {
                try { Process.Start(OnlineGalleryUrl); } catch { }
            };
            banner.Controls.AddRange(new Control[] { lBanTitle, _lblStatus, btnOnline });

            Panel bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 10, 0, 0),
                BackColor = UiTheme.AppBg
            };

            // Right preview card
            CardPanel rightCard = new CardPanel
            {
                Dock = DockStyle.Right,
                Width = 310,
                Padding = new Padding(12)
            };
            Panel rightInner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            CardPanel imgWrap = new CardPanel
            {
                Dock = DockStyle.Fill,
                FillColor = UiTheme.PreviewNavy,
                BorderColor = Color.FromArgb(30, 41, 59),
                CornerRadius = 10,
                Padding = new Padding(6)
            };
            _picPreview = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.PreviewNavy,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            imgWrap.Controls.Add(_picPreview);

            Panel rightBot = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 136,
                Padding = new Padding(0, 8, 0, 0),
                BackColor = Color.White
            };
            _lblSelName = new Label
            {
                Text = L10n.T("Chọn 1 ảnh ở danh sách bên trái", "Select a skin from the list"),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                Location = new Point(0, 8),
                Size = new Size(284, 22),
                UseMnemonic = false
            };
            _lblSelPath = new Label
            {
                Text = "",
                Font = new Font("Consolas", 8f),
                ForeColor = UiTheme.TextMuted,
                Location = new Point(0, 32),
                Size = new Size(284, 24),
                UseMnemonic = false
            };
            _btnApply = new ModernButton
            {
                Text = L10n.T("Dùng ảnh này (Áp dụng ngay)", "Use This Skin (Apply Now)"),
                Kind = ModernButtonKind.Success,
                CornerRadius = 10,
                Location = new Point(0, 62),
                Size = new Size(284, 36),
                Enabled = false
            };
            _btnApply.Click += delegate
            {
                if (!string.IsNullOrEmpty(SelectedImagePath) && File.Exists(SelectedImagePath))
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
            };
            _btnOpenDir = new ModernButton
            {
                Text = L10n.T("Mở thư mục file ảnh", "Open Image Folder"),
                Kind = ModernButtonKind.Soft,
                CornerRadius = 8,
                Location = new Point(0, 104),
                Size = new Size(284, 30),
                Enabled = false
            };
            _btnOpenDir.Click += delegate
            {
                if (!string.IsNullOrEmpty(SelectedImagePath) && File.Exists(SelectedImagePath))
                {
                    try { Process.Start("explorer.exe", "/select,\"" + SelectedImagePath + "\""); } catch { }
                }
            };
            rightBot.Controls.AddRange(new Control[] { _lblSelName, _lblSelPath, _btnApply, _btnOpenDir });

            rightInner.Controls.Add(imgWrap);
            rightInner.Controls.Add(rightBot);
            rightCard.Controls.Add(rightInner);

            // Left browser card
            Panel leftWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, 12, 0),
                BackColor = UiTheme.AppBg
            };
            CardPanel leftCard = new CardPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12)
            };
            Panel leftInner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            Panel filterBar = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Color.White };
            _txtSearch = new TextBox
            {
                Location = new Point(0, 6),
                Width = 220,
                Font = new Font("Segoe UI", 9.5f),
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                BorderStyle = BorderStyle.FixedSingle
            };
            _txtSearch.TextChanged += delegate { ApplyFilter(); };

            _cmbSort = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(228, 6),
                Width = 114,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                FlatStyle = FlatStyle.Flat
            };
            _cmbSort.Items.AddRange(new object[]
            {
                L10n.T("Mới → Cũ", "New → Old"),
                L10n.T("Tên A → Z", "Name A → Z"),
                L10n.T("Tên Z → A", "Name Z → A")
            });
            _cmbSort.SelectedIndex = 0;
            _cmbSort.SelectedIndexChanged += delegate { ApplyFilter(); };

            ModernButton btnMatchHero = new ModernButton
            {
                Text = L10n.T("Lọc theo tướng đang sửa", "Match Current Hero"),
                Kind = ModernButtonKind.Soft,
                CornerRadius = 8,
                Location = new Point(350, 5),
                Size = new Size(162, 28),
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                Enabled = !string.IsNullOrEmpty(_initialHeroQuery)
            };
            btnMatchHero.Click += delegate { _txtSearch.Text = _initialHeroQuery; };

            _lblCount = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted,
                TextAlign = ContentAlignment.MiddleRight,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(filterBar.Width - 110, 8),
                Size = new Size(108, 22)
            };

            filterBar.Controls.AddRange(new Control[] { _txtSearch, _cmbSort, btnMatchHero, _lblCount });

            _thumbs = new ImageList
            {
                ImageSize = new Size(92, 126),
                ColorDepth = ColorDepth.Depth32Bit
            };
            _lvSkins = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.LargeIcon,
                LargeImageList = _thumbs,
                MultiSelect = false,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            _lvSkins.SelectedIndexChanged += LvSkins_SelectedIndexChanged;
            _lvSkins.DoubleClick += delegate
            {
                if (!string.IsNullOrEmpty(SelectedImagePath) && File.Exists(SelectedImagePath))
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
            };

            leftInner.Controls.Add(_lvSkins);
            leftInner.Controls.Add(filterBar);

            leftCard.Controls.Add(leftInner);
            leftWrap.Controls.Add(leftCard);

            bodyWrap.Controls.Add(leftWrap);
            bodyWrap.Controls.Add(rightCard);

            root.Controls.Add(bodyWrap);
            root.Controls.Add(banner);
            Controls.Add(root);
        }

        private void LoadCatalogAsync()
        {
            Thread th = new Thread(delegate()
            {
                string json = null;
                string sourceNote = "";
                try
                {
                    if (!Directory.Exists(_cacheDir)) Directory.CreateDirectory(_cacheDir);
                    string cacheJson = Path.Combine(_cacheDir, "skins.json");

                    if (_localWebPublicDir != null)
                    {
                        json = File.ReadAllText(Path.Combine(_localWebPublicDir, "data", "skins.json"), Encoding.UTF8);
                        sourceNote = L10n.T("Nguồn: Dữ liệu đồng bộ trực tiếp MagicDB", "Source: Local MagicDB dataset");
                    }
                    else
                    {
                        try
                        {
                            json = DownloadText(OnlineBaseUrl + "data/skins.json");
                            if (!string.IsNullOrEmpty(json))
                            {
                                try { File.WriteAllText(cacheJson, json, Encoding.UTF8); } catch { }
                                sourceNote = L10n.T("Nguồn: Kho Ảnh Online MagicDB (tự lưu cache)", "Source: Online MagicDB Gallery (cached)");
                            }
                        }
                        catch
                        {
                            if (File.Exists(cacheJson))
                            {
                                json = File.ReadAllText(cacheJson, Encoding.UTF8);
                                sourceNote = L10n.T("Nguồn: Cache offline đã tải trước đó", "Source: Offline cached catalog");
                            }
                        }
                    }

                    List<SkinRefItem> parsed = ParseSkinsJson(json);
                    if (_closed) return;
                    BeginInvoke(new Action(delegate
                    {
                        if (_closed) return;
                        _allItems.Clear();
                        _allItems.AddRange(parsed);
                        _lblStatus.Text = parsed.Count > 0
                            ? string.Format("{0} • {1} {2}", sourceNote, parsed.Count, L10n.T("ảnh", "skins"))
                            : L10n.T("Không tải được danh sách online. Bấm 'Mở trên Web ↗' để xem trực tiếp.", "Could not load online catalog. Click 'Open on Web ↗'.");
                        ApplyFilter();
                    }));
                }
                catch (Exception ex)
                {
                    if (_closed) return;
                    try
                    {
                        BeginInvoke(new Action(delegate
                        {
                            if (!_closed) _lblStatus.Text = "Lỗi tải kho ảnh: " + ex.Message;
                        }));
                    }
                    catch { }
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void ApplyFilter()
        {
            if (_lvSkins == null) return;
            int gen = Interlocked.Increment(ref _renderGen);

            string q = (_txtSearch.Text ?? "").Trim().ToLowerInvariant();
            _filtered.Clear();
            for (int i = 0; i < _allItems.Count; i++)
            {
                SkinRefItem it = _allItems[i];
                if (q.Length > 0 &&
                    it.Name.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0 &&
                    it.FileKey.ToLowerInvariant().IndexOf(q, StringComparison.Ordinal) < 0)
                {
                    continue;
                }
                _filtered.Add(it);
            }

            int sortIdx = _cmbSort != null ? _cmbSort.SelectedIndex : 0;
            _filtered.Sort(delegate(SkinRefItem a, SkinRefItem b)
            {
                if (sortIdx == 0)
                {
                    int na = a.IsNew ? 1 : 0;
                    int nb = b.IsNew ? 1 : 0;
                    if (na != nb) return nb.CompareTo(na);
                }
                int c = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                if (c != 0) return sortIdx == 2 ? -c : c;
                return string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);
            });

            _lvSkins.BeginUpdate();
            _lvSkins.Items.Clear();
            _thumbs.Images.Clear();

            // Slot 0 = clean placeholder while images load asynchronously
            _thumbs.Images.Add(CreatePlaceholderThumb(92, 126));

            int limit = Math.Min(_filtered.Count, 120);
            List<SkinRefItem> visibleBatch = new List<SkinRefItem>(limit);
            for (int i = 0; i < limit; i++)
            {
                SkinRefItem it = _filtered[i];
                visibleBatch.Add(it);
                ListViewItem lvi = new ListViewItem(it.DisplayLabel, 0);
                lvi.Tag = it;
                _lvSkins.Items.Add(lvi);
            }
            _lvSkins.EndUpdate();

            _lblCount.Text = _filtered.Count > limit
                ? string.Format("{0}/{1}", limit, _filtered.Count)
                : string.Format("{0} {1}", _filtered.Count, L10n.T("ảnh", "skins"));

            // Background thumbnail loader (never freezes UI)
            Thread th = new Thread(delegate()
            {
                for (int i = 0; i < visibleBatch.Count; i++)
                {
                    if (_closed || gen != _renderGen) return;
                    SkinRefItem it = visibleBatch[i];
                    string localPath = EnsureLocalImageFile(it, false);
                    if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath)) continue;
                    Bitmap thumb = CreateThumb(localPath, 92, 126, it.IsNew);
                    int idx = i;
                    try
                    {
                        BeginInvoke(new Action(delegate
                        {
                            if (_closed || gen != _renderGen || idx >= _lvSkins.Items.Count)
                            {
                                thumb.Dispose();
                                return;
                            }
                            int imgIndex = _thumbs.Images.Count;
                            _thumbs.Images.Add(thumb);
                            _lvSkins.Items[idx].ImageIndex = imgIndex;
                        }));
                    }
                    catch { thumb.Dispose(); return; }
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void LvSkins_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_lvSkins.SelectedItems.Count == 0) return;
            SkinRefItem it = _lvSkins.SelectedItems[0].Tag as SkinRefItem;
            if (it == null) return;

            _lblSelName.Text = (it.IsNew ? "[NEW] " : "") + it.Name;
            _lblSelPath.Text = it.FileKey;
            _btnApply.Enabled = false;
            _btnOpenDir.Enabled = false;

            Thread th = new Thread(delegate()
            {
                string fp = EnsureLocalImageFile(it, false);
                if (_closed || string.IsNullOrEmpty(fp) || !File.Exists(fp)) return;
                try
                {
                    byte[] data = File.ReadAllBytes(fp);
                    Bitmap bmp = TamgCrypto.BytesToIndependentBitmap(data);
                    BeginInvoke(new Action(delegate
                    {
                        if (_closed) { bmp.Dispose(); return; }
                        SelectedImagePath = fp;
                        if (_picPreview.Image != null)
                        {
                            Image old = _picPreview.Image;
                            _picPreview.Image = null;
                            old.Dispose();
                        }
                        _picPreview.Image = bmp;
                        _btnApply.Enabled = true;
                        _btnOpenDir.Enabled = true;
                    }));
                }
                catch { }
            });
            th.IsBackground = true;
            th.Start();
        }

        private string EnsureLocalImageFile(SkinRefItem it, bool faceSlot)
        {
            string rel = faceSlot ? it.FaceRelUrl : it.BigRelUrl;
            if (string.IsNullOrEmpty(rel)) return null;
            string cleanRel = rel.TrimStart('.', '/').Replace('/', Path.DirectorySeparatorChar);

            if (_localWebPublicDir != null)
            {
                string devFile = Path.Combine(_localWebPublicDir, cleanRel);
                if (File.Exists(devFile)) return devFile;
            }

            string sub = faceSlot ? "face" : "big";
            string dstDir = Path.Combine(_cacheDir, sub);
            if (!Directory.Exists(dstDir)) Directory.CreateDirectory(dstDir);
            string cached = Path.Combine(dstDir, it.Id + ".png");
            if (File.Exists(cached)) return cached;

            try
            {
                string url = OnlineBaseUrl + rel.TrimStart('.', '/');
                byte[] bytes = DownloadBytes(url);
                if (bytes != null && bytes.Length > 8)
                {
                    File.WriteAllBytes(cached, bytes);
                    return cached;
                }
            }
            catch { }
            return null;
        }

        private static string DownloadText(string url)
        {
            byte[] data = DownloadBytes(url);
            return data != null ? Encoding.UTF8.GetString(data) : null;
        }

        private static byte[] DownloadBytes(string url)
        {
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls; } catch { }
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.UserAgent = "MagicOnline-AssetStudio/" + UpdateManager.CurrentVersion;
            req.KeepAlive = false;
            req.Timeout = 12000;
            req.ReadWriteTimeout = 15000;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream rs = resp.GetResponseStream())
            using (MemoryStream ms = new MemoryStream())
            {
                byte[] buf = new byte[16384];
                int n;
                while ((n = rs.Read(buf, 0, buf.Length)) > 0) ms.Write(buf, 0, n);
                return ms.ToArray();
            }
        }

        private static List<SkinRefItem> ParseSkinsJson(string json)
        {
            List<SkinRefItem> list = new List<SkinRefItem>();
            if (string.IsNullOrEmpty(json)) return list;

            MatchCollection objs = Regex.Matches(json, "\\{[^{}]+\\}");
            for (int i = 0; i < objs.Count; i++)
            {
                string o = objs[i].Value;
                string id = ExtractStr(o, "id");
                string name = ExtractStr(o, "name");
                string fileKey = ExtractStr(o, "fileKey");
                string big = ExtractStr(o, "big");
                string face = ExtractStr(o, "face");
                if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(big)) continue;
                bool isNew = Regex.IsMatch(o, "\"isNew\"\\s*:\\s*true", RegexOptions.IgnoreCase);
                list.Add(new SkinRefItem
                {
                    Id = id,
                    Name = name,
                    FileKey = fileKey,
                    BigRelUrl = big,
                    FaceRelUrl = face,
                    HasFace = !string.IsNullOrEmpty(face),
                    IsNew = isNew
                });
            }
            return list;
        }

        private static string ExtractStr(string obj, string key)
        {
            Match m = Regex.Match(obj, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            if (!m.Success) return "";
            return m.Groups[1].Value.Replace("\\\"", "\"").Replace("\\/", "/").Replace("\\\\", "\\");
        }

        private static Bitmap CreatePlaceholderThumb(int tw, int th)
        {
            Bitmap canvas = new Bitmap(tw, th);
            using (Graphics g = Graphics.FromImage(canvas))
            {
                g.Clear(Color.FromArgb(24, 30, 46));
            }
            return canvas;
        }

        private static Bitmap CreateThumb(string path, int tw, int th, bool isNew)
        {
            Bitmap canvas = new Bitmap(tw, th);
            try
            {
                using (Graphics g = Graphics.FromImage(canvas))
                {
                    g.Clear(Color.FromArgb(24, 30, 46));
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    using (FileStream fs = File.OpenRead(path))
                    using (Image src = Image.FromStream(fs, false, false))
                    {
                        float scale = Math.Min((float)tw / src.Width, (float)th / src.Height);
                        int dw = Math.Max(1, (int)(src.Width * scale));
                        int dh = Math.Max(1, (int)(src.Height * scale));
                        g.DrawImage(src, (tw - dw) / 2, (th - dh) / 2, dw, dh);
                    }
                    if (isNew)
                    {
                        Rectangle badge = new Rectangle(4, 4, 34, 15);
                        using (SolidBrush br = new SolidBrush(Color.FromArgb(225, 29, 72)))
                        using (Font f = new Font("Segoe UI", 6.75f, FontStyle.Bold))
                        {
                            g.FillRectangle(br, badge);
                            TextRenderer.DrawText(g, "NEW", f, badge, Color.White,
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                        }
                    }
                }
            }
            catch { }
            return canvas;
        }
    }
}
