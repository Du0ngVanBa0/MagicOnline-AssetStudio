using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace MagicOnlineAssetStudio
{
    public class AppNotificationItem
    {
        public string Id;
        public string Date;
        public string TitleVi;
        public string TitleEn;
        public string BodyVi;
        public string BodyEn;
        public string TargetAppAction;

        public string Title { get { return L10n.IsEn ? TitleEn : TitleVi; } }
        public string Body { get { return L10n.IsEn ? BodyEn : BodyVi; } }
    }

    public class NotificationStore
    {
        private const string OnlineNotifUrl = "https://du0ngvanba0.github.io/MagicDB/data/notifications.json";
        private readonly string _kitDir;
        private readonly string _readFile;
        private readonly string _cacheFile;
        private readonly HashSet<string> _readIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public List<AppNotificationItem> Items { get; private set; }

        public NotificationStore(string kitDir)
        {
            _kitDir = kitDir;
            string toolsDir = Path.Combine(kitDir, "tools");
            _readFile = Path.Combine(toolsDir, "notifications_read.txt");
            _cacheFile = Path.Combine(toolsDir, "notifications_cache.json");
            Items = new List<AppNotificationItem>();
            LoadReadState();
            Items.Add(CreateDefaultNotification());
        }

        private static AppNotificationItem CreateDefaultNotification()
        {
            return new AppNotificationItem
            {
                Id = "2026-12-16-skins-22-classic",
                Date = "2026-12-16",
                TitleVi = "Cập nhật Kho Ảnh Mod (+22 ảnh mới)",
                TitleEn = "Mod Skin Gallery Updated (+22 Skins)",
                BodyVi = "Vừa cập nhật thêm 22 ảnh từ game gốc vào kho mod (Brandish, Laxus, Gray, Natsu, Lucy, Zeref, Erza, Wendy, Mavis...). Bấm để mở kho mod ngay!",
                BodyEn = "Just added 22 classic original game artworks to the Mod Skin Gallery (Brandish, Laxus, Gray, Natsu, Lucy, Zeref, Erza, Wendy, Mavis...). Click to open Skin Gallery!",
                TargetAppAction = "open_skin_gallery"
            };
        }

        public int UnreadCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < Items.Count; i++)
                {
                    if (!_readIds.Contains(Items[i].Id)) c++;
                }
                return c;
            }
        }

        public bool IsRead(string id)
        {
            return !string.IsNullOrEmpty(id) && _readIds.Contains(id);
        }

        public void MarkRead(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (_readIds.Add(id)) SaveReadState();
        }

        public void ToggleRead(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (_readIds.Contains(id)) _readIds.Remove(id);
            else _readIds.Add(id);
            SaveReadState();
        }

        public void MarkAllRead()
        {
            bool changed = false;
            for (int i = 0; i < Items.Count; i++)
            {
                if (_readIds.Add(Items[i].Id)) changed = true;
            }
            if (changed) SaveReadState();
        }

        public void RefreshFromSource()
        {
            string json = null;
            try
            {
                string parentDir = Path.GetDirectoryName(_kitDir.TrimEnd('\\', '/')) ?? _kitDir;
                string localJson = Path.Combine(parentDir, "MagicOnline-Web", "public", "data", "notifications.json");
                if (File.Exists(localJson))
                {
                    json = File.ReadAllText(localJson, Encoding.UTF8);
                }
                else
                {
                    try
                    {
                        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls;
                        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(OnlineNotifUrl);
                        req.Method = "GET";
                        req.UserAgent = "MagicOnline-AssetStudio/" + UpdateManager.CurrentVersion;
                        req.KeepAlive = false;
                        req.Timeout = 8000;
                        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                        using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        {
                            json = sr.ReadToEnd();
                        }
                        if (!string.IsNullOrEmpty(json))
                        {
                            try { File.WriteAllText(_cacheFile, json, Encoding.UTF8); } catch { }
                        }
                    }
                    catch
                    {
                        if (File.Exists(_cacheFile)) json = File.ReadAllText(_cacheFile, Encoding.UTF8);
                    }
                }
            }
            catch { }

            List<AppNotificationItem> parsed = ParseJson(json);
            if (parsed.Count > 0)
            {
                Items = parsed;
            }
        }

        public static List<AppNotificationItem> ParseJson(string json)
        {
            List<AppNotificationItem> list = new List<AppNotificationItem>();
            if (string.IsNullOrEmpty(json)) return list;

            MatchCollection objs = Regex.Matches(json, "\\{[^{}]+\\}");
            for (int i = 0; i < objs.Count; i++)
            {
                string o = objs[i].Value;
                string id = ExtractStr(o, "id");
                string titleVi = ExtractStr(o, "titleVi");
                string titleEn = ExtractStr(o, "titleEn");
                if (string.IsNullOrEmpty(id) || (string.IsNullOrEmpty(titleVi) && string.IsNullOrEmpty(titleEn)))
                    continue;
                list.Add(new AppNotificationItem
                {
                    Id = id,
                    Date = ExtractStr(o, "date"),
                    TitleVi = string.IsNullOrEmpty(titleVi) ? titleEn : titleVi,
                    TitleEn = string.IsNullOrEmpty(titleEn) ? titleVi : titleEn,
                    BodyVi = ExtractStr(o, "bodyVi"),
                    BodyEn = ExtractStr(o, "bodyEn"),
                    TargetAppAction = ExtractStr(o, "targetAppAction")
                });
            }
            return list;
        }

        private static string ExtractStr(string obj, string key)
        {
            Match m = Regex.Match(obj, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            if (!m.Success) return "";
            return m.Groups[1].Value.Replace("\\\"", "\"").Replace("\\n", "\n").Replace("\\/", "/").Replace("\\\\", "\\");
        }

        private void LoadReadState()
        {
            _readIds.Clear();
            try
            {
                if (!File.Exists(_readFile)) return;
                string[] lines = File.ReadAllLines(_readFile, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string s = lines[i].Trim();
                    if (!string.IsNullOrEmpty(s)) _readIds.Add(s);
                }
            }
            catch { }
        }

        private void SaveReadState()
        {
            try
            {
                string dir = Path.GetDirectoryName(_readFile);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                List<string> arr = new List<string>(_readIds);
                File.WriteAllLines(_readFile, arr.ToArray(), Encoding.UTF8);
            }
            catch { }
        }
    }

    public class NotificationBellButton : Control
    {
        private bool _hover = false;
        private int _unreadCount = 0;

        public int UnreadCount
        {
            get { return _unreadCount; }
            set { _unreadCount = Math.Max(0, value); Invalidate(); }
        }

        public NotificationBellButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(40, 38);
            Cursor = Cursors.Hand;
            BackColor = UiTheme.AppBg;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : UiTheme.AppBg);

            Rectangle pill = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = RoundedRect(pill, 17))
            using (SolidBrush bg = new SolidBrush(_hover ? UiTheme.PrimarySoftBg : Color.White))
            using (Pen bd = new Pen(_hover ? UiTheme.Primary : UiTheme.SoftBorder, 1f))
            {
                g.FillPath(bg, path);
                g.DrawPath(bd, path);
            }

            // Bell vector icon centered
            float cx = Width / 2f;
            float cy = Height / 2f;
            Color iconColor = _unreadCount > 0 ? UiTheme.Primary : UiTheme.TextMain;
            using (Pen pen = new Pen(iconColor, 1.8f))
            using (SolidBrush br = new SolidBrush(iconColor))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                // Bell dome
                g.DrawArc(pen, cx - 5.5f, cy - 7.5f, 11f, 11f, 180, 180);
                g.DrawLine(pen, cx - 5.5f, cy - 2f, cx - 7f, cy + 4.5f);
                g.DrawLine(pen, cx + 5.5f, cy - 2f, cx + 7f, cy + 4.5f);
                g.DrawLine(pen, cx - 7.5f, cy + 4.5f, cx + 7.5f, cy + 4.5f);
                // Clapper
                g.FillEllipse(br, cx - 2f, cy + 5.5f, 4f, 3.2f);
            }

            // Unread badge
            if (_unreadCount > 0)
            {
                string txt = _unreadCount > 9 ? "9+" : _unreadCount.ToString();
                Rectangle badge = new Rectangle(Width - 18, 0, 17, 17);
                using (SolidBrush rb = new SolidBrush(Color.FromArgb(220, 38, 38)))
                using (Pen wb = new Pen(Color.White, 1.5f))
                using (Font f = new Font("Segoe UI", 7.25f, FontStyle.Bold))
                {
                    g.FillEllipse(rb, badge);
                    g.DrawEllipse(wb, badge);
                    TextRenderer.DrawText(g, txt, f, badge, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
        }

        private static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    public class NotificationDialog : Form
    {
        private readonly NotificationStore _store;
        private Panel _listHost;
        private Label _lblUnread;
        private ModernButton _btnMarkAll;

        public string SelectedAction { get; private set; }

        public NotificationDialog(NotificationStore store, Icon appIcon)
        {
            _store = store;
            if (appIcon != null) Icon = appIcon;

            Text = L10n.T("Thông Báo — MagicOnline Asset Studio", "Notifications — MagicOnline Asset Studio");
            Size = new Size(520, 440);
            MinimumSize = new Size(460, 360);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = UiTheme.AppBg;
            Font = new Font("Segoe UI", 9.25f);

            BuildUi();
            RenderItems();
        }

        private void BuildUi()
        {
            Panel top = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.White,
                Padding = new Padding(16, 12, 16, 10)
            };
            top.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(UiTheme.CardBorder, 1f))
                {
                    e.Graphics.DrawLine(p, 0, top.Height - 1, top.Width, top.Height - 1);
                }
            };

            Label lblTitle = new Label
            {
                Text = L10n.T("Thông báo mới", "Notifications"),
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                Location = new Point(16, 15),
                AutoSize = true
            };

            _lblUnread = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                BackColor = UiTheme.PrimarySoftBg,
                ForeColor = UiTheme.PrimarySoftFg,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(144, 17),
                Size = new Size(88, 22)
            };

            _btnMarkAll = new ModernButton
            {
                Text = L10n.T("Đọc tất cả", "Mark all read"),
                Kind = ModernButtonKind.Soft,
                CornerRadius = 8,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                Size = new Size(116, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(top.Width - 132, 12)
            };
            _btnMarkAll.Click += delegate
            {
                _store.MarkAllRead();
                RenderItems();
            };

            top.Controls.AddRange(new Control[] { lblTitle, _lblUnread, _btnMarkAll });

            _listHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(14),
                BackColor = UiTheme.AppBg
            };

            Controls.Add(_listHost);
            Controls.Add(top);
        }

        private void RenderItems()
        {
            _listHost.SuspendLayout();
            _listHost.Controls.Clear();

            int unread = _store.UnreadCount;
            _lblUnread.Visible = unread > 0;
            _lblUnread.Text = unread + " " + L10n.T("chưa đọc", "unread");
            _btnMarkAll.Enabled = unread > 0;

            int y = 12;
            int w = _listHost.ClientSize.Width - 28;
            if (w < 380) w = 456;

            if (_store.Items.Count == 0)
            {
                Label empty = new Label
                {
                    Text = L10n.T("Chưa có thông báo nào.", "No notifications yet."),
                    ForeColor = UiTheme.TextMuted,
                    Location = new Point(16, 28),
                    AutoSize = true
                };
                _listHost.Controls.Add(empty);
            }
            else
            {
                for (int i = 0; i < _store.Items.Count; i++)
                {
                    AppNotificationItem item = _store.Items[i];
                    bool isRead = _store.IsRead(item.Id);

                    CardPanel card = new CardPanel
                    {
                        Location = new Point(14, y),
                        Width = w,
                        Height = 114,
                        CornerRadius = 10,
                        FillColor = isRead ? Color.White : UiTheme.PrimarySoftBg,
                        BorderColor = isRead ? UiTheme.CardBorder : Color.FromArgb(147, 197, 253),
                        Cursor = Cursors.Hand
                    };

                    Panel dot = new Panel
                    {
                        Location = new Point(14, 17),
                        Size = new Size(9, 9),
                        BackColor = isRead ? Color.FromArgb(180, 190, 205) : UiTheme.Primary
                    };

                    Label lTitle = new Label
                    {
                        Text = item.Title,
                        Font = new Font("Segoe UI", 9.5f, isRead ? FontStyle.Regular : FontStyle.Bold),
                        ForeColor = isRead ? UiTheme.TextMuted : UiTheme.TextMain,
                        Location = new Point(30, 11),
                        Size = new Size(w - 44, 22),
                        BackColor = Color.Transparent,
                        Cursor = Cursors.Hand,
                        UseMnemonic = false
                    };

                    Label lBody = new Label
                    {
                        Text = item.Body,
                        Font = new Font("Segoe UI", 8.5f),
                        ForeColor = UiTheme.TextMain,
                        Location = new Point(30, 35),
                        Size = new Size(w - 44, 44),
                        BackColor = Color.Transparent,
                        Cursor = Cursors.Hand,
                        UseMnemonic = false
                    };

                    Label lMeta = new Label
                    {
                        Text = string.Format("{0}  •  {1}  •  {2}",
                            item.Date,
                            isRead ? L10n.T("Đã đọc", "Read") : L10n.T("Chưa đọc", "Unread"),
                            L10n.T("Bấm để mở ngay →", "Click to open →")),
                        Font = new Font("Segoe UI", 7.75f, FontStyle.Bold),
                        ForeColor = isRead ? UiTheme.TextMuted : UiTheme.PrimarySoftFg,
                        Location = new Point(30, 84),
                        Size = new Size(w - 160, 20),
                        BackColor = Color.Transparent,
                        Cursor = Cursors.Hand
                    };

                    LinkLabel lnkToggle = new LinkLabel
                    {
                        Text = isRead ? L10n.T("Chưa đọc", "Mark unread") : L10n.T("Đã đọc", "Mark read"),
                        Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                        LinkColor = UiTheme.Primary,
                        ActiveLinkColor = UiTheme.PrimaryHover,
                        LinkBehavior = LinkBehavior.HoverUnderline,
                        AutoSize = true,
                        Location = new Point(w - 104, 84),
                        BackColor = Color.Transparent
                    };
                    string capturedId = item.Id;
                    lnkToggle.LinkClicked += delegate
                    {
                        _store.ToggleRead(capturedId);
                        RenderItems();
                    };

                    AppNotificationItem capturedItem = item;
                    EventHandler onOpen = delegate
                    {
                        _store.MarkRead(capturedItem.Id);
                        SelectedAction = capturedItem.TargetAppAction;
                        DialogResult = DialogResult.OK;
                        Close();
                    };
                    card.Click += onOpen;
                    dot.Click += onOpen;
                    lTitle.Click += onOpen;
                    lBody.Click += onOpen;
                    lMeta.Click += onOpen;

                    card.Controls.AddRange(new Control[] { dot, lTitle, lBody, lMeta, lnkToggle });
                    _listHost.Controls.Add(card);
                    y += card.Height + 10;
                }
            }

            _listHost.ResumeLayout();
        }
    }
}
