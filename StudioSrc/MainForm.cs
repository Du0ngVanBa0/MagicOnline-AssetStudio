using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace MagicOnlineAssetStudio
{
    public class MainForm : Form
    {
        private const string GitHubUrl = "https://github.com/Du0ngVanBa0";

        private readonly string _kitDir;
        private readonly AssetCatalog _catalog;
        private readonly HeroInfoDatabase _heroDb = new HeroInfoDatabase();
        private readonly string _ffmpegExe;

        // Header
        private Label _lblStats;
        private NotificationStore _notifStore;
        private NotificationBellButton _btnNotif;
        private ModernButton _btnLang;
        private ModernButton _btnHeaderUpdate;
        private ModernButton _btnBuildApk;
        private ModernButton _btnOpenFolder;

        // Left Sidebar Navigation (NO top tabs!)
        private SidebarNavButton _navAssets;
        private SidebarNavButton _navAudio;
        private SidebarNavButton _navLookup;
        private SidebarNavButton _navLog;
        private SidebarNavButton _navInfo;

        // Page Containers
        private Panel _pnlPageHost;
        private Panel _pnlAssetsView;
        private Panel _pnlAudioView;
        private Panel _pnlLookupView;
        private Panel _pnlLogView;
        private Panel _pnlInfoView;

        // View 1: Image & Asset Studio
        private ComboBox _cmbCat;
        private ComboBox _cmbStar;
        private TextBox _txtSearch;
        private CheckBox _chkOnlyEdited;
        private ListBox _lstAssets;
        private Label _lblAssetMeta;

        private Panel _pnlCharSlot;
        private RadioButton _radBigFace;
        private RadioButton _radFace;
        private ModernButton _btnCropFromBigFace;
        private Label _lblSkinRefHint;
        private ModernButton _btnOpenSkinGallery;
        private Label _lblZoomPct;
        private ModernButton _btnGridToggle;

        private ImageEditorControl _editor;
        private ModernButton _btnPickImg;
        private ModernButton _btnFit;
        private ModernButton _btnFill;
        private ModernSlider _trkZoom;
        private CheckBox _chkClipBottom;
        private ModernButton _btnResetCrop;
        private CheckBox _chkRemoveBlack;
        private ModernSlider _trkBlackThresh;
        private Label _lblBlackThresh;
        private ModernButton _btnSaveAsset;
        private ModernButton _btnRestoreAsset;

        private PictureBox _picPreview;
        private Label _lblPreviewCaption;
        private Panel _pnlRightTabs;
        private ModernButton _btnRightTabPreview;
        private ModernButton _btnRightTabHeroInfo;
        private CardPanel _pnlPreviewFrame;
        private HeroInfoPanel _heroInfoPanel;
        private Panel _pnlHeroInfoFooter;
        private ModernButton _btnOpenHeroDialog;
        private bool _showingHeroInfoTab;

        // View 2: Audio & BGM Playlist Studio
        private RadioButton _radBgmPure;
        private RadioButton _radBgmSingle;
        private RadioButton _radBgmSeq;
        private RadioButton _radBgmShuffle;
        private ModernSlider _trkGameBgmVol;
        private Label _lblGameBgmVol;
        private ListView _lvPlaylist;
        private ModernButton _btnPlAdd;
        private ModernButton _btnPlPlay;
        private ModernButton _btnPlBoost;
        private ModernButton _btnPlUp;
        private ModernButton _btnPlDown;
        private ModernButton _btnPlRemove;

        private ComboBox _cmbAudioFilter;
        private TextBox _txtAudioSearch;
        private ListView _lvGameAudio;
        private ModernButton _btnAudioPlay;
        private ModernButton _btnAudioReplace;
        private ModernButton _btnAudioRestore;

        private CheckBox _chkFfmpegNorm;
        private ModernSlider _trkGainDb;
        private Label _lblGainDb;
        private TextBox _txtTrimStart;
        private TextBox _txtTrimEnd;
        private ModernButton _btnProcessFfmpeg;

        private Label _lblNowPlaying;
        private ModernButton _btnMiniStop;
        private Label _lblAudioTime;
        private ProgressBar _prgAudio;

        // View 3: Stage Drop Lookup
        private DropLookupDatabase _dropDb = new DropLookupDatabase();
        private List<DropTargetGroup> _filteredDropGroups = new List<DropTargetGroup>();
        private List<StageDropEntry> _displayedStageHits = new List<StageDropEntry>();
        private Label _lblLookupSearch;
        private Label _lblLookupKind;
        private Label _lblLookupStar;
        private Label _lblLookupDiff;
        private Label _lblLookupDetTitle;
        private TextBox _txtLookupSearch;
        private ComboBox _cmbLookupKind;
        private ComboBox _cmbLookupStar;
        private ComboBox _cmbLookupDiff;
        private CheckBox _chkLookupBonus;
        private ModernButton _btnLookupCopy;
        private Label _lblLookupLeftCount;
        private ListBox _lstLookupItems;
        private PictureBox _picLookupIcon;
        private Label _lblLookupSelTitle;
        private Label _lblLookupSelSub;
        private Label _lblLookupStageHeader;
        private ListView _lvLookupStages;
        private TextBox _txtLookupStageDetail;

        // View 4: Build log
        private TextBox _txtLog;

        // View 4: About / Du0ngVanBa0 & Auto-Update
        private CardPanel _aboutCard;
        private Label _lblUpdateStatus;
        private ModernButton _btnCheckUpdate;
        private ModernButton _btnDoUpdate;
        private ProgressBar _prgUpdate;
        private UpdateInfo _latestUpdate = null;
        private bool _checkingUpdate = false;
        private bool _downloadingUpdate = false;
        private bool _forceUpdateShown = false;

        // State & Performance Cache
        private List<AssetItem> _filteredImages = new List<AssetItem>();
        private List<AssetItem> _filteredAudio = new List<AssetItem>();
        private List<PlaylistTrack> _playlist = new List<PlaylistTrack>();
        private AssetItem _selectedItem = null;
        private bool _updatingUi = false;
        private bool _isBuilding = false;
        private System.Windows.Forms.Timer _audioTimer;
        private System.Windows.Forms.Timer _previewHqTimer;
        private System.Windows.Forms.Timer _blackThreshTimer;
        private int _lastPreviewTick = 0;

        private Bitmap _previewSurface;
        private Bitmap _pvQFrm;
        private Bitmap _pvSqFrm;
        private Bitmap _pvOtherSlot;
        private Bitmap _pvSampleHero;
        private Bitmap _pvSampleFace;

        public MainForm(string kitDir)
        {
            _kitDir = kitDir;
            _catalog = new AssetCatalog(kitDir);
            L10n.LoadPreference(_catalog.ToolsDir);
            _catalog.Load();
            _heroDb.LoadFromAssets(_catalog.AssetsDir);
            _notifStore = new NotificationStore(_kitDir);
            _ffmpegExe = AudioHelper.FindFfmpeg(_catalog.ToolsDir);

            Text = string.Format("MagicOnline Asset Studio v{0} — Tùy Biến Ảnh, Khung, Trang Bị & Nhạc Nền", UpdateManager.CurrentVersion);
            Size = new Size(1360, 860);
            MinimumSize = new Size(1220, 760);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UiTheme.AppBg;
            ForeColor = UiTheme.TextMain;
            Font = new Font("Segoe UI", 9.25f);
            LoadAppIcon();

            _previewHqTimer = new System.Windows.Forms.Timer();
            _previewHqTimer.Interval = 110;
            _previewHqTimer.Tick += delegate
            {
                _previewHqTimer.Stop();
                RenderCompositePreview(true);
            };

            _blackThreshTimer = new System.Windows.Forms.Timer();
            _blackThreshTimer.Interval = 65;
            _blackThreshTimer.Tick += delegate
            {
                _blackThreshTimer.Stop();
                if (_chkRemoveBlack.Checked) _editor.SetBlackRemoval(true, _trkBlackThresh.Value);
            };

            BuildUi();
            ApplyLanguage();
            SwitchPage(0);
            LoadDefaultBgmIfExists();
            PopulateImageList();
            PopulateAudioList();
            RefreshStats();

            _audioTimer = new System.Windows.Forms.Timer();
            _audioTimer.Interval = 250;
            _audioTimer.Tick += AudioTimer_Tick;
            _audioTimer.Start();

            FormClosing += delegate
            {
                AudioHelper.Stop();
                DisposePreviewCache();
                if (_previewSurface != null) { _previewSurface.Dispose(); _previewSurface = null; }
                if (_picLookupIcon != null && _picLookupIcon.Image != null)
                {
                    Image im = _picLookupIcon.Image;
                    _picLookupIcon.Image = null;
                    im.Dispose();
                }
            };
            Shown += delegate
            {
                RunUpdateCheck(true);
                RefreshNotificationsAsync();
            };
        }

        private void LoadAppIcon()
        {
            try
            {
                string icoFile = Path.Combine(_kitDir, "StudioSrc", "app_icon.ico");
                if (File.Exists(icoFile))
                {
                    Icon = new Icon(icoFile);
                    return;
                }
                Icon extracted = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (extracted != null) Icon = extracted;
            }
            catch { }
        }

        private Image LoadHeaderLogoBitmap()
        {
            try
            {
                string pngFile = Path.Combine(_kitDir, "StudioSrc", "app_icon.png");
                if (File.Exists(pngFile))
                {
                    return TamgCrypto.BytesToIndependentBitmap(File.ReadAllBytes(pngFile));
                }
                string natsuFace = _catalog.GetAssetPath(TamgCrypto.GetMd5Hex("images/face/nazi6.png"));
                if (File.Exists(natsuFace))
                {
                    return TamgCrypto.LoadBitmapFromAssetFile(natsuFace);
                }
            }
            catch { }
            return null;
        }

        private void BuildUi()
        {
            // 1. Clean Top Header Bar (NO tab strip underneath!)
            Panel topBar = new Panel
            {
                Dock = DockStyle.Top,
                Size = new Size(1344, 68),
                BackColor = UiTheme.AppBg
            };
            topBar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Color.FromArgb(222, 231, 244), 1f))
                {
                    e.Graphics.DrawLine(p, 0, topBar.Height - 1, topBar.Width, topBar.Height - 1);
                }
            };

            StudioLogoBadge logo = new StudioLogoBadge
            {
                Location = new Point(18, 13),
                LogoImage = LoadHeaderLogoBitmap()
            };

            Label lblTitle = new Label
            {
                Text = "MAGICONLINE ASSET STUDIO",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                AutoSize = true,
                Location = new Point(70, 12)
            };
            _lblStats = new Label
            {
                Text = "...",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(71, 38)
            };

            _btnHeaderUpdate = new ModernButton
            {
                Text = "Cập nhật mới",
                Kind = ModernButtonKind.Success,
                Glyph = GlyphKind.Save,
                CornerRadius = 18,
                Size = new Size(148, 38),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(topBar.Width - 644, 15),
                Visible = false
            };
            _btnHeaderUpdate.Click += delegate
            {
                SwitchPage(4);
                if (_latestUpdate != null && _latestUpdate.HasUpdate) BtnDoUpdate_Click(null, EventArgs.Empty);
            };

            _btnNotif = new NotificationBellButton
            {
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(topBar.Width - 486, 15),
                UnreadCount = _notifStore.UnreadCount
            };
            _btnNotif.Click += BtnNotif_Click;

            _btnLang = new ModernButton
            {
                Text = "VI / EN",
                Kind = ModernButtonKind.Soft,
                CornerRadius = 18,
                Size = new Size(76, 38),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(topBar.Width - 436, 15)
            };
            _btnLang.Click += delegate
            {
                L10n.IsEn = !L10n.IsEn;
                L10n.SavePreference(_catalog.ToolsDir);
                ApplyLanguage();
            };

            _btnBuildApk = new ModernButton
            {
                Text = "Xuất APK (Build + Sign)",
                Kind = ModernButtonKind.Primary,
                Glyph = GlyphKind.Rocket,
                CornerRadius = 18,
                Size = new Size(194, 38),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(topBar.Width - 350, 15)
            };
            _btnBuildApk.Click += BtnBuildApk_Click;

            _btnOpenFolder = new ModernButton
            {
                Text = "Mở Thư mục",
                Kind = ModernButtonKind.Soft,
                Glyph = GlyphKind.Folder,
                CornerRadius = 18,
                Size = new Size(132, 38),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(topBar.Width - 146, 15)
            };
            _btnOpenFolder.Click += delegate { Process.Start("explorer.exe", _kitDir); };

            topBar.Controls.AddRange(new Control[] { logo, lblTitle, _lblStats, _btnHeaderUpdate, _btnNotif, _btnLang, _btnBuildApk, _btnOpenFolder });

            // 2. Left Vertical Navigation Sidebar (Sole navigation — clean, modern!)
            Panel sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 82,
                BackColor = UiTheme.SidebarBg
            };
            sidebar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Color.FromArgb(222, 231, 244), 1f))
                {
                    e.Graphics.DrawLine(p, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
                }
            };

            _navAssets = new SidebarNavButton { Text = "Tài Nguyên", IconKind = SidebarIconKind.Assets, Location = new Point(5, 16) };
            _navAudio = new SidebarNavButton { Text = "Âm Thanh", IconKind = SidebarIconKind.Audio, Location = new Point(5, 86) };
            _navLookup = new SidebarNavButton { Text = "Tra Cứu Ải", IconKind = SidebarIconKind.Lookup, Location = new Point(5, 156) };
            _navLog = new SidebarNavButton { Text = "Nhật Ký", IconKind = SidebarIconKind.BuildLog, Location = new Point(5, 226) };
            _navInfo = new SidebarNavButton { Text = "Thông Tin", IconKind = SidebarIconKind.Info, Location = new Point(5, 296) };

            _navAssets.Click += delegate { SwitchPage(0); };
            _navAudio.Click += delegate { SwitchPage(1); };
            _navLookup.Click += delegate { SwitchPage(2); };
            _navLog.Click += delegate { SwitchPage(3); };
            _navInfo.Click += delegate { SwitchPage(4); };

            Label lblSideVer = new Label
            {
                Text = "v" + UpdateManager.CurrentVersion + "\r\n♥ DVB",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextSubtle,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Bottom,
                Height = 40
            };

            sidebar.Controls.AddRange(new Control[] { _navAssets, _navAudio, _navLookup, _navLog, _navInfo, lblSideVer });

            // 3. Main Page Host
            _pnlPageHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.AppBg,
                Padding = new Padding(12)
            };

            _pnlAssetsView = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.AppBg };
            _pnlAudioView = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.AppBg, Visible = false };
            _pnlLookupView = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.AppBg, Visible = false };
            _pnlLogView = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.AppBg, Visible = false };
            _pnlInfoView = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.AppBg, Visible = false };

            BuildAssetsPage(_pnlAssetsView);
            BuildAudioPage(_pnlAudioView);
            BuildLookupPage(_pnlLookupView);
            BuildLogPage(_pnlLogView);
            BuildInfoPage(_pnlInfoView);

            _pnlPageHost.Controls.Add(_pnlInfoView);
            _pnlPageHost.Controls.Add(_pnlLogView);
            _pnlPageHost.Controls.Add(_pnlLookupView);
            _pnlPageHost.Controls.Add(_pnlAudioView);
            _pnlPageHost.Controls.Add(_pnlAssetsView);

            Controls.Add(_pnlPageHost);
            Controls.Add(sidebar);
            Controls.Add(topBar);
        }

        private void SwitchPage(int idx)
        {
            _navAssets.Active = (idx == 0);
            _navAudio.Active = (idx == 1);
            _navLookup.Active = (idx == 2);
            _navLog.Active = (idx == 3);
            _navInfo.Active = (idx == 4);

            _pnlAssetsView.Visible = (idx == 0);
            _pnlAudioView.Visible = (idx == 1);
            _pnlLookupView.Visible = (idx == 2);
            _pnlLogView.Visible = (idx == 3);
            _pnlInfoView.Visible = (idx == 4);

            if (idx == 2) EnsureLookupLoaded();
            if (idx == 4) CenterAboutCard();
        }

        private void BuildAssetsPage(Panel page)
        {
            // Left Card: Asset Browser
            CardPanel cardLeft = new CardPanel
            {
                Dock = DockStyle.Left,
                Width = 316,
                Padding = new Padding(14)
            };

            Panel pnlLeftInner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            Label lCat = new Label
            {
                Text = "Danh mục",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                AutoSize = true,
                Location = new Point(2, 7)
            };
            _cmbCat = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(82, 4),
                Width = 204,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                FlatStyle = FlatStyle.Flat
            };
            _cmbCat.Items.AddRange(new object[]
            {
                "Nhân vật (302 tướng)",
                "Khung sao & Thẻ (31)",
                "Trang bị (89)",
                "Đạo cụ & Vật phẩm (84)",
                "Hình nền (46)",
                "Nút & Giao diện UI (773)",
                "Ảnh khác MD5 (2.422)",
                "Tất cả tài nguyên ảnh"
            });
            _cmbCat.SelectedIndex = 0;
            _cmbCat.SelectedIndexChanged += delegate { PopulateImageList(); };

            Label lSearch = new Label
            {
                Text = "Tìm:",
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(2, 41)
            };
            _txtSearch = new TextBox
            {
                Location = new Point(40, 38),
                Width = 160,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                BorderStyle = BorderStyle.FixedSingle
            };
            _txtSearch.TextChanged += delegate { PopulateImageList(); };

            _cmbStar = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(208, 38),
                Width = 78,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                FlatStyle = FlatStyle.Flat
            };
            _cmbStar.Items.AddRange(new object[] { "Tất cả", "8★", "7★", "6★", "5★", "4★", "3★", "2★", "1★" });
            _cmbStar.SelectedIndex = 0;
            _cmbStar.SelectedIndexChanged += delegate { PopulateImageList(); };

            _chkOnlyEdited = new CheckBox
            {
                Text = "Chỉ hiện mục đã sửa (khác bản gốc)",
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(2, 70)
            };
            _chkOnlyEdited.CheckedChanged += delegate { PopulateImageList(); };

            Panel pnlLeftTop = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = Color.White };
            pnlLeftTop.Controls.AddRange(new Control[] { lCat, _cmbCat, lSearch, _txtSearch, _cmbStar, _chkOnlyEdited });

            _lstAssets = new ListBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                ForeColor = UiTheme.TextMain,
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 28
            };
            _lstAssets.DrawItem += LstAssets_DrawItem;
            _lstAssets.SelectedIndexChanged += LstAssets_SelectedIndexChanged;

            _lblAssetMeta = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMuted,
                Font = new Font("Consolas", 8f),
                Padding = new Padding(6, 5, 6, 4),
                Text = "Chọn một tài nguyên để xem & chỉnh sửa...",
                UseMnemonic = false
            };

            pnlLeftInner.Controls.Add(_lstAssets);
            pnlLeftInner.Controls.Add(pnlLeftTop);
            pnlLeftInner.Controls.Add(_lblAssetMeta);
            cardLeft.Controls.Add(pnlLeftInner);

            // Right Card: Live Preview + Full In-Game Hero Info
            CardPanel cardRight = new CardPanel
            {
                Dock = DockStyle.Right,
                Width = 378,
                Padding = new Padding(14)
            };

            Panel pnlRightInner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            Panel pnlPrevHeader = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = Color.White };
            pnlPrevHeader.Paint += delegate(object s, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush gb = new SolidBrush(UiTheme.LiveGreen))
                {
                    e.Graphics.FillEllipse(gb, 2, 9, 10, 10);
                }
            };
            Label lPrevTitle = new Label
            {
                Text = "XEM TRƯỚC & THÔNG TIN TƯỚNG",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                AutoSize = true,
                Location = new Point(18, 6)
            };
            pnlPrevHeader.Controls.Add(lPrevTitle);

            // Segmented Switcher for Heroes: [Live Preview] | [Hero Info]
            _pnlRightTabs = new Panel
            {
                Dock = DockStyle.Top,
                Height = 38,
                BackColor = Color.White,
                Padding = new Padding(0, 2, 0, 6)
            };
            _btnRightTabPreview = new ModernButton
            {
                Text = "Xem trước 1:1",
                Kind = ModernButtonKind.Primary,
                Location = new Point(0, 2),
                Size = new Size(168, 30)
            };
            _btnRightTabPreview.Click += delegate { SetRightPanelMode(false); };

            _btnRightTabHeroInfo = new ModernButton
            {
                Text = "Thông tin tướng",
                Kind = ModernButtonKind.Soft,
                Location = new Point(176, 2),
                Size = new Size(172, 30)
            };
            _btnRightTabHeroInfo.Click += delegate { SetRightPanelMode(true); };
            _pnlRightTabs.Controls.AddRange(new Control[] { _btnRightTabPreview, _btnRightTabHeroInfo });

            _lblPreviewCaption = new Label
            {
                Text = "Ghép chuẩn 1:1 theo thứ tự lớp hiển thị thật trong game",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                BackColor = Color.White,
                Dock = DockStyle.Bottom,
                Height = 34,
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false
            };

            _pnlHeroInfoFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Color.White
            };
            _btnOpenHeroDialog = new ModernButton
            {
                Text = "Xem Full Thông Tin Tướng (Skill / Awake / Kích duyên)",
                Kind = ModernButtonKind.Soft,
                Dock = DockStyle.Fill
            };
            _btnOpenHeroDialog.Click += BtnOpenHeroDialog_Click;
            _pnlHeroInfoFooter.Controls.Add(_btnOpenHeroDialog);

            Panel pnlRightBody = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            _pnlPreviewFrame = new CardPanel
            {
                Dock = DockStyle.Fill,
                FillColor = UiTheme.PreviewNavy,
                BorderColor = Color.FromArgb(30, 41, 59),
                CornerRadius = 12,
                Padding = new Padding(6)
            };
            _picPreview = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.PreviewNavy,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            _pnlPreviewFrame.Controls.Add(_picPreview);

            _heroInfoPanel = new HeroInfoPanel
            {
                Dock = DockStyle.Fill,
                Visible = false
            };

            pnlRightBody.Controls.Add(_pnlPreviewFrame);
            pnlRightBody.Controls.Add(_heroInfoPanel);

            pnlRightInner.Controls.Add(pnlRightBody);
            pnlRightInner.Controls.Add(_pnlRightTabs);
            pnlRightInner.Controls.Add(pnlPrevHeader);
            pnlRightInner.Controls.Add(_lblPreviewCaption);
            pnlRightInner.Controls.Add(_pnlHeroInfoFooter);
            cardRight.Controls.Add(pnlRightInner);

            // Center Card: Editor Canvas & Tools
            Panel pnlCenterWrap = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.AppBg,
                Padding = new Padding(12, 0, 12, 0)
            };
            CardPanel cardCenter = new CardPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14)
            };
            Panel pnlCenterInner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            // Top mini toolbar (Hero slot toggle on left + zoom/grid quick controls on right — just like mockup!)
            Panel pnlTopTools = new Panel
            {
                Dock = DockStyle.Top,
                Size = new Size(600, 42),
                BackColor = Color.White
            };
            pnlTopTools.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(UiTheme.Hairline, 1f))
                {
                    e.Graphics.DrawLine(p, 0, pnlTopTools.Height - 1, pnlTopTools.Width, pnlTopTools.Height - 1);
                }
            };

            _pnlCharSlot = new Panel
            {
                Location = new Point(0, 2),
                Size = new Size(330, 36),
                BackColor = Color.White,
                Visible = false
            };
            _radBigFace = new RadioButton { Text = "Toàn Thân", AutoSize = true, Checked = true, Location = new Point(2, 8), ForeColor = UiTheme.TextMain };
            _radFace = new RadioButton { Text = "Avatar Vuông", AutoSize = true, Location = new Point(92, 8), ForeColor = UiTheme.TextMain };
            _radBigFace.CheckedChanged += delegate { if (_radBigFace.Checked && !_updatingUi) LoadSelectedAssetIntoEditor(); };
            _radFace.CheckedChanged += delegate { if (_radFace.Checked && !_updatingUi) LoadSelectedAssetIntoEditor(); };
            _btnCropFromBigFace = new ModernButton
            {
                Text = "Cắt Avatar",
                Kind = ModernButtonKind.Soft,
                CornerRadius = 8,
                Size = new Size(92, 28),
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                Location = new Point(204, 4)
            };
            _btnCropFromBigFace.Click += BtnCropFromBigFace_Click;
            _pnlCharSlot.Controls.AddRange(new Control[] { _radBigFace, _radFace, _btnCropFromBigFace });

            // Quick right-side toolbar: [100%] [-] [+] [Fit] [Grid]
            Panel pnlQuickZoom = new Panel
            {
                Size = new Size(204, 34),
                BackColor = Color.White,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlTopTools.Width - 204, 4)
            };
            _lblZoomPct = new Label
            {
                Text = "100%",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                BackColor = UiTheme.SoftBg,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(56, 28),
                Location = new Point(0, 2)
            };
            ModernButton btnZoomOut = new ModernButton { Text = "−", Kind = ModernButtonKind.Soft, CornerRadius = 8, Size = new Size(30, 28), Location = new Point(62, 2) };
            btnZoomOut.Click += delegate { _editor.StepZoom(0.90f); SyncZoomSlider(); };

            ModernButton btnZoomIn = new ModernButton { Text = "+", Kind = ModernButtonKind.Soft, CornerRadius = 8, Size = new Size(30, 28), Location = new Point(96, 2) };
            btnZoomIn.Click += delegate { _editor.StepZoom(1.10f); SyncZoomSlider(); };

            ModernButton btnQuickFit = new ModernButton { Text = "", Kind = ModernButtonKind.Soft, Glyph = GlyphKind.Fit, CornerRadius = 8, Size = new Size(32, 28), Location = new Point(132, 2) };
            btnQuickFit.Click += delegate { _editor.FitCenter(); SyncZoomSlider(); };

            _btnGridToggle = new ModernButton { Text = "", Kind = ModernButtonKind.Primary, Glyph = GlyphKind.Grid, CornerRadius = 8, Size = new Size(32, 28), Location = new Point(168, 2) };
            _btnGridToggle.Click += delegate
            {
                _editor.ShowGrid = !_editor.ShowGrid;
                _btnGridToggle.Kind = _editor.ShowGrid ? ModernButtonKind.Primary : ModernButtonKind.Soft;
                _btnGridToggle.Invalidate();
            };

            pnlQuickZoom.Controls.AddRange(new Control[] { _lblZoomPct, btnZoomOut, btnZoomIn, btnQuickFit, _btnGridToggle });
            pnlTopTools.Controls.Add(_pnlCharSlot);
            pnlTopTools.Controls.Add(pnlQuickZoom);

            // Bottom Action Bar (3 clean spacious rows matching mockup!)
            Panel pnlTools = new Panel
            {
                Dock = DockStyle.Bottom,
                Size = new Size(600, 138),
                BackColor = Color.White
            };
            pnlTools.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(UiTheme.Hairline, 1f))
                {
                    e.Graphics.DrawLine(p, 0, 0, pnlTools.Width, 0);
                }
            };

            _btnPickImg = new ModernButton
            {
                Text = "Chọn ảnh từ máy...",
                Kind = ModernButtonKind.Primary,
                Glyph = GlyphKind.Image,
                CornerRadius = 9,
                Size = new Size(156, 34),
                Location = new Point(0, 10)
            };
            _btnPickImg.Click += BtnPickImg_Click;

            _btnFit = new ModernButton
            {
                Text = "Vừa khung",
                Kind = ModernButtonKind.Soft,
                Glyph = GlyphKind.Fit,
                CornerRadius = 9,
                Size = new Size(98, 34),
                Location = new Point(164, 10)
            };
            _btnFit.Click += delegate { _editor.FitCenter(); SyncZoomSlider(); };

            _btnFill = new ModernButton
            {
                Text = "Lấp đầy",
                Kind = ModernButtonKind.Soft,
                Glyph = GlyphKind.Fill,
                CornerRadius = 9,
                Size = new Size(90, 34),
                Location = new Point(268, 10)
            };
            _btnFill.Click += delegate { _editor.FillCropCenter(); SyncZoomSlider(); };

            Label lZoom = new Label { Text = "Zoom:", ForeColor = UiTheme.TextMuted, AutoSize = true, Location = new Point(368, 18) };
            _trkZoom = new ModernSlider
            {
                Minimum = 10,
                Maximum = 400,
                Value = 100,
                Location = new Point(414, 15),
                Size = new Size(180, 24)
            };
            _trkZoom.ValueChanged += delegate { _editor.SetZoom(_trkZoom.Value / 100f); _lblZoomPct.Text = _trkZoom.Value + "%"; };

            _chkClipBottom = new CheckBox
            {
                Text = "Cắt tràn đáy thẻ (y=647)",
                ForeColor = UiTheme.TextMain,
                AutoSize = true,
                Location = new Point(2, 56)
            };
            _chkClipBottom.CheckedChanged += delegate
            {
                if (_updatingUi) return;
                if (_chkClipBottom.Checked) _editor.SetBottomClip(ImageEditorControl.CardPlaqueY);
                else _editor.SetBottomClip(_editor.TargetHeight);
            };

            _btnResetCrop = new ModernButton
            {
                Text = "Đặt lại vùng cắt",
                Kind = ModernButtonKind.Soft,
                Glyph = GlyphKind.Reset,
                CornerRadius = 8,
                Size = new Size(126, 28),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(182, 51)
            };
            _btnResetCrop.Click += delegate { _editor.ResetCropBounds(); };

            Label lCropHint = new Label
            {
                Text = "Mẹo: Kéo vạch vàng ↕ hoặc 4 cạnh để cắt",
                AutoSize = true,
                Location = new Point(314, 57),
                ForeColor = UiTheme.TextMuted,
                Font = new Font("Segoe UI", 8.25f)
            };

            _chkRemoveBlack = new CheckBox
            {
                Text = "Xóa nền đen",
                ForeColor = UiTheme.TextMain,
                AutoSize = true,
                Location = new Point(2, 100)
            };
            _chkRemoveBlack.CheckedChanged += delegate
            {
                _editor.SetBlackRemoval(_chkRemoveBlack.Checked, _trkBlackThresh.Value);
            };

            _trkBlackThresh = new ModernSlider
            {
                Minimum = 4,
                Maximum = 65,
                Value = 22,
                Location = new Point(98, 97),
                Size = new Size(76, 24)
            };
            _trkBlackThresh.ValueChanged += delegate
            {
                _lblBlackThresh.Text = "Ngưỡng: " + _trkBlackThresh.Value;
                if (_chkRemoveBlack.Checked)
                {
                    _blackThreshTimer.Stop();
                    _blackThreshTimer.Start();
                }
            };
            _lblBlackThresh = new Label { Text = "Ngưỡng: 22", AutoSize = true, Location = new Point(178, 101), ForeColor = UiTheme.TextMuted };

            _btnSaveAsset = new ModernButton
            {
                Text = "Lưu tài nguyên",
                Kind = ModernButtonKind.Primary,
                Glyph = GlyphKind.Save,
                CornerRadius = 10,
                Size = new Size(138, 36),
                Location = new Point(320, 92)
            };
            _btnSaveAsset.Click += BtnSaveAsset_Click;

            _btnRestoreAsset = new ModernButton
            {
                Text = "Khôi phục gốc",
                Kind = ModernButtonKind.DangerSoft,
                Glyph = GlyphKind.Restore,
                CornerRadius = 10,
                Size = new Size(132, 36),
                Location = new Point(466, 92)
            };
            _btnRestoreAsset.Click += BtnRestoreAsset_Click;

            pnlTools.Resize += delegate
            {
                int w = pnlTools.ClientSize.Width;
                _trkZoom.Width = Math.Max(70, w - _trkZoom.Left - 2);
                _btnRestoreAsset.Left = Math.Max(290, w - _btnRestoreAsset.Width);
                _btnSaveAsset.Left = Math.Max(148, _btnRestoreAsset.Left - _btnSaveAsset.Width - 8);
            };

            pnlTools.Controls.AddRange(new Control[] {
                _btnPickImg, _btnFit, _btnFill, lZoom, _trkZoom,
                _chkClipBottom, _btnResetCrop, lCropHint,
                _chkRemoveBlack, _trkBlackThresh, _lblBlackThresh,
                _btnSaveAsset, _btnRestoreAsset
            });

            _editor = new ImageEditorControl { Dock = DockStyle.Fill, AllowDrop = true };
            _editor.EditedChanged += delegate { SchedulePreviewUpdate(); SyncZoomSlider(); };
            _editor.CropChanged += delegate { SyncCropUi(); };
            _editor.DragEnter += delegate(object s, DragEventArgs e)
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            _editor.DragDrop += delegate(object s, DragEventArgs e)
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0) LoadImageFromDiskIntoEditor(files[0]);
            };

            pnlCenterInner.Controls.Add(_editor);

            // Eye-catching Mod Skin Reference Callout Strip right above the editor canvas
            Panel pnlSkinRefStrip = new Panel
            {
                Dock = DockStyle.Top,
                Height = 38,
                BackColor = UiTheme.PrimarySoftBg,
                Padding = new Padding(10, 4, 10, 4)
            };
            pnlSkinRefStrip.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Color.FromArgb(191, 219, 254), 1f))
                {
                    e.Graphics.DrawLine(p, 0, pnlSkinRefStrip.Height - 1, pnlSkinRefStrip.Width, pnlSkinRefStrip.Height - 1);
                }
            };
            _lblSkinRefHint = new Label
            {
                Text = "✦ Kho Ảnh Tham Khảo Mod: 299 ảnh tướng độc bản có sẵn để chọn & áp dụng ngay!",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UiTheme.PrimarySoftFg,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Location = new Point(10, 4),
                Size = new Size(420, 30)
            };
            _btnOpenSkinGallery = new ModernButton
            {
                Text = "Kho Ảnh Mod",
                Kind = ModernButtonKind.Primary,
                Glyph = GlyphKind.Image,
                CornerRadius = 8,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                Size = new Size(134, 28),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlSkinRefStrip.Width - 144, 5)
            };
            _btnOpenSkinGallery.Click += BtnOpenSkinGallery_Click;
            pnlSkinRefStrip.Resize += delegate
            {
                _lblSkinRefHint.Width = Math.Max(120, pnlSkinRefStrip.ClientSize.Width - _btnOpenSkinGallery.Width - 28);
            };
            pnlSkinRefStrip.Controls.AddRange(new Control[] { _lblSkinRefHint, _btnOpenSkinGallery });

            pnlCenterInner.Controls.Add(pnlSkinRefStrip);
            pnlCenterInner.Controls.Add(pnlTopTools);
            pnlCenterInner.Controls.Add(pnlTools);
            cardCenter.Controls.Add(pnlCenterInner);
            pnlCenterWrap.Controls.Add(cardCenter);

            page.Controls.Add(pnlCenterWrap);
            page.Controls.Add(cardRight);
            page.Controls.Add(cardLeft);
        }

        private void BuildAudioPage(Panel page)
        {
            // Bottom Rounded White Mini Player Bar
            Panel pnlPlayerWrap = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 62,
                BackColor = UiTheme.AppBg,
                Padding = new Padding(0, 10, 0, 0)
            };
            CardPanel cardPlayer = new CardPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 8, 14, 8)
            };
            Panel pnlPlayerInner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Size = new Size(1200, 34) };

            _lblNowPlaying = new Label
            {
                Text = "Chưa phát bài nào",
                AutoSize = false,
                Width = 340,
                Height = 24,
                Location = new Point(2, 6),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UiTheme.Primary
            };
            _btnMiniStop = new ModernButton
            {
                Text = "Dừng phát",
                Kind = ModernButtonKind.DangerSoft,
                Glyph = GlyphKind.Stop,
                CornerRadius = 8,
                Size = new Size(106, 30),
                Location = new Point(352, 2)
            };
            _btnMiniStop.Click += delegate
            {
                AudioHelper.Stop();
                _lblNowPlaying.Text = "Đã dừng phát";
                _lblAudioTime.Text = "00:00 / 00:00";
                _prgAudio.Value = 0;
            };
            _lblAudioTime = new Label
            {
                Text = "00:00 / 00:00",
                AutoSize = true,
                Location = new Point(470, 8),
                ForeColor = UiTheme.TextMuted
            };
            _prgAudio = new ProgressBar
            {
                Location = new Point(572, 8),
                Width = 580,
                Height = 16
            };
            pnlPlayerInner.Resize += delegate
            {
                _prgAudio.Width = Math.Max(80, pnlPlayerInner.ClientSize.Width - _prgAudio.Left - 4);
            };
            pnlPlayerInner.Controls.AddRange(new Control[] { _lblNowPlaying, _btnMiniStop, _lblAudioTime, _prgAudio });
            cardPlayer.Controls.Add(pnlPlayerInner);
            pnlPlayerWrap.Controls.Add(cardPlayer);

            // 50/50 Two Rounded White Cards
            TableLayoutPanel split = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = UiTheme.AppBg
            };
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            split.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // LEFT CARD: BGM Playlist Studio
            CardPanel cardBgm = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0), Padding = new Padding(16) };
            Panel pnlBgm = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            Label lBgmTitle = new Label
            {
                Text = "1. NHẠC NỀN GAME (PLAYLIST & XÁO TRỘN)",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = UiTheme.Primary,
                Dock = DockStyle.Top,
                Height = 28,
                UseMnemonic = false
            };

            Panel pnlModeBox = new Panel
            {
                Dock = DockStyle.Top,
                Size = new Size(560, 166),
                BackColor = UiTheme.SoftBg,
                Padding = new Padding(10)
            };
            _radBgmPure = new RadioButton { Text = "Mặc định game (0% sửa code — chỉ đổi file ở cột bên phải)", AutoSize = true, Checked = true, Location = new Point(12, 12), ForeColor = UiTheme.TextMain };
            _radBgmSingle = new RadioButton { Text = "1 Bài lặp vô tận (giữ nguyên nhạc xuyên suốt cả khi vào trận)", AutoSize = true, Location = new Point(12, 40), ForeColor = UiTheme.TextMain };
            _radBgmSeq = new RadioButton { Text = "Playlist Tuần Tự (phát hết Bài 1 → Bài 2 → Bài 3 → quay lại)", AutoSize = true, Location = new Point(12, 68), ForeColor = UiTheme.TextMain };
            _radBgmShuffle = new RadioButton { Text = "Playlist Ngẫu Nhiên / Shuffle (trộn ngẫu nhiên không lặp liền kề)", AutoSize = true, Location = new Point(12, 96), ForeColor = UiTheme.TextMain };
            _lblGameBgmVol = new Label { Text = "Âm lượng nhạc nền: 100% (Game gốc: 30%)", AutoSize = true, Location = new Point(12, 130), Font = new Font("Segoe UI", 8.75f, FontStyle.Bold), ForeColor = UiTheme.SuccessSoftFg };
            _trkGameBgmVol = new ModernSlider { Minimum = 30, Maximum = 100, Value = 100, Location = new Point(286, 127), Size = new Size(250, 24) };
            _trkGameBgmVol.ValueChanged += delegate { _lblGameBgmVol.Text = string.Format("Âm lượng nhạc nền: {0}% (Game gốc: 30%)", _trkGameBgmVol.Value); };
            pnlModeBox.Resize += delegate { _trkGameBgmVol.Width = Math.Max(90, pnlModeBox.ClientSize.Width - _trkGameBgmVol.Left - 14); };
            pnlModeBox.Controls.AddRange(new Control[] { _radBgmPure, _radBgmSingle, _radBgmSeq, _radBgmShuffle, _lblGameBgmVol, _trkGameBgmVol });

            Panel pnlPlBtns = new Panel { Dock = DockStyle.Bottom, Height = 46, BackColor = Color.White };
            _btnPlAdd = new ModernButton { Text = "Thêm MP3...", Kind = ModernButtonKind.Primary, Glyph = GlyphKind.Plus, CornerRadius = 8, Size = new Size(112, 34), Location = new Point(0, 8) };
            _btnPlAdd.Click += BtnPlAdd_Click;

            _btnPlPlay = new ModernButton { Text = "Nghe thử", Kind = ModernButtonKind.Success, Glyph = GlyphKind.Play, CornerRadius = 8, Size = new Size(94, 34), Location = new Point(118, 8) };
            _btnPlPlay.Click += delegate
            {
                if (_lvPlaylist.SelectedIndices.Count == 0) return;
                PlaylistTrack tr = _playlist[_lvPlaylist.SelectedIndices[0]];
                AudioHelper.PlayMp3File(tr.FilePath);
                _lblNowPlaying.Text = "Đang phát: " + tr.Title;
            };

            _btnPlBoost = new ModernButton { Text = "Kích tiếng", Kind = ModernButtonKind.WarnSoft, Glyph = GlyphKind.Boost, CornerRadius = 8, Size = new Size(102, 34), Location = new Point(218, 8), Enabled = (_ffmpegExe != null) };
            _btnPlBoost.Click += BtnPlBoost_Click;

            _btnPlUp = new ModernButton { Text = "Lên", Kind = ModernButtonKind.Soft, CornerRadius = 8, Size = new Size(48, 34), Location = new Point(326, 8) };
            _btnPlUp.Click += delegate { MovePlaylistItem(-1); };

            _btnPlDown = new ModernButton { Text = "Xuống", Kind = ModernButtonKind.Soft, CornerRadius = 8, Size = new Size(58, 34), Location = new Point(380, 8) };
            _btnPlDown.Click += delegate { MovePlaylistItem(1); };

            _btnPlRemove = new ModernButton { Text = "Xóa", Kind = ModernButtonKind.DangerSoft, CornerRadius = 8, Size = new Size(54, 34), Location = new Point(444, 8) };
            _btnPlRemove.Click += delegate
            {
                if (_lvPlaylist.SelectedIndices.Count == 0) return;
                _playlist.RemoveAt(_lvPlaylist.SelectedIndices[0]);
                RefreshPlaylistView();
            };
            pnlPlBtns.Controls.AddRange(new Control[] { _btnPlAdd, _btnPlPlay, _btnPlBoost, _btnPlUp, _btnPlDown, _btnPlRemove });

            Panel pnlPlSpacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.White };
            _lvPlaylist = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = false,
                BackColor = Color.White,
                ForeColor = UiTheme.TextMain,
                BorderStyle = BorderStyle.FixedSingle
            };
            _lvPlaylist.Columns.Add("#", 38);
            _lvPlaylist.Columns.Add("Tên bài hát MP3", 360);
            _lvPlaylist.Columns.Add("Thời lượng", 90);
            _lvPlaylist.DoubleClick += delegate { _btnPlPlay.PerformClick(); };

            pnlBgm.Controls.Add(_lvPlaylist);
            pnlBgm.Controls.Add(pnlPlSpacer);
            pnlBgm.Controls.Add(pnlModeBox);
            pnlBgm.Controls.Add(pnlPlBtns);
            pnlBgm.Controls.Add(lBgmTitle);
            cardBgm.Controls.Add(pnlBgm);

            // RIGHT CARD: Specific Game Audio / SFX
            CardPanel cardGa = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0), Padding = new Padding(16) };
            Panel pnlGa = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            Label lGaTitle = new Label
            {
                Text = "2. SỬA TỪNG ÂM THANH GỐC TRONG GAME (TÙY CHỌN)",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                Dock = DockStyle.Top,
                Height = 28,
                UseMnemonic = false
            };

            Panel pnlFilter = new Panel { Dock = DockStyle.Top, Size = new Size(560, 38), BackColor = Color.White };
            _cmbAudioFilter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(0, 6),
                Width = 204,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                FlatStyle = FlatStyle.Flat
            };
            _cmbAudioFilter.Items.AddRange(new object[] { "Nhạc & Hiệu ứng hay dùng", "Nhạc nền gốc", "Hiệu ứng SFX", "Tất cả 139 file âm thanh" });
            _cmbAudioFilter.SelectedIndex = 0;
            _cmbAudioFilter.SelectedIndexChanged += delegate { PopulateAudioList(); };

            Label lAudioSearch = new Label { Text = "Tìm:", AutoSize = true, Location = new Point(214, 10), ForeColor = UiTheme.TextMuted };
            _txtAudioSearch = new TextBox
            {
                Location = new Point(248, 7),
                Width = 240,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                BorderStyle = BorderStyle.FixedSingle
            };
            _txtAudioSearch.TextChanged += delegate { PopulateAudioList(); };
            pnlFilter.Resize += delegate { _txtAudioSearch.Width = Math.Max(80, pnlFilter.ClientSize.Width - _txtAudioSearch.Left - 2); };
            pnlFilter.Controls.AddRange(new Control[] { _cmbAudioFilter, lAudioSearch, _txtAudioSearch });

            Panel pnlGaBottom = new Panel { Dock = DockStyle.Bottom, Size = new Size(560, 168), BackColor = Color.White };
            _btnAudioPlay = new ModernButton { Text = "Nghe thử", Kind = ModernButtonKind.Success, Glyph = GlyphKind.Play, CornerRadius = 8, Size = new Size(106, 34), Location = new Point(0, 10) };
            _btnAudioPlay.Click += BtnAudioPlay_Click;

            _btnAudioReplace = new ModernButton { Text = "Thay bằng MP3 khác...", Kind = ModernButtonKind.Primary, Glyph = GlyphKind.Folder, CornerRadius = 8, Size = new Size(182, 34), Location = new Point(114, 10) };
            _btnAudioReplace.Click += BtnAudioReplace_Click;

            _btnAudioRestore = new ModernButton { Text = "Khôi phục gốc", Kind = ModernButtonKind.DangerSoft, Glyph = GlyphKind.Restore, CornerRadius = 8, Size = new Size(130, 34), Location = new Point(304, 10) };
            _btnAudioRestore.Click += BtnAudioRestore_Click;

            Panel pnlFf = new Panel
            {
                BackColor = UiTheme.SoftBg,
                Location = new Point(0, 54),
                Size = new Size(560, 110)
            };
            Label lFfTitle = new Label
            {
                Text = _ffmpegExe != null ? "Công cụ FFmpeg: Chỉnh độ to & Cắt đoạn MP3" : "Công cụ FFmpeg (Chưa có — đặt ffmpeg.exe vào tools\\ nếu cần)",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = UiTheme.WarnSoftFg,
                AutoSize = true,
                Location = new Point(12, 8),
                UseMnemonic = false
            };
            _chkFfmpegNorm = new CheckBox { Text = "Tự động cân bằng (-12.5 dB)", AutoSize = true, Checked = true, Location = new Point(12, 34), ForeColor = UiTheme.TextMain };
            _lblGainDb = new Label { Text = "Thêm dB: +0 dB", AutoSize = true, Location = new Point(256, 36), ForeColor = UiTheme.TextMain };
            _trkGainDb = new ModernSlider { Minimum = -15, Maximum = 15, Value = 0, Location = new Point(366, 32), Size = new Size(170, 24) };
            _trkGainDb.ValueChanged += delegate
            {
                string sign = _trkGainDb.Value >= 0 ? "+" : "";
                _lblGainDb.Text = string.Format("Thêm dB: {0}{1} dB", sign, _trkGainDb.Value);
            };

            Label lTrim = new Label { Text = "Cắt từ (giây):", AutoSize = true, Location = new Point(12, 72), ForeColor = UiTheme.TextMain };
            _txtTrimStart = new TextBox { Text = "0", Location = new Point(104, 69), Width = 48, BackColor = Color.White, ForeColor = UiTheme.TextMain };
            Label lTo = new Label { Text = "đến (0 = hết):", AutoSize = true, Location = new Point(160, 72), ForeColor = UiTheme.TextMain };
            _txtTrimEnd = new TextBox { Text = "0", Location = new Point(250, 69), Width = 48, BackColor = Color.White, ForeColor = UiTheme.TextMain };

            _btnProcessFfmpeg = new ModernButton
            {
                Text = "Xử lý & Lưu mục chọn",
                Kind = ModernButtonKind.WarnSoft,
                Glyph = GlyphKind.Boost,
                CornerRadius = 8,
                Size = new Size(178, 32),
                Location = new Point(366, 65),
                Enabled = (_ffmpegExe != null)
            };
            _btnProcessFfmpeg.Click += BtnProcessFfmpeg_Click;

            pnlGaBottom.Resize += delegate
            {
                int w = pnlGaBottom.ClientSize.Width;
                pnlFf.Width = w;
                _trkGainDb.Left = Math.Max(340, w - _trkGainDb.Width - 12);
                _lblGainDb.Left = _trkGainDb.Left - 104;
                _btnProcessFfmpeg.Left = Math.Max(310, w - _btnProcessFfmpeg.Width - 12);
            };
            pnlFf.Controls.AddRange(new Control[] { lFfTitle, _chkFfmpegNorm, _lblGainDb, _trkGainDb, lTrim, _txtTrimStart, lTo, _txtTrimEnd, _btnProcessFfmpeg });
            pnlGaBottom.Controls.AddRange(new Control[] { _btnAudioPlay, _btnAudioReplace, _btnAudioRestore, pnlFf });

            _lvGameAudio = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = false,
                BackColor = Color.White,
                ForeColor = UiTheme.TextMain,
                BorderStyle = BorderStyle.FixedSingle
            };
            _lvGameAudio.Columns.Add("Tên mô tả / Đường dẫn", 380);
            _lvGameAudio.Columns.Add("Trạng thái", 104);
            _lvGameAudio.DoubleClick += delegate { BtnAudioPlay_Click(null, EventArgs.Empty); };

            pnlGa.Controls.Add(_lvGameAudio);
            pnlGa.Controls.Add(pnlGaBottom);
            pnlGa.Controls.Add(pnlFilter);
            pnlGa.Controls.Add(lGaTitle);
            cardGa.Controls.Add(pnlGa);

            split.Controls.Add(cardBgm, 0, 0);
            split.Controls.Add(cardGa, 1, 0);

            page.Controls.Add(split);
            page.Controls.Add(pnlPlayerWrap);
        }

        private void BuildLookupPage(Panel page)
        {
            // Top Filter Card
            Panel pnlFilterWrap = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = UiTheme.AppBg,
                Padding = new Padding(0, 0, 0, 10)
            };
            CardPanel cardFilter = new CardPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 10, 14, 10)
            };
            Panel pnlFilterInner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            _lblLookupSearch = new Label
            {
                Text = "Tìm tên / ID:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                AutoSize = true,
                Location = new Point(2, 10)
            };
            _txtLookupSearch = new TextBox
            {
                Location = new Point(88, 7),
                Width = 196,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f)
            };
            _txtLookupSearch.TextChanged += delegate { RefreshLookupItems(); };

            _lblLookupKind = new Label
            {
                Text = "Loại:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(296, 10)
            };
            _cmbLookupKind = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(336, 7),
                Width = 158,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                FlatStyle = FlatStyle.Flat
            };
            _cmbLookupKind.Items.AddRange(new object[]
            {
                "Mảnh tướng (Fragment)",
                "Tướng nguyên con",
                "Trang bị (Equip)",
                "Đạo cụ / Nguyên liệu",
                "Tất cả vật phẩm"
            });
            _cmbLookupKind.SelectedIndex = 0;
            _cmbLookupKind.SelectedIndexChanged += delegate { RefreshLookupItems(); };

            _lblLookupStar = new Label
            {
                Text = "Sao:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(506, 10)
            };
            _cmbLookupStar = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(542, 7),
                Width = 82,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                FlatStyle = FlatStyle.Flat
            };
            _cmbLookupStar.Items.AddRange(new object[] { "Tất cả", "8★", "7★", "6★", "5★", "4★", "3★", "2★", "1★" });
            _cmbLookupStar.SelectedIndex = 0;
            _cmbLookupStar.SelectedIndexChanged += delegate { RefreshLookupItems(); };

            _lblLookupDiff = new Label
            {
                Text = "Chế độ:",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Location = new Point(636, 10)
            };
            _cmbLookupDiff = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(692, 7),
                Width = 154,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                FlatStyle = FlatStyle.Flat
            };
            _cmbLookupDiff.Items.AddRange(new object[]
            {
                "Tất cả chế độ",
                "Normal (Thường)",
                "Hard / Elite",
                "Nightmare (SSS)"
            });
            _cmbLookupDiff.SelectedIndex = 0;
            _cmbLookupDiff.SelectedIndexChanged += delegate { RefreshLookupItems(); };

            _chkLookupBonus = new CheckBox
            {
                Text = "Gồm rương thưởng 1 lần",
                AutoSize = true,
                Location = new Point(858, 10),
                ForeColor = UiTheme.TextMuted
            };
            _chkLookupBonus.CheckedChanged += delegate { RefreshLookupItems(); };

            _btnLookupCopy = new ModernButton
            {
                Text = "Sao chép DS",
                Kind = ModernButtonKind.Primary,
                Glyph = GlyphKind.Copy,
                CornerRadius = 9,
                Size = new Size(122, 32),
                Location = new Point(1040, 3)
            };
            _btnLookupCopy.Click += delegate { CopyLookupResults(); };
            pnlFilterInner.Resize += delegate
            {
                _btnLookupCopy.Left = Math.Max(1000, pnlFilterInner.ClientSize.Width - _btnLookupCopy.Width - 2);
            };

            pnlFilterInner.Controls.AddRange(new Control[]
            {
                _lblLookupSearch, _txtLookupSearch, _lblLookupKind, _cmbLookupKind, _lblLookupStar, _cmbLookupStar,
                _lblLookupDiff, _cmbLookupDiff, _chkLookupBonus, _btnLookupCopy
            });
            cardFilter.Controls.Add(pnlFilterInner);
            pnlFilterWrap.Controls.Add(cardFilter);

            // Body: Left Item List Card + Right Stage Drops Table Card
            Panel pnlBody = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.AppBg };

            // Left Card
            CardPanel cardLeft = new CardPanel
            {
                Dock = DockStyle.Left,
                Width = 344,
                Padding = new Padding(14)
            };
            Panel pnlLeftInner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            _lblLookupLeftCount = new Label
            {
                Text = "DANH SÁCH VẬT PHẨM RỚT ẢI",
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = UiTheme.Primary,
                Dock = DockStyle.Top,
                Height = 26
            };

            // Bottom Selected Item Preview Strip inside Left Card
            Panel pnlSelWrap = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 104,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 0)
            };
            Panel pnlSelBox = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.SoftBg,
                Padding = new Padding(8)
            };
            _picLookupIcon = new PictureBox
            {
                Location = new Point(10, 10),
                Size = new Size(72, 72),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(22, 30, 48)
            };
            _lblLookupSelTitle = new Label
            {
                Text = "Chọn 1 vật phẩm ở trên",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                Location = new Point(92, 12),
                Size = new Size(216, 22),
                AutoEllipsis = true
            };
            _lblLookupSelSub = new Label
            {
                Text = "Gõ tên tướng/vật phẩm (VD: gildart, jellal, natsu...) để tra cứu nhanh.",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = UiTheme.TextMuted,
                Location = new Point(92, 36),
                Size = new Size(216, 48)
            };
            pnlSelBox.Controls.AddRange(new Control[] { _picLookupIcon, _lblLookupSelTitle, _lblLookupSelSub });
            pnlSelWrap.Controls.Add(pnlSelBox);

            _lstLookupItems = new ListBox
            {
                Dock = DockStyle.Fill,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 30,
                IntegralHeight = false,
                BackColor = Color.White,
                ForeColor = UiTheme.TextMain,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9f)
            };
            _lstLookupItems.DrawItem += LstLookupItems_DrawItem;
            _lstLookupItems.SelectedIndexChanged += delegate { RefreshLookupStages(); };

            pnlLeftInner.Controls.Add(_lstLookupItems);
            pnlLeftInner.Controls.Add(pnlSelWrap);
            pnlLeftInner.Controls.Add(_lblLookupLeftCount);
            cardLeft.Controls.Add(pnlLeftInner);

            Panel gapLeft = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = UiTheme.AppBg };

            // Right Card: Stages Table + Selected Stage Full Drop Details
            CardPanel cardRight = new CardPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14)
            };
            Panel pnlRightInner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            _lblLookupStageHeader = new Label
            {
                Text = "CÁC ẢI RỚT VẬT PHẨM",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                Dock = DockStyle.Top,
                Height = 28,
                UseMnemonic = false
            };

            Panel pnlDetailWrap = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 122,
                BackColor = Color.White,
                Padding = new Padding(0, 10, 0, 0)
            };
            _lblLookupDetTitle = new Label
            {
                Text = "TOÀN BỘ VẬT PHẨM RỚT CỦA ẢI ĐANG CHỌN (BOX 1–4 & THƯỞNG LẦN ĐẦU)",
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted,
                Dock = DockStyle.Top,
                Height = 20,
                UseMnemonic = false
            };
            _txtLookupStageDetail = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = UiTheme.SoftBg,
                ForeColor = UiTheme.TextMain,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.75f),
                Text = "Bấm chọn 1 dòng ải ở bảng trên để xem đầy đủ EXP, Vàng, Cấp quái và toàn bộ vật phẩm rớt của ải đó."
            };
            pnlDetailWrap.Controls.Add(_txtLookupStageDetail);
            pnlDetailWrap.Controls.Add(_lblLookupDetTitle);

            _lvLookupStages = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                HideSelection = false,
                BackColor = Color.White,
                ForeColor = UiTheme.TextMain,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9f)
            };
            _lvLookupStages.Columns.Add("Chế độ", 124);
            _lvLookupStages.Columns.Add("Vị trí", 78);
            _lvLookupStages.Columns.Add("Chương", 205);
            _lvLookupStages.Columns.Add("Ải", 195);
            _lvLookupStages.Columns.Add("Rớt", 118);
            _lvLookupStages.Columns.Add("Yêu cầu / Lượt / TL", 155);
            _lvLookupStages.SelectedIndexChanged += delegate { UpdateLookupStageDetail(); };

            pnlRightInner.Controls.Add(_lvLookupStages);
            pnlRightInner.Controls.Add(pnlDetailWrap);
            pnlRightInner.Controls.Add(_lblLookupStageHeader);
            cardRight.Controls.Add(pnlRightInner);

            pnlBody.Controls.Add(cardRight);
            pnlBody.Controls.Add(gapLeft);
            pnlBody.Controls.Add(cardLeft);

            page.Controls.Add(pnlBody);
            page.Controls.Add(pnlFilterWrap);
        }

        private void EnsureLookupLoaded()
        {
            if (_dropDb.IsLoaded) return;
            Cursor oldCur = Cursor;
            Cursor = Cursors.WaitCursor;
            try
            {
                _dropDb.Load(_catalog.AssetsDir);
                if (!_dropDb.IsLoaded)
                {
                    _lblLookupLeftCount.Text = "LỖI TẢI DỮ LIỆU TRA CỨU";
                    _txtLookupStageDetail.Text = _dropDb.LoadError ?? "Không thể đọc dữ liệu bảng rớt ải.";
                    return;
                }
                RefreshLookupItems();
            }
            finally
            {
                Cursor = oldCur;
            }
        }

        private int GetLookupDiffFilter()
        {
            if (_cmbLookupDiff == null) return 0;
            return _cmbLookupDiff.SelectedIndex; // 0=All, 1=Normal, 2=Hard, 3=Nightmare
        }

        private void RefreshLookupItems()
        {
            if (!_dropDb.IsLoaded) return;

            string prevKey = null;
            if (_lstLookupItems.SelectedIndex >= 0 && _lstLookupItems.SelectedIndex < _filteredDropGroups.Count)
            {
                DropTargetGroup prev = _filteredDropGroups[_lstLookupItems.SelectedIndex];
                prevKey = ((int)prev.Kind).ToString() + ":" + prev.TemplateId.ToString();
            }

            string q = (_txtLookupSearch.Text ?? "").Trim().ToLowerInvariant();
            int kindIdx = _cmbLookupKind.SelectedIndex;
            int starFilter = 0;
            if (_cmbLookupStar.SelectedIndex > 0)
            {
                string stTxt = _cmbLookupStar.SelectedItem.ToString().Replace("★", "");
                int.TryParse(stTxt, out starFilter);
            }
            int diffFilter = GetLookupDiffFilter();
            bool incBonus = _chkLookupBonus.Checked;

            _filteredDropGroups.Clear();
            for (int i = 0; i < _dropDb.TargetGroups.Count; i++)
            {
                DropTargetGroup g = _dropDb.TargetGroups[i];
                if (kindIdx == 0 && g.Kind != DropItemKind.CharacterFragment) continue;
                if (kindIdx == 1 && g.Kind != DropItemKind.CharacterCard) continue;
                if (kindIdx == 2 && g.Kind != DropItemKind.Equipment) continue;
                if (kindIdx == 3 && g.Kind != DropItemKind.Prop) continue;

                if (starFilter > 0 && g.Star != starFilter) continue;

                int cnt = g.CountHits(diffFilter, incBonus);
                if (cnt <= 0) continue;

                if (!string.IsNullOrEmpty(q))
                {
                    if (!g.SearchText.Contains(q)) continue;
                }

                _filteredDropGroups.Add(g);
            }

            _lblLookupLeftCount.Text = string.Format(
                L10n.T("DANH SÁCH VẬT PHẨM ({0} mục · {1} ải)", "DROPPABLE ITEMS ({0} items · {1} stages)"),
                _filteredDropGroups.Count, _dropDb.TotalStages);

            _lstLookupItems.BeginUpdate();
            _lstLookupItems.Items.Clear();
            int restoreIdx = -1;
            for (int i = 0; i < _filteredDropGroups.Count; i++)
            {
                DropTargetGroup g = _filteredDropGroups[i];
                int cnt = g.CountHits(diffFilter, incBonus);
                string prefix = g.Kind == DropItemKind.CharacterFragment ? "Mảnh " : (g.Kind == DropItemKind.CharacterCard ? "Thẻ " : "");
                string label = (g.Star > 0)
                    ? string.Format("[{0}★] {1}{2}  ({3} ải)", g.Star, prefix, g.Name, cnt)
                    : string.Format("{0}{1}  ({2} ải)", prefix, g.Name, cnt);
                _lstLookupItems.Items.Add(label);
                if (prevKey != null && (((int)g.Kind).ToString() + ":" + g.TemplateId.ToString()) == prevKey)
                {
                    restoreIdx = i;
                }
            }
            _lstLookupItems.EndUpdate();

            if (_lstLookupItems.Items.Count > 0)
            {
                _lstLookupItems.SelectedIndex = (restoreIdx >= 0) ? restoreIdx : 0;
            }
            else
            {
                RefreshLookupStages();
            }
        }

        private void LstLookupItems_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _filteredDropGroups.Count) return;
            DropTargetGroup g = _filteredDropGroups[e.Index];
            bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            Color bg = sel ? UiTheme.PrimarySoftBg : (e.Index % 2 == 0 ? Color.White : Color.FromArgb(250, 252, 255));
            using (SolidBrush br = new SolidBrush(bg)) e.Graphics.FillRectangle(br, e.Bounds);

            if (sel)
            {
                using (SolidBrush bar = new SolidBrush(UiTheme.Primary))
                {
                    e.Graphics.FillRectangle(bar, e.Bounds.X, e.Bounds.Y + 3, 3, e.Bounds.Height - 6);
                }
            }

            // Star badge color
            Color starColor = UiTheme.TextMuted;
            if (g.Star >= 7) starColor = Color.FromArgb(219, 39, 119);       // Magenta / 7★
            else if (g.Star == 6) starColor = Color.FromArgb(220, 38, 38);   // Crimson / 6★
            else if (g.Star == 5) starColor = Color.FromArgb(124, 58, 237);  // Purple / 5★
            else if (g.Star == 4) starColor = Color.FromArgb(37, 99, 235);   // Blue / 4★
            else if (g.Star == 3) starColor = Color.FromArgb(22, 163, 74);   // Green / 3★

            int diffFilter = GetLookupDiffFilter();
            bool incBonus = _chkLookupBonus.Checked;
            int cnt = g.CountHits(diffFilter, incBonus);

            string starTag = (g.Star > 0) ? (g.Star + "★") : "•";
            string prefix = g.Kind == DropItemKind.CharacterFragment
                ? L10n.T("Mảnh ", "Frag: ")
                : (g.Kind == DropItemKind.CharacterCard ? L10n.T("Thẻ ", "Hero: ") : "");
            string mainText = prefix + g.Name;
            string cntText = cnt + L10n.T(" ải", " stg");

            using (Font fBold = new Font("Segoe UI", 8.75f, FontStyle.Bold))
            using (Font fNorm = new Font("Segoe UI", 9f, sel ? FontStyle.Bold : FontStyle.Regular))
            using (SolidBrush bStar = new SolidBrush(starColor))
            using (SolidBrush bMain = new SolidBrush(sel ? UiTheme.Primary : UiTheme.TextMain))
            using (SolidBrush bCnt = new SolidBrush(UiTheme.TextMuted))
            using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (StringFormat sfR = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            {
                Rectangle rStar = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, 30, e.Bounds.Height);
                Rectangle rMain = new Rectangle(e.Bounds.X + 40, e.Bounds.Y, e.Bounds.Width - 98, e.Bounds.Height);
                Rectangle rCnt = new Rectangle(e.Bounds.Right - 56, e.Bounds.Y, 48, e.Bounds.Height);

                e.Graphics.DrawString(starTag, fBold, bStar, rStar, sfL);
                e.Graphics.DrawString(mainText, fNorm, bMain, rMain, sfL);
                e.Graphics.DrawString(cntText, fBold, bCnt, rCnt, sfR);
            }
        }

        private void RefreshLookupStages()
        {
            _displayedStageHits.Clear();
            _lvLookupStages.BeginUpdate();
            _lvLookupStages.Items.Clear();

            if (_lstLookupItems.SelectedIndex < 0 || _lstLookupItems.SelectedIndex >= _filteredDropGroups.Count)
            {
                _lvLookupStages.EndUpdate();
                _lblLookupStageHeader.Text = "KHÔNG TÌM THẤY VẬT PHẨM PHÙ HỢP";
                _lblLookupSelTitle.Text = "Không có kết quả";
                _lblLookupSelSub.Text = "Hãy thử đổi bộ lọc Loại / Sao / Chế độ hoặc xóa từ khóa tìm kiếm.";
                SetLookupPreviewImage(null);
                _txtLookupStageDetail.Text = "";
                return;
            }

            DropTargetGroup grp = _filteredDropGroups[_lstLookupItems.SelectedIndex];
            int diffFilter = GetLookupDiffFilter();
            bool incBonus = _chkLookupBonus.Checked;

            int cNorm = 0, cHard = 0, cSss = 0;
            for (int i = 0; i < grp.Hits.Count; i++)
            {
                StageDropEntry h = grp.Hits[i];
                if (!incBonus && h.IsBonus) continue;
                if (h.Stage.Difficulty == 1) cNorm++;
                else if (h.Stage.Difficulty == 2) cHard++;
                else cSss++;

                if (diffFilter > 0 && h.Stage.Difficulty != diffFilter) continue;

                _displayedStageHits.Add(h);
                QuestStageInfo st = h.Stage;

                ListViewItem lvi = new ListViewItem(st.DifficultyLabel);
                lvi.UseItemStyleForSubItems = false;
                lvi.BackColor = (_displayedStageHits.Count % 2 == 0) ? Color.FromArgb(248, 250, 254) : Color.White;

                Color diffColor = (st.Difficulty == 1)
                    ? Color.FromArgb(21, 128, 61)
                    : ((st.Difficulty == 2) ? Color.FromArgb(194, 65, 12) : Color.FromArgb(147, 51, 234));
                lvi.ForeColor = diffColor;
                lvi.Font = new Font("Segoe UI", 9f, FontStyle.Bold);

                lvi.SubItems.Add(st.MapPosLabel);
                lvi.SubItems.Add(string.Format("Ch.{0} — {1}", st.ChapterNum, st.ChapterName));
                lvi.SubItems.Add(string.Format(L10n.T("Ải {0} — {1}", "Stage {0} — {1}"), st.StageNum, st.StageName));
                lvi.SubItems.Add(h.IsBonus
                    ? string.Format(L10n.T("×{0} (Thưởng 1 lần)", "×{0} (1st Clear)"), h.Amount)
                    : string.Format(L10n.T("×{0} (Rớt ải)", "×{0} (Drop)"), h.Amount));
                lvi.SubItems.Add(string.Format(L10n.T("Lv.{0} · {1} lượt · {2} TL", "Lv.{0} · {1} runs · {2} AP"), st.ReqLevel, st.FightCount, st.Stamina));

                for (int c = 1; c < lvi.SubItems.Count; c++)
                {
                    lvi.SubItems[c].BackColor = lvi.BackColor;
                    lvi.SubItems[c].ForeColor = (c == 4 && h.IsBonus) ? Color.FromArgb(180, 83, 9) : UiTheme.TextMain;
                }
                _lvLookupStages.Items.Add(lvi);
            }
            _lvLookupStages.EndUpdate();

            string kindStr = DropLookupDatabase.GetKindLabel(grp.Kind);
            string starStr = grp.Star > 0 ? string.Format(" ({0}★)", grp.Star) : "";
            _lblLookupStageHeader.Text = string.Format(
                L10n.T("CÁC ẢI RỚT: {0} {1}{2} — {3} ẢI", "STAGES DROPPING: {0} {1}{2} — {3} STAGES"),
                kindStr.ToUpperInvariant(), grp.Name.ToUpperInvariant(), starStr, _displayedStageHits.Count);
            _lblLookupSelTitle.Text = string.Format("{0}: {1}{2}", kindStr, grp.Name, starStr);
            _lblLookupSelSub.Text = string.Format(
                L10n.T("ID: {0}\r\nNormal: {1} ải  ·  Hard: {2} ải  ·  SSS: {3} ải", "ID: {0}\r\nNormal: {1}  ·  Hard: {2}  ·  SSS: {3}"),
                grp.TemplateId, cNorm, cHard, cSss);
            UpdateLookupSelectedIcon(grp);

            if (_lvLookupStages.Items.Count > 0)
            {
                _lvLookupStages.Items[0].Selected = true;
            }
            else
            {
                _txtLookupStageDetail.Text = "Không có ải nào trong chế độ đã lọc.";
            }
        }

        private void SetLookupPreviewImage(Bitmap bmp)
        {
            Image old = _picLookupIcon.Image;
            _picLookupIcon.Image = bmp;
            if (old != null) old.Dispose();
        }

        private void UpdateLookupSelectedIcon(DropTargetGroup grp)
        {
            try
            {
                Bitmap itemBmp = null;
                if (!string.IsNullOrEmpty(grp.ImageRelPath))
                {
                    string h = TamgCrypto.GetMd5Hex(grp.ImageRelPath);
                    string p = _catalog.GetAssetPath(h);
                    if (File.Exists(p)) itemBmp = TamgCrypto.LoadBitmapFromAssetFile(p);
                }

                Bitmap frmBmp = null;
                if (grp.Star >= 1 && grp.Star <= 8)
                {
                    string fh = TamgCrypto.GetMd5Hex("images/squadRect_" + grp.Star + ".png");
                    string fp = _catalog.GetAssetPath(fh);
                    if (File.Exists(fp)) frmBmp = TamgCrypto.LoadBitmapFromAssetFile(fp);
                }

                if (itemBmp == null && frmBmp == null)
                {
                    SetLookupPreviewImage(null);
                    return;
                }

                Bitmap canvas = new Bitmap(128, 128, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(canvas))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.FromArgb(22, 30, 48));
                    if (frmBmp != null) g.DrawImage(frmBmp, 0, 0, 128, 128);
                    if (itemBmp != null)
                    {
                        if (grp.Kind == DropItemKind.CharacterFragment || grp.Kind == DropItemKind.CharacterCard)
                            g.DrawImage(itemBmp, 7, 7, 114, 114);
                        else
                            g.DrawImage(itemBmp, 14, 14, 100, 100);
                    }
                    if (grp.Kind == DropItemKind.CharacterFragment)
                    {
                        using (SolidBrush tagBg = new SolidBrush(Color.FromArgb(215, 37, 99, 235)))
                        using (Font f = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                        using (SolidBrush wb = new SolidBrush(Color.White))
                        {
                            g.FillRectangle(tagBg, 6, 98, 54, 22);
                            g.DrawString(L10n.T("MẢNH", "FRAG"), f, wb, 10, 100);
                        }
                    }
                }
                if (itemBmp != null) itemBmp.Dispose();
                if (frmBmp != null) frmBmp.Dispose();
                SetLookupPreviewImage(canvas);
            }
            catch
            {
                SetLookupPreviewImage(null);
            }
        }

        private void UpdateLookupStageDetail()
        {
            if (_lvLookupStages.SelectedIndices.Count == 0) return;
            int idx = _lvLookupStages.SelectedIndices[0];
            if (idx < 0 || idx >= _displayedStageHits.Count) return;

            QuestStageInfo st = _displayedStageHits[idx].Stage;
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendFormat(L10n.T("[{0}] {1} — Ch.{2} ({3}) — Ải {4} ({5})   |   QuestID: {6}\r\n", "[{0}] {1} — Ch.{2} ({3}) — Stage {4} ({5})   |   QuestID: {6}\r\n"),
                st.DifficultyLabel, st.MapPosLabel, st.ChapterNum, st.ChapterName, st.StageNum, st.StageName, st.QuestId);
            sb.AppendFormat(L10n.T("Yêu cầu: Lv.{0}  ·  Quái Lv.{1}  ·  Lượt/ngày: {2}  ·  Thể lực: {3}  ·  EXP: {4}  ·  Vàng: {5:N0}\r\n", "Req: Lv.{0}  ·  Enemy Lv.{1}  ·  Runs/day: {2}  ·  Stamina: {3}  ·  EXP: {4}  ·  Gold: {5:N0}\r\n"),
                st.ReqLevel, st.MonsterLevel, st.FightCount, st.Stamina, st.Exp, st.Gold);

            sb.Append(L10n.T("Rớt trong ải: ", "Stage Drops: "));
            bool firstFarm = true;
            System.Text.StringBuilder bonusSb = new System.Text.StringBuilder();
            for (int i = 0; i < st.AllDrops.Count; i++)
            {
                StageDropEntry d = st.AllDrops[i];
                string starPart = d.ItemStar > 0 ? string.Format(" {0}★", d.ItemStar) : "";
                string desc = string.Format("{0} {1}{2} ×{3}", d.KindLabel, d.ItemName, starPart, d.Amount);
                if (d.IsBonus)
                {
                    if (bonusSb.Length > 0) bonusSb.Append(", ");
                    bonusSb.Append(desc);
                }
                else
                {
                    if (!firstFarm) sb.Append("  |  ");
                    sb.Append(desc);
                    firstFarm = false;
                }
            }
            if (bonusSb.Length > 0)
            {
                sb.Append(L10n.T("\r\nThưởng 1 lần (Bonus): ", "\r\nFirst Clear Bonus: ")).Append(bonusSb.ToString());
            }
            _txtLookupStageDetail.Text = sb.ToString();
        }

        private void CopyLookupResults()
        {
            if (_lstLookupItems.SelectedIndex < 0 || _lstLookupItems.SelectedIndex >= _filteredDropGroups.Count || _displayedStageHits.Count == 0)
            {
                MessageBox.Show("Chưa có kết quả nào để sao chép.", "Tra Cứu Ải", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DropTargetGroup grp = _filteredDropGroups[_lstLookupItems.SelectedIndex];
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.AppendFormat("=== {0}: {1} ({2}★) — {3} ải ===\r\n",
                DropLookupDatabase.GetKindLabel(grp.Kind), grp.Name, grp.Star, _displayedStageHits.Count);
            for (int i = 0; i < _displayedStageHits.Count; i++)
            {
                StageDropEntry h = _displayedStageHits[i];
                QuestStageInfo st = h.Stage;
                sb.AppendFormat("- [{0}] {1} | Ch.{2} ({3}) | Ải {4} ({5}) | ×{6}{7} | Lv.{8}, {9} lượt, {10} TL\r\n",
                    st.DifficultyLabel, st.MapPosLabel, st.ChapterNum, st.ChapterName, st.StageNum, st.StageName,
                    h.Amount, h.IsBonus ? " (Thưởng 1 lần)" : "", st.ReqLevel, st.FightCount, st.Stamina);
            }
            try
            {
                Clipboard.SetText(sb.ToString());
                MessageBox.Show(string.Format("Đã sao chép danh sách {0} ải vào Clipboard!", _displayedStageHits.Count),
                    "Sao chép thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch { }
        }

        private void BuildLogPage(Panel page)
        {
            CardPanel card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(16) };
            Panel inner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            Panel hdr = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Color.White };
            Label lTitle = new Label
            {
                Text = "NHẬT KÝ ĐÓNG GÓI & KÝ APK",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                AutoSize = true,
                Location = new Point(2, 8),
                UseMnemonic = false
            };
            ModernButton btnClear = new ModernButton
            {
                Text = "Xóa nhật ký",
                Kind = ModernButtonKind.Soft,
                CornerRadius = 8,
                Size = new Size(106, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(hdr.Width - 108, 4)
            };
            btnClear.Click += delegate { _txtLog.Clear(); };
            hdr.Controls.AddRange(new Control[] { lTitle, btnClear });

            _txtLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.FromArgb(134, 239, 172),
                BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 9.5f),
                Text = "Sẵn sàng. Bấm 'Xuất APK (Build + Sign)' ở góc trên bên phải khi bạn đã chỉnh xong ảnh và nhạc.\r\n"
            };

            inner.Controls.Add(_txtLog);
            inner.Controls.Add(hdr);
            card.Controls.Add(inner);
            page.Controls.Add(card);
        }

        private void BuildInfoPage(Panel page)
        {
            _aboutCard = new CardPanel
            {
                Size = new Size(716, 626),
                CornerRadius = 18,
                Padding = new Padding(0)
            };

            // Top vibrant gradient hero banner
            Panel banner = new Panel
            {
                Location = new Point(2, 2),
                Size = new Size(712, 144)
            };
            banner.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                RectangleF r = new RectangleF(0, 0, banner.Width, banner.Height);
                using (GraphicsPath gp = UiTheme.RoundedRect(new RectangleF(0, 0, banner.Width, banner.Height + 18), 16f))
                using (LinearGradientBrush gb = new LinearGradientBrush(r, Color.FromArgb(37, 99, 235), Color.FromArgb(109, 40, 217), 22f))
                {
                    g.FillPath(gb, gp);
                }

                using (SolidBrush gl1 = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
                using (SolidBrush gl2 = new SolidBrush(Color.FromArgb(20, 56, 189, 248)))
                {
                    g.FillEllipse(gl1, banner.Width - 150, -40, 190, 190);
                    g.FillEllipse(gl2, -40, 70, 140, 140);
                }

                string badgeText = "✦  from Du0ngVanBa0 with love ♥  ✦";
                using (Font bf = new Font("Segoe UI", 9.25f, FontStyle.Bold))
                using (SolidBrush pbg = new SolidBrush(Color.FromArgb(52, 255, 255, 255)))
                using (Pen pbd = new Pen(Color.FromArgb(115, 255, 255, 255), 1f))
                using (SolidBrush pfg = new SolidBrush(Color.White))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    RectangleF pill = new RectangleF(24, 18, 256, 26);
                    using (GraphicsPath pp = UiTheme.RoundedRect(pill, 13f))
                    {
                        g.FillPath(pbg, pp);
                        g.DrawPath(pbd, pp);
                    }
                    g.DrawString(badgeText, bf, pfg, pill, sf);
                }

                using (Font tf = new Font("Segoe UI", 18f, FontStyle.Bold))
                using (Font subf = new Font("Segoe UI", 9.5f))
                using (SolidBrush wb = new SolidBrush(Color.White))
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(224, 231, 255)))
                {
                    g.DrawString("MagicOnline Asset Studio", tf, wb, 24, 54);
                    g.DrawString(string.Format("Phiên bản v{0}  •  Public Skin, Frame & Audio Studio", UpdateManager.CurrentVersion), subf, sb, 26, 94);
                }
            };

            Panel body = new Panel
            {
                Location = new Point(2, 146),
                Size = new Size(712, 476),
                BackColor = Color.White
            };

            Label lIntro = new Label
            {
                Text = "Bộ studio miễn phí dành cho cộng đồng MagicOnline — giúp tự do sáng tạo skin tướng, khung sao, trang bị, hình nền và playlist nhạc nền trực quan mà không can thiệp bất kỳ dữ liệu server nào.",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = UiTheme.TextMain,
                Location = new Point(26, 14),
                Size = new Size(660, 44)
            };

            // 4 Feature Pills
            Panel pnlTags = new Panel { Location = new Point(26, 62), Size = new Size(660, 32), BackColor = Color.White };
            pnlTags.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                string[] tags = new string[] { "✦ Live Preview 1:1", "✦ Cắt 4 cạnh mượt", "✦ Playlist BGM & FFmpeg", "✦ Auto-Update An Toàn" };
                Color[] bgs = new Color[] { UiTheme.PrimarySoftBg, UiTheme.SuccessSoftBg, UiTheme.WarnSoftBg, Color.FromArgb(243, 232, 255) };
                Color[] fgs = new Color[] { UiTheme.PrimarySoftFg, UiTheme.SuccessSoftFg, UiTheme.WarnSoftFg, Color.FromArgb(126, 34, 206) };
                float tx = 0f;
                using (Font tf = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    for (int i = 0; i < tags.Length; i++)
                    {
                        float tw = g.MeasureString(tags[i], tf).Width + 20f;
                        RectangleF pr = new RectangleF(tx, 2f, tw, 26f);
                        using (GraphicsPath gp = UiTheme.RoundedRect(pr, 13f))
                        using (SolidBrush br = new SolidBrush(bgs[i]))
                        using (SolidBrush fb = new SolidBrush(fgs[i]))
                        {
                            g.FillPath(br, gp);
                            g.DrawString(tags[i], tf, fb, pr, sf);
                        }
                        tx += tw + 10f;
                    }
                }
            };

            // Card 1: Interactive GitHub Author Card
            CardPanel cardGit = new CardPanel
            {
                Location = new Point(26, 106),
                Size = new Size(660, 96),
                FillColor = UiTheme.SoftBg,
                BorderColor = UiTheme.CardBorder,
                CornerRadius = 14
            };
            cardGit.Paint += delegate(object s, PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush db = new SolidBrush(UiTheme.DarkBtnBg))
                using (Font gf = new Font("Segoe UI", 13.5f, FontStyle.Bold))
                using (SolidBrush wb = new SolidBrush(Color.White))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    RectangleF cr = new RectangleF(18, 21, 52, 52);
                    g.FillEllipse(db, cr);
                    g.DrawString("GH", gf, wb, cr, sf);
                }
            };

            Label lDevName = new Label
            {
                Text = "Du0ngVanBa0",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                BackColor = UiTheme.SoftBg,
                AutoSize = true,
                Location = new Point(84, 16)
            };
            Label lDevTag = new Label
            {
                Text = "Author & Maintainer  •  from Du0ngVanBa0 with love ♥",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UiTheme.TextMuted,
                BackColor = UiTheme.SoftBg,
                AutoSize = true,
                Location = new Point(84, 40),
                UseMnemonic = false
            };
            LinkLabel lnkGit = new LinkLabel
            {
                Text = GitHubUrl,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                LinkColor = UiTheme.Primary,
                ActiveLinkColor = UiTheme.PrimaryHover,
                BackColor = UiTheme.SoftBg,
                AutoSize = true,
                Location = new Point(84, 62)
            };
            lnkGit.LinkClicked += delegate { OpenGitHub(); };

            ModernButton btnOpenGit = new ModernButton
            {
                Text = "Mở GitHub ↗",
                Kind = ModernButtonKind.Dark,
                Glyph = GlyphKind.GitHub,
                CornerRadius = 10,
                Size = new Size(134, 34),
                Location = new Point(508, 14)
            };
            btnOpenGit.Click += delegate { OpenGitHub(); };

            ModernButton btnCopyGit = new ModernButton
            {
                Text = "Sao chép link",
                Kind = ModernButtonKind.Soft,
                Glyph = GlyphKind.Copy,
                CornerRadius = 10,
                Size = new Size(134, 28),
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                Location = new Point(508, 54)
            };
            btnCopyGit.Click += delegate
            {
                try
                {
                    Clipboard.SetText(GitHubUrl);
                    btnCopyGit.Text = "✓ Đã sao chép!";
                    btnCopyGit.Kind = ModernButtonKind.Success;
                }
                catch { }
            };

            cardGit.Controls.AddRange(new Control[] { lDevName, lDevTag, lnkGit, btnOpenGit, btnCopyGit });

            // Card 2: GitHub Auto-Update Card (Preserves 100% User Skins & Data!)
            CardPanel cardUpd = new CardPanel
            {
                Location = new Point(26, 214),
                Size = new Size(660, 148),
                FillColor = Color.FromArgb(248, 250, 255),
                BorderColor = Color.FromArgb(199, 218, 250),
                CornerRadius = 14
            };

            Label lUpdHead = new Label
            {
                Text = string.Format("Cập Nhật Phiên Bản  (Hiện tại: v{0})", UpdateManager.CurrentVersion),
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UiTheme.PrimarySoftFg,
                BackColor = cardUpd.FillColor,
                AutoSize = true,
                Location = new Point(18, 14)
            };

            Label lUpdRepo = new Label
            {
                Text = "Nguồn: github.com/" + UpdateManager.GetRepoSlug(_kitDir) + "  •  Bảo toàn 100% skin & dữ liệu",
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = UiTheme.TextMuted,
                BackColor = cardUpd.FillColor,
                AutoSize = true,
                Location = new Point(18, 38),
                UseMnemonic = false
            };

            _lblUpdateStatus = new Label
            {
                Text = "Sẵn sàng kiểm tra phiên bản mới từ GitHub...",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                BackColor = cardUpd.FillColor,
                Location = new Point(18, 62),
                Size = new Size(624, 24),
                UseMnemonic = false
            };

            _prgUpdate = new ProgressBar
            {
                Location = new Point(18, 88),
                Size = new Size(340, 12),
                Visible = false
            };

            _btnCheckUpdate = new ModernButton
            {
                Text = "Kiểm tra cập nhật",
                Kind = ModernButtonKind.Soft,
                Glyph = GlyphKind.Reset,
                CornerRadius = 9,
                Size = new Size(162, 34),
                Location = new Point(18, 102)
            };
            _btnCheckUpdate.Click += delegate { RunUpdateCheck(false); };

            _btnDoUpdate = new ModernButton
            {
                Text = "Cập nhật ngay",
                Kind = ModernButtonKind.Success,
                Glyph = GlyphKind.Save,
                CornerRadius = 9,
                Size = new Size(156, 34),
                Location = new Point(190, 102),
                Enabled = false
            };
            _btnDoUpdate.Click += BtnDoUpdate_Click;

            ModernButton btnOpenRel = new ModernButton
            {
                Text = "Trang Releases ↗",
                Kind = ModernButtonKind.Soft,
                CornerRadius = 9,
                Size = new Size(134, 34),
                Location = new Point(508, 102)
            };
            btnOpenRel.Click += delegate
            {
                string u = (_latestUpdate != null && !string.IsNullOrEmpty(_latestUpdate.ReleasePageUrl))
                    ? _latestUpdate.ReleasePageUrl
                    : ("https://github.com/" + UpdateManager.GetRepoSlug(_kitDir) + "/releases");
                try { Process.Start(u); } catch { }
            };

            cardUpd.Controls.AddRange(new Control[] { lUpdHead, lUpdRepo, _lblUpdateStatus, _prgUpdate, _btnCheckUpdate, _btnDoUpdate, btnOpenRel });

            Label lCredit = new Label
            {
                Text = "✦ Hướng dẫn nhanh: Chọn mục ở 'Tài Nguyên' → kéo ảnh vào khung hoặc bấm 'Chọn ảnh từ máy...' → kéo vạch vàng cắt phần thừa → bấm 'Lưu tài nguyên' → bấm 'Xuất APK (Build + Sign)' ở góc trên.",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = UiTheme.TextMuted,
                Location = new Point(26, 376),
                Size = new Size(660, 40)
            };

            Label lFooter = new Label
            {
                Text = "Crafted with ♥ by Du0ngVanBa0  •  Chỉ tùy biến tài nguyên hiển thị phía client (Asset-Only)",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextSubtle,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(26, 434),
                Size = new Size(660, 24)
            };

            body.Controls.AddRange(new Control[] { lIntro, pnlTags, cardGit, cardUpd, lCredit, lFooter });
            _aboutCard.Controls.Add(banner);
            _aboutCard.Controls.Add(body);
            page.Controls.Add(_aboutCard);
            page.Resize += delegate { CenterAboutCard(); };
            CenterAboutCard();
        }

        private void RunUpdateCheck(bool silent)
        {
            if (_checkingUpdate || _downloadingUpdate) return;
            _checkingUpdate = true;
            _btnCheckUpdate.Enabled = false;
            _lblUpdateStatus.ForeColor = UiTheme.TextMuted;
            _lblUpdateStatus.Text = "Đang kiểm tra phiên bản mới từ GitHub...";

            Thread th = new Thread(delegate()
            {
                UpdateInfo info = UpdateManager.CheckForUpdate(_kitDir);
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        _checkingUpdate = false;
                        _btnCheckUpdate.Enabled = true;
                        _latestUpdate = info;
                        _lblUpdateStatus.Text = info.StatusMessage;

                        if (info.HasUpdate)
                        {
                            _lblUpdateStatus.ForeColor = UiTheme.SuccessSoftFg;
                            _btnDoUpdate.Enabled = true;
                            _btnDoUpdate.Text = L10n.T("Cập nhật v", "Update v") + info.LatestVersion;
                            _btnHeaderUpdate.Text = L10n.T("Cập nhật v", "Update v") + info.LatestVersion;
                            _btnHeaderUpdate.Visible = true;
                            _navInfo.ShowBadge = true;
                            ShowForceUpdateGate(info);
                        }
                        else
                        {
                            _lblUpdateStatus.ForeColor = info.Success ? UiTheme.TextMain : UiTheme.DangerSoftFg;
                            _btnDoUpdate.Enabled = false;
                            _btnDoUpdate.Text = L10n.T("Đã mới nhất", "Up to date");
                            _btnHeaderUpdate.Visible = false;
                            _navInfo.ShowBadge = false;
                            if (!silent && !info.Success)
                            {
                                MessageBox.Show(info.StatusMessage, L10n.T("Kiểm tra cập nhật", "Check for Updates"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                        }
                    }));
                }
                catch { }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void ShowForceUpdateGate(UpdateInfo info)
        {
            if (_forceUpdateShown || info == null || !info.HasUpdate) return;
            _forceUpdateShown = true;
            try
            {
                using (ForceUpdateDialog dlg = new ForceUpdateDialog(_kitDir, info, Icon))
                {
                    dlg.ShowDialog(this);
                }
            }
            catch { }
            // Mandatory update: exit whether the updater script was launched or user dismissed the dialog
            Application.Exit();
        }

        private void BtnDoUpdate_Click(object sender, EventArgs e)
        {
            if (_downloadingUpdate || _latestUpdate == null || !_latestUpdate.HasUpdate) return;

            string notes = UpdateManager.PickLocalizedReleaseNotes(_latestUpdate.ReleaseNotes);
            if (string.IsNullOrWhiteSpace(notes))
                notes = L10n.T("(Không có ghi chú thay đổi)", "(No release notes)");
            if (notes.Length > 600) notes = notes.Substring(0, 600) + "...";

            string msg = L10n.T(
                string.Format(
                    "Đã có phiên bản mới: v{0} (hiện tại: v{1})\n\n" +
                    "Thay đổi:\n{2}\n\n" +
                    "✓ Cập nhật chỉ thay thế file chương trình Studio.\n" +
                    "✓ Toàn bộ skin, ảnh, nhạc nền và bản sao lưu gốc của bạn được GIỮ NGUYÊN 100%.\n\n" +
                    "Bạn có muốn tải và cập nhật ngay bây giờ không?",
                    _latestUpdate.LatestVersion, UpdateManager.CurrentVersion, notes),
                string.Format(
                    "New version available: v{0} (current: v{1})\n\n" +
                    "What's New:\n{2}\n\n" +
                    "✓ Only the Studio executable & catalog are updated.\n" +
                    "✓ 100% of your custom skins, images, BGM, and stock backups are PRESERVED.\n\n" +
                    "Download and update right now?",
                    _latestUpdate.LatestVersion, UpdateManager.CurrentVersion, notes));

            if (MessageBox.Show(msg, L10n.T("Cập nhật MagicOnline Asset Studio", "Update MagicOnline Asset Studio"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _downloadingUpdate = true;
            _btnDoUpdate.Enabled = false;
            _btnCheckUpdate.Enabled = false;
            _btnHeaderUpdate.Enabled = false;
            _prgUpdate.Value = 0;
            _prgUpdate.Visible = true;
            _lblUpdateStatus.ForeColor = UiTheme.Primary;
            _lblUpdateStatus.Text = L10n.T("Đang bắt đầu tải bản cập nhật...", "Starting update download...");

            UpdateInfo targetInfo = _latestUpdate;
            Thread th = new Thread(delegate()
            {
                try
                {
                    bool shouldExit = UpdateManager.DownloadAndApplyUpdate(_kitDir, targetInfo, delegate(int pct, string st)
                    {
                        try
                        {
                            BeginInvoke(new Action(delegate
                            {
                                _prgUpdate.Value = Math.Max(0, Math.Min(100, pct));
                                _lblUpdateStatus.Text = st;
                            }));
                        }
                        catch { }
                    });

                    BeginInvoke(new Action(delegate
                    {
                        _downloadingUpdate = false;
                        if (shouldExit)
                        {
                            Application.Exit();
                        }
                        else
                        {
                            _prgUpdate.Visible = false;
                            _btnCheckUpdate.Enabled = true;
                            _btnDoUpdate.Enabled = true;
                            _btnHeaderUpdate.Enabled = true;
                            _lblUpdateStatus.Text = "Đã mở trang tải bản mới trên trình duyệt.";
                        }
                    }));
                }
                catch (Exception ex)
                {
                    try
                    {
                        BeginInvoke(new Action(delegate
                        {
                            _downloadingUpdate = false;
                            _prgUpdate.Visible = false;
                            _btnCheckUpdate.Enabled = true;
                            _btnDoUpdate.Enabled = true;
                            _btnHeaderUpdate.Enabled = true;
                            _lblUpdateStatus.ForeColor = UiTheme.DangerSoftFg;
                            _lblUpdateStatus.Text = "Cập nhật thất bại: " + ex.Message;
                            MessageBox.Show("Không thể tự động cập nhật:\n" + ex.Message + "\n\nBạn có thể bấm 'Trang Releases' để tải thủ công.",
                                "Lỗi cập nhật", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }));
                    }
                    catch { }
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void CenterAboutCard()
        {
            if (_aboutCard == null || _pnlInfoView == null) return;
            int x = Math.Max(12, (_pnlInfoView.ClientSize.Width - _aboutCard.Width) / 2);
            int y = Math.Max(12, (_pnlInfoView.ClientSize.Height - _aboutCard.Height) / 2);
            _aboutCard.Location = new Point(x, y);
        }

        private void OpenGitHub()
        {
            try { Process.Start(GitHubUrl); }
            catch (Exception ex) { MessageBox.Show("Không mở được trình duyệt: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        private void LoadDefaultBgmIfExists()
        {
            string modBgm = Path.Combine(Path.GetDirectoryName(_kitDir) ?? _kitDir, "tmp_mod_bgm.mp3");
            if (File.Exists(modBgm))
            {
                _playlist.Add(new PlaylistTrack
                {
                    FilePath = modBgm,
                    Title = "Fairy Tail - Main Theme (Piano).mp3",
                    DurationSec = AudioHelper.ProbeMp3DurationSec(modBgm)
                });
                RefreshPlaylistView();
            }
        }

        private void RefreshPlaylistView()
        {
            _lvPlaylist.Items.Clear();
            for (int i = 0; i < _playlist.Count; i++)
            {
                PlaylistTrack tr = _playlist[i];
                ListViewItem lvi = new ListViewItem((i + 1).ToString());
                lvi.SubItems.Add(tr.Title);
                lvi.SubItems.Add(string.Format("{0}:{1:00}", tr.DurationSec / 60, tr.DurationSec % 60));
                _lvPlaylist.Items.Add(lvi);
            }
        }

        private void PopulateImageList()
        {
            string catKey = "ALL";
            switch (_cmbCat.SelectedIndex)
            {
                case 0: catKey = "NhanVat"; break;
                case 1: catKey = "KhungSao"; break;
                case 2: catKey = "TrangBi"; break;
                case 3: catKey = "DaoCu"; break;
                case 4: catKey = "HinhNen"; break;
                case 5: catKey = "GiaoDienUI"; break;
                case 6: catKey = "AnhKhac"; break;
            }
            string q = (_txtSearch.Text ?? "").Trim().ToLowerInvariant();
            int starFilter = (_cmbStar.SelectedIndex > 0) ? (9 - _cmbStar.SelectedIndex) : 0;
            bool onlyEd = _chkOnlyEdited.Checked;

            _filteredImages.Clear();
            for (int i = 0; i < _catalog.Items.Count; i++)
            {
                AssetItem it = _catalog.Items[i];
                if (it.Category == "AmThanh") continue;
                if (catKey != "ALL" && it.Category != catKey) continue;
                if (starFilter > 0 && it.Star != starFilter) continue;
                if (onlyEd && !_catalog.IsModified(it)) continue;
                if (!string.IsNullOrEmpty(q))
                {
                    string hay = (it.Name + " " + it.RelPath + " " + it.SubType + " " + it.Id).ToLowerInvariant();
                    if (!hay.Contains(q)) continue;
                }
                _filteredImages.Add(it);
            }

            _lstAssets.BeginUpdate();
            _lstAssets.Items.Clear();
            for (int i = 0; i < _filteredImages.Count; i++)
            {
                _lstAssets.Items.Add(_filteredImages[i]);
            }
            _lstAssets.EndUpdate();

            if (_filteredImages.Count > 0) _lstAssets.SelectedIndex = 0;
        }

        private void PopulateAudioList()
        {
            int fMode = _cmbAudioFilter.SelectedIndex;
            string q = (_txtAudioSearch.Text ?? "").Trim().ToLowerInvariant();

            _filteredAudio.Clear();
            for (int i = 0; i < _catalog.Items.Count; i++)
            {
                AssetItem it = _catalog.Items[i];
                if (it.Category != "AmThanh") continue;
                if (fMode == 0 && it.SubType != "NhacChinh" && it.SubType != "HieuUngPhoBien") continue;
                if (fMode == 1 && it.SubType != "NhacChinh") continue;
                if (fMode == 2 && it.SubType == "NhacChinh") continue;
                if (!string.IsNullOrEmpty(q))
                {
                    string hay = (it.Name + " " + it.RelPath + " " + it.Notes).ToLowerInvariant();
                    if (!hay.Contains(q)) continue;
                }
                _filteredAudio.Add(it);
            }

            _lvGameAudio.BeginUpdate();
            _lvGameAudio.Items.Clear();
            for (int i = 0; i < _filteredAudio.Count; i++)
            {
                AssetItem it = _filteredAudio[i];
                bool mod = _catalog.IsModified(it);
                ListViewItem lvi = new ListViewItem(it.Name);
                lvi.SubItems.Add(mod ? "Đã sửa" : "Bản gốc");
                if (mod) lvi.ForeColor = UiTheme.SuccessSoftFg;
                _lvGameAudio.Items.Add(lvi);
            }
            _lvGameAudio.EndUpdate();
        }

        private void LstAssets_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _lstAssets.Items.Count) return;
            AssetItem it = (AssetItem)_lstAssets.Items[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool modified = _catalog.IsModified(it);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush clearBr = new SolidBrush(Color.White))
            {
                g.FillRectangle(clearBr, e.Bounds);
            }

            if (selected)
            {
                RectangleF pill = new RectangleF(e.Bounds.X + 2, e.Bounds.Y + 2, e.Bounds.Width - 6, e.Bounds.Height - 4);
                using (GraphicsPath gp = UiTheme.RoundedRect(pill, 7f))
                using (SolidBrush selBr = new SolidBrush(UiTheme.PrimarySoftBg))
                {
                    g.FillPath(selBr, gp);
                }
            }

            // Small modern image icon chip on left
            RectangleF iconR = new RectangleF(e.Bounds.X + 8, e.Bounds.Y + 7, 13, 13);
            Color iconCol = modified ? UiTheme.SuccessBg : (selected ? UiTheme.Primary : Color.FromArgb(96, 165, 250));
            ModernButton.DrawGlyph(g, GlyphKind.Image, iconR, iconCol);

            string text = (modified ? "[ĐÃ SỬA] " : "") + it.DisplayLabel;
            Color fg = selected ? UiTheme.PrimarySoftFg : (modified ? UiTheme.SuccessSoftFg : UiTheme.TextMain);
            using (Font f = new Font("Segoe UI", 8.75f, selected ? FontStyle.Bold : FontStyle.Regular))
            using (SolidBrush tb = new SolidBrush(fg))
            using (StringFormat sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(text, f, tb, new RectangleF(e.Bounds.X + 26, e.Bounds.Y, e.Bounds.Width - 32, e.Bounds.Height), sf);
            }
        }

        private void LstAssets_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_lstAssets.SelectedIndex < 0 || _lstAssets.SelectedIndex >= _filteredImages.Count) return;
            _selectedItem = _filteredImages[_lstAssets.SelectedIndex];

            _updatingUi = true;
            _pnlCharSlot.Visible = (_selectedItem.Category == "NhanVat");
            if (_selectedItem.Category == "NhanVat" && !_radBigFace.Checked && !_radFace.Checked)
            {
                _radBigFace.Checked = true;
            }
            _updatingUi = false;

            LoadSelectedAssetIntoEditor();
        }

        private void LoadSelectedAssetIntoEditor()
        {
            if (_selectedItem == null) return;
            bool isAlt = (_selectedItem.Category == "NhanVat" && _radFace.Checked && !string.IsNullOrEmpty(_selectedItem.AltHashFile));
            string h = isAlt ? _selectedItem.AltHashFile : _selectedItem.HashFile;
            string rel = isAlt ? _selectedItem.AltRelPath : _selectedItem.RelPath;
            string p = _catalog.GetCurrentAssetPath(h);

            string fmt = "Không rõ";
            Bitmap loaded = null;
            if (File.Exists(p))
            {
                fmt = TamgCrypto.DetectFormat(File.ReadAllBytes(p));
                try { loaded = TamgCrypto.LoadBitmapFromAssetFile(p); } catch { loaded = null; }
            }

            Size target = (_selectedItem.Category == "NhanVat")
                ? (isAlt ? new Size(100, 100) : new Size(540, 750))
                : AssetCatalog.ParseExpectedSize(_selectedItem.ExpectSize, loaded);

            _chkRemoveBlack.Checked = false;
            _editor.LoadImage(loaded, target.Width, target.Height, true);
            if (loaded != null) loaded.Dispose();

            _btnRestoreAsset.Enabled = _catalog.CanRestore(_selectedItem);
            _btnCropFromBigFace.Enabled = (_selectedItem.Category == "NhanVat" && isAlt);
            _lblAssetMeta.Text = string.Format("File : {0}\r\nMD5  : {1}\r\nChuẩn: {2}×{3} ({4})",
                rel, h, target.Width, target.Height, fmt);

            SyncZoomSlider();
            RefreshPreviewCache();
            RenderCompositePreview(true);
            UpdateRightHeroInfoUi();
        }

        private HeroFullInfo GetSelectedHeroInfo()
        {
            if (_selectedItem == null || _selectedItem.Category != "NhanVat" || !_heroDb.IsLoaded) return null;
            int charId = 0;
            int.TryParse(_selectedItem.Id, out charId);
            return _heroDb.GetHero(charId, _selectedItem.SubType);
        }

        private void SetRightPanelMode(bool showHeroInfo)
        {
            HeroFullInfo hero = GetSelectedHeroInfo();
            if (showHeroInfo && hero == null) showHeroInfo = false;
            _showingHeroInfoTab = showHeroInfo;

            if (_pnlPreviewFrame != null) _pnlPreviewFrame.Visible = !showHeroInfo;
            if (_lblPreviewCaption != null) _lblPreviewCaption.Visible = !showHeroInfo;
            if (_heroInfoPanel != null) _heroInfoPanel.Visible = showHeroInfo;

            if (_btnRightTabPreview != null)
            {
                _btnRightTabPreview.Kind = showHeroInfo ? ModernButtonKind.Soft : ModernButtonKind.Primary;
                _btnRightTabPreview.Invalidate();
            }
            if (_btnRightTabHeroInfo != null)
            {
                _btnRightTabHeroInfo.Kind = showHeroInfo ? ModernButtonKind.Primary : ModernButtonKind.Soft;
                _btnRightTabHeroInfo.Invalidate();
            }
        }

        private void UpdateRightHeroInfoUi()
        {
            HeroFullInfo hero = GetSelectedHeroInfo();
            bool hasHero = (hero != null);
            if (_pnlRightTabs != null) _pnlRightTabs.Visible = hasHero;
            if (_pnlHeroInfoFooter != null) _pnlHeroInfoFooter.Visible = hasHero;
            if (_heroInfoPanel != null) _heroInfoPanel.SetHero(hero);

            if (!hasHero && _showingHeroInfoTab)
            {
                SetRightPanelMode(false);
            }
        }

        private void BtnOpenHeroDialog_Click(object sender, EventArgs e)
        {
            HeroFullInfo hero = GetSelectedHeroInfo();
            if (hero == null) return;
            using (HeroInfoDialog dlg = new HeroInfoDialog(hero, _picPreview != null ? _picPreview.Image : null, Icon))
            {
                dlg.ShowDialog(this);
            }
        }

        private void SyncZoomSlider()
        {
            int val = (int)Math.Round(_editor.ZoomFactor * 100f);
            val = Math.Max(_trkZoom.Minimum, Math.Min(_trkZoom.Maximum, val));
            if (_trkZoom.Value != val) _trkZoom.Value = val;
            string zp = val + "%";
            if (_lblZoomPct.Text != zp) _lblZoomPct.Text = zp;
        }

        private void SyncCropUi()
        {
            _updatingUi = true;
            bool isCard = (_editor.TargetWidth == 540 && _editor.TargetHeight == 750);
            _chkClipBottom.Enabled = isCard;
            _chkClipBottom.Checked = _editor.IsCardBottomClipped;
            _updatingUi = false;
        }

        private void LoadImageFromDiskIntoEditor(string filePath)
        {
            try
            {
                byte[] raw = File.ReadAllBytes(filePath);
                Bitmap bmp = TamgCrypto.BytesToIndependentBitmap(TamgCrypto.DecodeAssetBytes(raw));
                if (bmp != null)
                {
                    _chkRemoveBlack.Checked = false;
                    _editor.LoadImage(bmp, _editor.TargetWidth, _editor.TargetHeight);
                    bmp.Dispose();
                    SyncZoomSlider();
                    RenderCompositePreview(true);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không đọc được ảnh: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshNotificationsAsync()
        {
            Thread th = new Thread(delegate()
            {
                try
                {
                    _notifStore.RefreshFromSource();
                    BeginInvoke(new Action(delegate
                    {
                        if (_btnNotif != null) _btnNotif.UnreadCount = _notifStore.UnreadCount;
                    }));
                }
                catch { }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void BtnNotif_Click(object sender, EventArgs e)
        {
            string action = null;
            using (NotificationDialog dlg = new NotificationDialog(_notifStore, Icon))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    action = dlg.SelectedAction;
                }
            }
            if (_btnNotif != null) _btnNotif.UnreadCount = _notifStore.UnreadCount;

            if (string.Equals(action, "open_skin_gallery", StringComparison.OrdinalIgnoreCase))
            {
                SwitchPage(0);
                BtnOpenSkinGallery_Click(null, EventArgs.Empty);
            }
            else if (string.Equals(action, "open_lookup", StringComparison.OrdinalIgnoreCase))
            {
                SwitchPage(2);
            }
            else if (string.Equals(action, "open_audio", StringComparison.OrdinalIgnoreCase))
            {
                SwitchPage(1);
            }
            else if (string.Equals(action, "open_info", StringComparison.OrdinalIgnoreCase))
            {
                SwitchPage(4);
            }
        }

        private void BtnOpenSkinGallery_Click(object sender, EventArgs e)
        {
            string heroHint = (_selectedItem != null && _selectedItem.Category == "NhanVat")
                ? _selectedItem.Name
                : "";
            using (SkinGalleryDialog dlg = new SkinGalleryDialog(_kitDir, heroHint, Icon))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(dlg.SelectedImagePath))
                {
                    LoadImageFromDiskIntoEditor(dlg.SelectedImagePath);
                }
            }
        }

        private void BtnPickImg_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Ảnh PNG / JPG|*.png;*.jpg;*.jpeg;*.bmp|Tất cả|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    LoadImageFromDiskIntoEditor(ofd.FileName);
                }
            }
        }

        private void BtnCropFromBigFace_Click(object sender, EventArgs e)
        {
            if (_selectedItem == null || _selectedItem.Category != "NhanVat") return;
            string pBig = _catalog.GetCurrentAssetPath(_selectedItem.HashFile);
            using (Bitmap bf = TamgCrypto.LoadBitmapFromAssetFile(pBig))
            {
                if (bf != null)
                {
                    _chkRemoveBlack.Checked = false;
                    _editor.LoadImage(bf, 100, 100);
                    _editor.FillCropCenter();
                    SyncZoomSlider();
                    RenderCompositePreview(true);
                }
            }
        }

        private void BtnSaveAsset_Click(object sender, EventArgs e)
        {
            if (_selectedItem == null || !_editor.HasSource) return;
            bool isAlt = (_selectedItem.Category == "NhanVat" && _radFace.Checked && !string.IsNullOrEmpty(_selectedItem.AltHashFile));
            string rel = isAlt ? _selectedItem.AltRelPath : _selectedItem.RelPath;
            bool asJpg = rel.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || rel.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase);

            using (Bitmap rendered = _editor.RenderOutputBitmap())
            {
                _catalog.SaveBitmapAsset(_selectedItem, isAlt, rendered, asJpg);
            }

            _btnRestoreAsset.Enabled = _catalog.CanRestore(_selectedItem);
            _lstAssets.Invalidate();
            RefreshStats();
            MessageBox.Show("Đã lưu thay đổi vào tài nguyên APK!\nBấm 'Xuất APK (Build + Sign)' khi bạn muốn đóng gói file cài đặt.", "Đã lưu", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnRestoreAsset_Click(object sender, EventArgs e)
        {
            if (_selectedItem == null) return;
            bool isAlt = (_selectedItem.Category == "NhanVat" && _radFace.Checked);
            if (_catalog.RestoreOriginal(_selectedItem, _selectedItem.Category == "NhanVat" ? !isAlt : false, _selectedItem.Category == "NhanVat" ? isAlt : false))
            {
                LoadSelectedAssetIntoEditor();
                _lstAssets.Invalidate();
                RefreshStats();
            }
            else
            {
                MessageBox.Show("Mục này đang là bản gốc hoặc chưa có bản sao lưu.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static Bitmap ToFastPArgb(Bitmap src)
        {
            if (src == null) return null;
            Bitmap fast = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(fast))
            {
                g.DrawImage(src, 0, 0, src.Width, src.Height);
            }
            src.Dispose();
            return fast;
        }

        private void DisposePreviewCache()
        {
            if (_pvQFrm != null) { _pvQFrm.Dispose(); _pvQFrm = null; }
            if (_pvSqFrm != null) { _pvSqFrm.Dispose(); _pvSqFrm = null; }
            if (_pvOtherSlot != null) { _pvOtherSlot.Dispose(); _pvOtherSlot = null; }
            if (_pvSampleHero != null) { _pvSampleHero.Dispose(); _pvSampleHero = null; }
            if (_pvSampleFace != null) { _pvSampleFace.Dispose(); _pvSampleFace = null; }
        }

        private void RefreshPreviewCache()
        {
            DisposePreviewCache();
            if (_selectedItem == null) return;

            if (_selectedItem.Category == "NhanVat")
            {
                int star = Math.Max(1, Math.Min(8, _selectedItem.Star));
                string qRel = (star <= 1) ? "images/quality00.png" : string.Format("images/quality0{0}.png", star);
                string qHash = TamgCrypto.GetMd5Hex(qRel);
                string sqHash = TamgCrypto.GetMd5Hex(string.Format("images/squadRect_{0}.png", star));
                bool editingFace = _radFace.Checked;

                _pvQFrm = ToFastPArgb(TamgCrypto.LoadBitmapFromAssetFile(_catalog.GetAssetPath(qHash)));
                _pvSqFrm = ToFastPArgb(TamgCrypto.LoadBitmapFromAssetFile(_catalog.GetAssetPath(sqHash)));
                string otherHash = editingFace ? _selectedItem.HashFile : _selectedItem.AltHashFile;
                _pvOtherSlot = ToFastPArgb(TamgCrypto.LoadBitmapFromAssetFile(_catalog.GetCurrentAssetPath(otherHash)));
            }
            else if (_selectedItem.Category == "KhungSao")
            {
                if (_selectedItem.RelPath.Contains("quality"))
                {
                    string sampleHash = TamgCrypto.GetMd5Hex("images/bigFace/nazi6.png");
                    _pvSampleHero = ToFastPArgb(TamgCrypto.LoadBitmapFromAssetFile(_catalog.GetAssetPath(sampleHash)));
                }
                else if (_selectedItem.RelPath.Contains("squadRect"))
                {
                    string sampleFace = TamgCrypto.GetMd5Hex("images/face/nazi6.png");
                    _pvSampleFace = ToFastPArgb(TamgCrypto.LoadBitmapFromAssetFile(_catalog.GetAssetPath(sampleFace)));
                }
            }
            else if (_selectedItem.Category == "TrangBi" || _selectedItem.Category == "DaoCu")
            {
                int star = Math.Max(1, Math.Min(8, _selectedItem.Star));
                string sqHash = TamgCrypto.GetMd5Hex(string.Format("images/squadRect_{0}.png", star));
                _pvSqFrm = ToFastPArgb(TamgCrypto.LoadBitmapFromAssetFile(_catalog.GetAssetPath(sqHash)));
            }
        }

        private void SchedulePreviewUpdate()
        {
            if (_selectedItem == null) return;
            int tick = Environment.TickCount;
            if (unchecked(tick - _lastPreviewTick) >= 22)
            {
                _lastPreviewTick = tick;
                RenderCompositePreview(false);
            }
            _previewHqTimer.Stop();
            _previewHqTimer.Start();
        }

        private void DrawSquareWithIcon(Graphics g, Bitmap frameBmp, Bitmap iconBmp, Rectangle sqRect, bool isAvatarFace)
        {
            if (frameBmp != null) g.DrawImage(frameBmp, sqRect);
            if (iconBmp != null)
            {
                float ratio = isAvatarFace ? (138f / 159f) : 0.88f;
                int iw = (int)Math.Round(sqRect.Width * ratio);
                int ih = (int)Math.Round(sqRect.Height * ratio);
                int ix = sqRect.X + (sqRect.Width - iw) / 2;
                int iy = sqRect.Y + (sqRect.Height - ih) / 2;
                g.SetClip(new Rectangle(ix, iy, iw, ih));
                g.DrawImage(iconBmp, ix, iy, iw, ih);
                g.ResetClip();
            }
        }

        private void DrawSquareWithEditor(Graphics g, Bitmap frameBmp, Rectangle sqRect, bool isAvatarFace, bool highQuality)
        {
            if (frameBmp != null) g.DrawImage(frameBmp, sqRect);
            float ratio = isAvatarFace ? (138f / 159f) : 0.88f;
            int iw = (int)Math.Round(sqRect.Width * ratio);
            int ih = (int)Math.Round(sqRect.Height * ratio);
            int ix = sqRect.X + (sqRect.Width - iw) / 2;
            int iy = sqRect.Y + (sqRect.Height - ih) / 2;
            _editor.DrawOutputTo(g, new Rectangle(ix, iy, iw, ih), highQuality);
        }

        private void RenderCompositePreview()
        {
            RenderCompositePreview(true);
        }

        private void RenderCompositePreview(bool highQuality)
        {
            if (_selectedItem == null) return;
            if (_previewSurface == null)
            {
                _previewSurface = new Bitmap(340, 625, PixelFormat.Format32bppPArgb);
                _picPreview.Image = _previewSurface;
            }
            using (Graphics g = Graphics.FromImage(_previewSurface))
            {
                g.Clear(UiTheme.PreviewNavy);
                g.CompositingQuality = highQuality ? CompositingQuality.HighQuality : CompositingQuality.HighSpeed;
                g.SmoothingMode = highQuality ? SmoothingMode.HighQuality : SmoothingMode.HighSpeed;
                g.InterpolationMode = highQuality ? InterpolationMode.HighQualityBicubic : InterpolationMode.Low;
                g.PixelOffsetMode = highQuality ? PixelOffsetMode.HighQuality : PixelOffsetMode.HighSpeed;

                if (_selectedItem.Category == "NhanVat")
                {
                    int star = Math.Max(1, Math.Min(8, _selectedItem.Star));
                    bool editingFace = _radFace.Checked;

                    Rectangle cardRect = new Rectangle(17, 10, 306, 425);
                    if (_pvQFrm != null) g.DrawImage(_pvQFrm, cardRect);
                    if (editingFace)
                    {
                        if (_pvOtherSlot != null) g.DrawImage(_pvOtherSlot, cardRect);
                    }
                    else
                    {
                        _editor.DrawOutputTo(g, cardRect, highQuality);
                    }

                    Rectangle sqRect = new Rectangle(92, 452, 156, 156);
                    if (editingFace)
                    {
                        DrawSquareWithEditor(g, _pvSqFrm, sqRect, true, highQuality);
                    }
                    else
                    {
                        DrawSquareWithIcon(g, _pvSqFrm, _pvOtherSlot, sqRect, true);
                    }

                    string cap = string.Format("{0} ({1}★) — Thẻ & Avatar đội hình", _selectedItem.Name, star);
                    if (_lblPreviewCaption.Text != cap) _lblPreviewCaption.Text = cap;
                }
                else if (_selectedItem.Category == "KhungSao")
                {
                    if (_selectedItem.RelPath.Contains("quality"))
                    {
                        Rectangle r = new Rectangle(17, 100, 306, 425);
                        _editor.DrawOutputTo(g, r, highQuality);
                        if (_pvSampleHero != null) g.DrawImage(_pvSampleHero, r);
                    }
                    else if (_selectedItem.RelPath.Contains("squadRect"))
                    {
                        Rectangle r = new Rectangle(70, 212, 200, 200);
                        _editor.DrawOutputTo(g, r, highQuality);
                        if (_pvSampleFace != null)
                        {
                            DrawSquareWithIcon(g, null, _pvSampleFace, r, true);
                        }
                    }
                    else
                    {
                        Rectangle r = FitRect(_editor.TargetWidth, _editor.TargetHeight, new Rectangle(16, 40, 308, 545));
                        _editor.DrawOutputTo(g, r, highQuality);
                    }
                    if (_lblPreviewCaption.Text != _selectedItem.DisplayLabel) _lblPreviewCaption.Text = _selectedItem.DisplayLabel;
                }
                else if (_selectedItem.Category == "TrangBi" || _selectedItem.Category == "DaoCu")
                {
                    int star = Math.Max(1, Math.Min(8, _selectedItem.Star));
                    Rectangle r = new Rectangle(70, 212, 200, 200);
                    DrawSquareWithEditor(g, _pvSqFrm, r, false, highQuality);
                    string cap = string.Format("[{0}★] {1}", star, _selectedItem.Name);
                    if (_lblPreviewCaption.Text != cap) _lblPreviewCaption.Text = cap;
                }
                else
                {
                    Rectangle r = FitRect(_editor.TargetWidth, _editor.TargetHeight, new Rectangle(14, 14, 312, 597));
                    _editor.DrawOutputTo(g, r, highQuality);
                    if (_lblPreviewCaption.Text != _selectedItem.DisplayLabel) _lblPreviewCaption.Text = _selectedItem.DisplayLabel;
                }
            }

            _picPreview.Invalidate();
        }

        private static Rectangle FitRect(int sw, int sh, Rectangle box)
        {
            float s = Math.Min((float)box.Width / Math.Max(1, sw), (float)box.Height / Math.Max(1, sh));
            int nw = Math.Max(1, (int)Math.Round(sw * s));
            int nh = Math.Max(1, (int)Math.Round(sh * s));
            return new Rectangle(box.X + (box.Width - nw) / 2, box.Y + (box.Height - nh) / 2, nw, nh);
        }

        private void BtnAudioPlay_Click(object sender, EventArgs e)
        {
            if (_lvGameAudio.SelectedIndices.Count == 0) return;
            AssetItem it = _filteredAudio[_lvGameAudio.SelectedIndices[0]];
            string p = _catalog.GetAssetPath(it.HashFile);
            AudioHelper.PlayMp3File(p);
            _lblNowPlaying.Text = "Đang phát: " + it.Name;
        }

        private void BtnAudioReplace_Click(object sender, EventArgs e)
        {
            if (_lvGameAudio.SelectedIndices.Count == 0) return;
            int idx = _lvGameAudio.SelectedIndices[0];
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "File nhạc MP3|*.mp3|Tất cả|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    _catalog.SaveAudioAsset(_filteredAudio[idx], ofd.FileName);
                    PopulateAudioList();
                    if (idx < _lvGameAudio.Items.Count) _lvGameAudio.Items[idx].Selected = true;
                    RefreshStats();
                }
            }
        }

        private void BtnAudioRestore_Click(object sender, EventArgs e)
        {
            if (_lvGameAudio.SelectedIndices.Count == 0) return;
            int idx = _lvGameAudio.SelectedIndices[0];
            if (_catalog.RestoreOriginal(_filteredAudio[idx], false, false))
            {
                PopulateAudioList();
                if (idx < _lvGameAudio.Items.Count) _lvGameAudio.Items[idx].Selected = true;
                RefreshStats();
            }
        }

        private void BtnProcessFfmpeg_Click(object sender, EventArgs e)
        {
            if (_lvGameAudio.SelectedIndices.Count == 0) return;
            int idx = _lvGameAudio.SelectedIndices[0];
            AssetItem it = _filteredAudio[idx];
            string src = _catalog.GetAssetPath(it.HashFile);
            string tmpOut = Path.Combine(Path.GetTempPath(), "mod_ffmpeg_audio_out.mp3");
            double st = 0, ed = 0;
            double.TryParse(_txtTrimStart.Text, out st);
            double.TryParse(_txtTrimEnd.Text, out ed);
            try
            {
                AudioHelper.Stop();
                AudioHelper.ProcessAudioWithFfmpeg(_ffmpegExe, src, tmpOut, _trkGainDb.Value, _chkFfmpegNorm.Checked, st, ed);
                _catalog.SaveAudioAsset(it, tmpOut);
                PopulateAudioList();
                if (idx < _lvGameAudio.Items.Count) _lvGameAudio.Items[idx].Selected = true;
                RefreshStats();
                MessageBox.Show("Đã xử lý âm lượng / cắt đoạn và lưu thành công!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi FFmpeg", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnPlAdd_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Multiselect = true;
                ofd.Filter = "File nhạc MP3|*.mp3";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    string plDir = Path.Combine(_catalog.ToolsDir, "playlist_cache");
                    if (!Directory.Exists(plDir)) Directory.CreateDirectory(plDir);
                    for (int i = 0; i < ofd.FileNames.Length; i++)
                    {
                        string src = ofd.FileNames[i];
                        string cached = Path.Combine(plDir, Path.GetFileName(src));
                        File.Copy(src, cached, true);
                        _playlist.Add(new PlaylistTrack
                        {
                            FilePath = cached,
                            Title = Path.GetFileName(src),
                            DurationSec = AudioHelper.ProbeMp3DurationSec(cached)
                        });
                    }
                    RefreshPlaylistView();
                }
            }
        }

        private void BtnPlBoost_Click(object sender, EventArgs e)
        {
            if (_lvPlaylist.SelectedIndices.Count == 0) return;
            int idx = _lvPlaylist.SelectedIndices[0];
            PlaylistTrack tr = _playlist[idx];
            string tmpOut = Path.Combine(Path.GetTempPath(), "mod_pl_boost.mp3");
            try
            {
                AudioHelper.Stop();
                AudioHelper.ProcessAudioWithFfmpeg(_ffmpegExe, tr.FilePath, tmpOut, _trkGainDb.Value, _chkFfmpegNorm.Checked, 0, 0);
                File.Copy(tmpOut, tr.FilePath, true);
                tr.DurationSec = AudioHelper.ProbeMp3DurationSec(tr.FilePath);
                RefreshPlaylistView();
                MessageBox.Show("Đã kích âm lượng bài nhạc thành công!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Lỗi FFmpeg", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void MovePlaylistItem(int delta)
        {
            if (_lvPlaylist.SelectedIndices.Count == 0) return;
            int idx = _lvPlaylist.SelectedIndices[0];
            int next = idx + delta;
            if (next < 0 || next >= _playlist.Count) return;
            PlaylistTrack tmp = _playlist[idx];
            _playlist[idx] = _playlist[next];
            _playlist[next] = tmp;
            RefreshPlaylistView();
            _lvPlaylist.Items[next].Selected = true;
        }

        private void AudioTimer_Tick(object sender, EventArgs e)
        {
            string mode = AudioHelper.GetMode();
            if (mode == "playing")
            {
                int len = AudioHelper.GetLengthMs();
                int pos = AudioHelper.GetPositionMs();
                if (len > 0)
                {
                    _prgAudio.Maximum = len;
                    _prgAudio.Value = Math.Min(len, Math.Max(0, pos));
                    TimeSpan tp = TimeSpan.FromMilliseconds(pos);
                    TimeSpan tl = TimeSpan.FromMilliseconds(len);
                    _lblAudioTime.Text = string.Format("{0:00}:{1:00} / {2:00}:{3:00}", (int)tp.TotalMinutes, tp.Seconds, (int)tl.TotalMinutes, tl.Seconds);
                }
            }
        }

        private void ReplaceComboItemsPreservingIndex(ComboBox cmb, object[] items)
        {
            if (cmb == null) return;
            int idx = cmb.SelectedIndex;
            cmb.BeginUpdate();
            cmb.Items.Clear();
            cmb.Items.AddRange(items);
            if (idx >= 0 && idx < cmb.Items.Count) cmb.SelectedIndex = idx;
            else if (cmb.Items.Count > 0) cmb.SelectedIndex = 0;
            cmb.EndUpdate();
        }

        private void ApplyLanguage()
        {
            bool en = L10n.IsEn;
            Text = en
                ? string.Format("MagicOnline Asset Studio v{0} — Skins, Frames, Audio & Stage Drop Lookup", UpdateManager.CurrentVersion)
                : string.Format("MagicOnline Asset Studio v{0} — Tùy Biến Ảnh, Khung, Trang Bị & Tra Cứu Ải", UpdateManager.CurrentVersion);

            if (_btnLang != null) _btnLang.Text = en ? "EN ⇄ VI" : "VI ⇄ EN";
            if (_btnBuildApk != null) _btnBuildApk.Text = en ? "Export APK (Build + Sign)" : "Xuất APK (Build + Sign)";
            if (_btnOpenFolder != null) _btnOpenFolder.Text = en ? "Open Folder" : "Mở Thư mục";
            if (_btnHeaderUpdate != null) _btnHeaderUpdate.Text = en ? "Update Ready" : "Cập nhật mới";

            if (_navAssets != null) _navAssets.Text = en ? "Assets" : "Tài Nguyên";
            if (_navAudio != null) _navAudio.Text = en ? "Audio" : "Âm Thanh";
            if (_navLookup != null) _navLookup.Text = en ? "Drop DB" : "Tra Cứu Ải";
            if (_navLog != null) _navLog.Text = en ? "Build Log" : "Nhật Ký";
            if (_navInfo != null) _navInfo.Text = en ? "About" : "Thông Tin";

            // Assets page controls
            ReplaceComboItemsPreservingIndex(_cmbCat, en
                ? new object[] { "Heroes (302)", "Star Frames & Cards (31)", "Equipment (89)", "Props & Items (84)", "Backgrounds (46)", "UI & Buttons (773)", "Other MD5 Assets (2,422)", "All Image Assets" }
                : new object[] { "Nhân vật (302 tướng)", "Khung sao & Thẻ (31)", "Trang bị (89)", "Đạo cụ & Vật phẩm (84)", "Hình nền (46)", "Nút & Giao diện UI (773)", "Ảnh khác MD5 (2.422)", "Tất cả tài nguyên ảnh" });
            ReplaceComboItemsPreservingIndex(_cmbStar, new object[] { en ? "All" : "Tất cả", "8★", "7★", "6★", "5★", "4★", "3★", "2★", "1★" });

            if (_chkOnlyEdited != null) _chkOnlyEdited.Text = en ? "Show modified only (differs from stock)" : "Chỉ hiện mục đã sửa (khác bản gốc)";
            if (_radBigFace != null) _radBigFace.Text = en ? "Full Body" : "Toàn Thân";
            if (_radFace != null) _radFace.Text = en ? "Avatar" : "Avatar Vuông";
            if (_btnCropFromBigFace != null) _btnCropFromBigFace.Text = en ? "Crop Avatar" : "Cắt Avatar";
            if (_lblSkinRefHint != null) _lblSkinRefHint.Text = en
                ? "✦ Mod Skin Reference Gallery: 299 unique hero skins ready to preview & apply!"
                : "✦ Kho Ảnh Tham Khảo Mod: 299 ảnh tướng độc bản có sẵn để chọn & áp dụng ngay!";
            if (_btnOpenSkinGallery != null) _btnOpenSkinGallery.Text = en ? "Skin Gallery" : "Kho Ảnh Mod";
            if (_btnPickImg != null) _btnPickImg.Text = en ? "Choose Image..." : "Chọn ảnh từ máy...";
            if (_btnFit != null) _btnFit.Text = en ? "Fit" : "Vừa khung";
            if (_btnFill != null) _btnFill.Text = en ? "Fill" : "Lấp đầy";
            if (_chkClipBottom != null) _chkClipBottom.Text = en ? "Clip above plaque (y=647)" : "Cắt trên đáy thẻ (y=647)";
            if (_btnResetCrop != null) _btnResetCrop.Text = en ? "Reset Crop" : "Đặt lại vùng cắt";
            if (_chkRemoveBlack != null) _chkRemoveBlack.Text = en ? "Remove black bg" : "Xóa nền đen";
            if (_btnSaveAsset != null) _btnSaveAsset.Text = en ? "Save Asset" : "Lưu tài nguyên";
            if (_btnRestoreAsset != null) _btnRestoreAsset.Text = en ? "Restore Stock" : "Khôi phục gốc";
            if (_btnRightTabPreview != null) _btnRightTabPreview.Text = en ? "1:1 Preview" : "Xem trước 1:1";
            if (_btnRightTabHeroInfo != null) _btnRightTabHeroInfo.Text = en ? "Hero Info" : "Thông tin tướng";
            if (_btnOpenHeroDialog != null) _btnOpenHeroDialog.Text = en ? "Open Full Hero Info (Skills / Awake / Fate)" : "Xem Full Thông Tin Tướng (Skill / Awake / Kích duyên)";

            // Audio page controls
            if (_btnMiniStop != null) _btnMiniStop.Text = en ? "Stop" : "Dừng";
            if (_btnPlAdd != null) _btnPlAdd.Text = en ? "Add MP3..." : "Thêm MP3...";
            if (_btnPlPlay != null) _btnPlPlay.Text = en ? "Preview" : "Nghe thử";
            if (_btnPlBoost != null) _btnPlBoost.Text = en ? "Boost Vol" : "Kích tiếng";
            if (_btnPlUp != null) _btnPlUp.Text = en ? "Up" : "Lên";
            if (_btnPlDown != null) _btnPlDown.Text = en ? "Down" : "Xuống";
            if (_btnPlRemove != null) _btnPlRemove.Text = en ? "Del" : "Xóa";
            if (_btnAudioPlay != null) _btnAudioPlay.Text = en ? "Preview" : "Nghe thử";
            if (_btnAudioReplace != null) _btnAudioReplace.Text = en ? "Replace MP3..." : "Thay bằng MP3 khác...";
            if (_btnAudioRestore != null) _btnAudioRestore.Text = en ? "Restore Stock" : "Khôi phục gốc";

            // Lookup page controls
            if (_lblLookupSearch != null) _lblLookupSearch.Text = en ? "Search / ID:" : "Tìm tên / ID:";
            if (_lblLookupKind != null) _lblLookupKind.Text = en ? "Type:" : "Loại:";
            if (_lblLookupStar != null) _lblLookupStar.Text = en ? "Star:" : "Sao:";
            if (_lblLookupDiff != null) _lblLookupDiff.Text = en ? "Mode:" : "Chế độ:";
            if (_chkLookupBonus != null) _chkLookupBonus.Text = en ? "Include 1st-clear bonus" : "Gồm rương thưởng 1 lần";
            if (_btnLookupCopy != null) _btnLookupCopy.Text = en ? "Copy List" : "Sao chép DS";
            if (_lblLookupDetTitle != null)
                _lblLookupDetTitle.Text = en ? "ALL DROPS IN SELECTED STAGE (BOX 1–4 & 1ST-CLEAR BONUS)" : "TOÀN BỘ VẬT PHẨM RỚT CỦA ẢI ĐANG CHỌN (BOX 1–4 & THƯỞNG LẦN ĐẦU)";

            ReplaceComboItemsPreservingIndex(_cmbLookupKind, en
                ? new object[] { "Hero Fragments", "Hero Cards", "Equipment", "Props & Materials", "All Items" }
                : new object[] { "Mảnh tướng (Fragment)", "Tướng nguyên con", "Trang bị (Equip)", "Đạo cụ / Nguyên liệu", "Tất cả vật phẩm" });
            ReplaceComboItemsPreservingIndex(_cmbLookupStar, new object[] { en ? "All" : "Tất cả", "8★", "7★", "6★", "5★", "4★", "3★", "2★", "1★" });
            ReplaceComboItemsPreservingIndex(_cmbLookupDiff, en
                ? new object[] { "All Modes", "Normal", "Hard / Elite", "Nightmare (SSS)" }
                : new object[] { "Tất cả chế độ", "Normal (Thường)", "Hard / Elite", "Nightmare (SSS)" });

            if (_lvLookupStages != null && _lvLookupStages.Columns.Count >= 6)
            {
                _lvLookupStages.Columns[0].Text = en ? "Mode" : "Chế độ";
                _lvLookupStages.Columns[1].Text = en ? "Map" : "Vị trí";
                _lvLookupStages.Columns[2].Text = en ? "Chapter" : "Chương";
                _lvLookupStages.Columns[3].Text = en ? "Stage" : "Ải";
                _lvLookupStages.Columns[4].Text = en ? "Drop" : "Rớt";
                _lvLookupStages.Columns[5].Text = en ? "Req / Runs / AP" : "Yêu cầu / Lượt / TL";
            }

            // Info / Update buttons
            if (_btnCheckUpdate != null) _btnCheckUpdate.Text = en ? "Check Updates" : "Kiểm tra cập nhật";

            RefreshStats();
            if (_dropDb.IsLoaded) RefreshLookupItems();
            UpdateRightHeroInfoUi();
        }

        private void RefreshStats()
        {
            int modCnt = 0;
            for (int i = 0; i < _catalog.Items.Count; i++)
            {
                if (_catalog.IsModified(_catalog.Items[i])) modCnt++;
            }
            _lblStats.Text = string.Format(
                L10n.T("Thư mục: {0}  |  Tổng mục: {1}  |  Đã tùy biến: {2}  |  FFmpeg: {3}",
                       "Folder: {0}  |  Total: {1}  |  Modified: {2}  |  FFmpeg: {3}"),
                _kitDir, _catalog.Items.Count, modCnt,
                _ffmpegExe != null ? L10n.T("Có sẵn", "Ready") : L10n.T("Chưa có", "Missing"));
        }

        private BgmPlaybackMode GetSelectedBgmMode()
        {
            if (_radBgmSingle.Checked) return BgmPlaybackMode.SingleLoopForever;
            if (_radBgmSeq.Checked) return BgmPlaybackMode.PlaylistSequential;
            if (_radBgmShuffle.Checked) return BgmPlaybackMode.PlaylistShuffle;
            return BgmPlaybackMode.PureAssetOnly;
        }

        private void AppendLog(string line)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(AppendLog), line);
                return;
            }
            _txtLog.AppendText(line + "\r\n");
        }

        private void BtnBuildApk_Click(object sender, EventArgs e)
        {
            if (_isBuilding) return;

            bool needDownloadJre = string.IsNullOrEmpty(ApkBuilder.FindJavaExe(_kitDir));
            if (needDownloadJre)
            {
                DialogResult dr = MessageBox.Show(
                    L10n.T(
                        "Máy tính này chưa cài Java (cần thiết để đóng gói & ký file APK).\n\nBạn có muốn tự động tải Java 17 Portable (~45 MB) vào thư mục tools\\jre và tiếp tục Xuất APK ngay không?",
                        "Java was not found on this PC (required to build & sign APKs).\n\nDo you want to automatically download portable Java 17 (~45 MB) into tools\\jre and continue exporting the APK now?"),
                    L10n.T("Chưa có Java", "Java Required"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (dr != DialogResult.Yes) return;
            }

            BgmPlaybackMode mode = GetSelectedBgmMode();
            List<PlaylistTrack> plCopy = new List<PlaylistTrack>(_playlist);
            int volPct = _trkGameBgmVol.Value;

            _isBuilding = true;
            _btnBuildApk.Enabled = false;
            SwitchPage(3);
            _txtLog.Clear();
            AppendLog("=== BẮT ĐẦU ĐÓNG GÓI & KÝ APK ===");

            Thread th = new Thread(delegate()
            {
                try
                {
                    if (needDownloadJre)
                    {
                        ApkBuilder.DownloadPortableJre(_kitDir, AppendLog);
                    }
                    string outApk = ApkBuilder.BuildAndSignApk(_catalog, mode, plCopy, volPct, AppendLog);
                    BeginInvoke(new Action(delegate
                    {
                        _isBuilding = false;
                        _btnBuildApk.Enabled = true;
                        RefreshStats();
                        MessageBox.Show("Xuất & Ký APK thành công!\n\n" + outApk + "\n\n(Nhớ gỡ bản cũ trên máy/giả lập trước khi cài bản mới)",
                            "Hoàn tất", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }));
                }
                catch (Exception ex)
                {
                    AppendLog("[LỖI] " + ex.Message);
                    BeginInvoke(new Action(delegate
                    {
                        _isBuilding = false;
                        _btnBuildApk.Enabled = true;
                        MessageBox.Show("Build APK thất bại:\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }));
                }
            });
            th.IsBackground = true;
            th.Start();
        }
    }
}
