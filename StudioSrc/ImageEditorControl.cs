using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace MagicOnlineAssetStudio
{
    public class ImageEditorControl : Panel
    {
        private Bitmap _rawSource;
        private Bitmap _processedSource;
        private Bitmap _displaySource;
        private int _targetW = 540;
        private int _targetH = 750;
        private float _zoom = 1.0f;
        private float _offsetX = 0f;
        private float _offsetY = 0f;
        private float _cropLeft = 0f;
        private float _cropTop = 0f;
        private float _cropRight = 540f;
        private float _cropBottom = 750f;
        private bool _removeBlack = false;
        private int _blackThresh = 22;

        private int _dragMode = 0; // 0=none, 1=pan image, 2=cropBottom, 3=cropTop, 4=cropLeft, 5=cropRight
        private bool _fastMode = false;
        private bool _showGrid = true;
        private System.Windows.Forms.Timer _idleHqTimer;
        private Point _lastMouse;

        // Reusable GDI resources (zero per-frame allocations in OnPaint)
        private Bitmap _checkerTile;
        private TextureBrush _checkerBrush;
        private ImageAttributes _ghostAttr;
        private SolidBrush _cutMaskBrush;
        private SolidBrush _emptyFgBrush;
        private SolidBrush _pillActiveBg;
        private SolidBrush _pillActiveFg;
        private SolidBrush _pillGuideBg;
        private SolidBrush _pillGuideFg;
        private SolidBrush _infoBgBrush;
        private SolidBrush _infoFgBrush;
        private Pen _borderPen;
        private Pen _cropPen;
        private Pen _guidePen;
        private Font _pillFont;
        private StringFormat _centerFormat;

        public const float CardPlaqueY = 647f;

        public event EventHandler EditedChanged;
        public event EventHandler CropChanged;

        public ImageEditorControl()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Color.FromArgb(247, 249, 253);
            Cursor = Cursors.SizeAll;

            _checkerTile = new Bitmap(24, 24, PixelFormat.Format32bppPArgb);
            using (Graphics cg = Graphics.FromImage(_checkerTile))
            using (Brush b1 = new SolidBrush(Color.White))
            using (Brush b2 = new SolidBrush(Color.FromArgb(234, 239, 247)))
            {
                cg.FillRectangle(b1, 0, 0, 12, 12);
                cg.FillRectangle(b1, 12, 12, 12, 12);
                cg.FillRectangle(b2, 12, 0, 12, 12);
                cg.FillRectangle(b2, 0, 12, 12, 12);
            }
            _checkerBrush = new TextureBrush(_checkerTile, WrapMode.Tile);

            ColorMatrix cm = new ColorMatrix();
            cm.Matrix33 = 0.25f;
            _ghostAttr = new ImageAttributes();
            _ghostAttr.SetColorMatrix(cm);

            _cutMaskBrush = new SolidBrush(Color.FromArgb(105, 220, 38, 38));
            _emptyFgBrush = new SolidBrush(Color.FromArgb(130, 145, 168));
            _pillActiveBg = new SolidBrush(Color.FromArgb(245, 245, 158, 11));
            _pillActiveFg = new SolidBrush(Color.White);
            _pillGuideBg = new SolidBrush(Color.FromArgb(225, 30, 41, 59));
            _pillGuideFg = new SolidBrush(Color.FromArgb(254, 240, 138));
            _infoBgBrush = new SolidBrush(Color.FromArgb(245, 248, 252));
            _infoFgBrush = new SolidBrush(Color.FromArgb(71, 85, 105));
            _borderPen = new Pen(Color.FromArgb(59, 130, 246), 1.8f);
            _cropPen = new Pen(Color.FromArgb(245, 158, 11), 2f) { DashStyle = DashStyle.Dash };
            _guidePen = new Pen(Color.FromArgb(217, 119, 6), 1.5f) { DashStyle = DashStyle.Dash };
            _pillFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            _centerFormat = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            _idleHqTimer = new System.Windows.Forms.Timer();
            _idleHqTimer.Interval = 120;
            _idleHqTimer.Tick += delegate
            {
                _idleHqTimer.Stop();
                if (_dragMode == 0 && _fastMode)
                {
                    _fastMode = false;
                    Invalidate();
                }
            };

            Resize += delegate { Invalidate(); };
        }

        private void EnterFastMode()
        {
            _fastMode = true;
            _idleHqTimer.Stop();
            _idleHqTimer.Start();
        }

        public int TargetWidth { get { return _targetW; } }
        public int TargetHeight { get { return _targetH; } }
        public float ZoomFactor { get { return _zoom; } }
        public bool HasSource { get { return _processedSource != null; } }
        public bool IsInteracting { get { return _dragMode != 0 || _fastMode; } }
        public float CropBottom { get { return _cropBottom; } }
        public bool IsCardBottomClipped { get { return _targetW == 540 && _targetH == 750 && _cropBottom <= CardPlaqueY + 1f; } }
        public bool ShowGrid
        {
            get { return _showGrid; }
            set { if (_showGrid != value) { _showGrid = value; Invalidate(); } }
        }

        public void StepZoom(float factor)
        {
            if (_processedSource == null) return;
            float oldZoom = _zoom;
            float newZoom = Math.Max(0.05f, Math.Min(8.0f, oldZoom * factor));
            float cx = _targetW / 2f;
            float cy = _targetH / 2f;
            _offsetX = cx - (cx - _offsetX) * (newZoom / oldZoom);
            _offsetY = cy - (cy - _offsetY) * (newZoom / oldZoom);
            _zoom = newZoom;
            EnterFastMode();
            Invalidate();
            RaiseEditedChanged();
        }

        public void DrawOutputTo(Graphics g, Rectangle destRect, bool highQuality)
        {
            Bitmap src = highQuality ? _processedSource : (_displaySource ?? _processedSource);
            if (src == null || _processedSource == null) return;
            float sx = (float)destRect.Width / _targetW;
            float sy = (float)destRect.Height / _targetH;
            Region oldClip = g.Clip;
            RectangleF clipR = new RectangleF(
                destRect.X + _cropLeft * sx,
                destRect.Y + _cropTop * sy,
                Math.Max(1f, (_cropRight - _cropLeft) * sx),
                Math.Max(1f, (_cropBottom - _cropTop) * sy));
            g.SetClip(clipR);
            g.CompositingQuality = highQuality ? CompositingQuality.HighQuality : CompositingQuality.HighSpeed;
            g.InterpolationMode = highQuality ? InterpolationMode.HighQualityBicubic : InterpolationMode.Low;
            g.SmoothingMode = highQuality ? SmoothingMode.HighQuality : SmoothingMode.HighSpeed;
            g.PixelOffsetMode = highQuality ? PixelOffsetMode.HighQuality : PixelOffsetMode.HighSpeed;
            g.DrawImage(src,
                destRect.X + _offsetX * sx,
                destRect.Y + _offsetY * sy,
                _processedSource.Width * _zoom * sx,
                _processedSource.Height * _zoom * sy);
            g.Clip = oldClip;
        }

        public void SetBottomClip(float y)
        {
            _cropBottom = Math.Max(_cropTop + 16f, Math.Min((float)_targetH, y));
            Invalidate();
            RaiseEditedChanged();
            RaiseCropChanged();
        }

        public void ResetCropBounds()
        {
            _cropLeft = 0f;
            _cropTop = 0f;
            _cropRight = _targetW;
            _cropBottom = _targetH;
            Invalidate();
            RaiseEditedChanged();
            RaiseCropChanged();
        }

        public void LoadImage(Bitmap bmp, int targetW, int targetH)
        {
            LoadImage(bmp, targetW, targetH, false);
        }

        public void LoadImage(Bitmap bmp, int targetW, int targetH, bool keepExactIfSameSize)
        {
            DisposeSources();
            _targetW = Math.Max(8, targetW);
            _targetH = Math.Max(8, targetH);
            _cropLeft = 0f;
            _cropTop = 0f;
            _cropRight = _targetW;
            _cropBottom = _targetH;
            if (bmp != null)
            {
                _rawSource = new Bitmap(bmp.Width, bmp.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(_rawSource))
                {
                    g.DrawImage(bmp, 0, 0, bmp.Width, bmp.Height);
                }
            }
            _removeBlack = false;
            RebuildProcessedSource();
            if (keepExactIfSameSize && _processedSource != null && _processedSource.Width == _targetW && _processedSource.Height == _targetH)
            {
                ResetExact1To1();
            }
            else
            {
                if (_targetW == 540 && _targetH == 750 && !keepExactIfSameSize)
                {
                    _cropBottom = CardPlaqueY;
                }
                FitCenter();
            }
            RaiseCropChanged();
        }

        public void ResetExact1To1()
        {
            _zoom = 1.0f;
            _offsetX = 0f;
            _offsetY = 0f;
            Invalidate();
            RaiseEditedChanged();
        }

        public void SetBlackRemoval(bool enabled, int threshold)
        {
            _removeBlack = enabled;
            _blackThresh = Math.Max(0, Math.Min(80, threshold));
            RebuildProcessedSource();
            Invalidate();
            RaiseEditedChanged();
        }

        public void SetZoom(float newZoom)
        {
            float clamped = Math.Max(0.05f, Math.Min(8.0f, newZoom));
            if (Math.Abs(clamped - _zoom) < 0.001f) return;
            _zoom = clamped;
            EnterFastMode();
            Invalidate();
            RaiseEditedChanged();
        }

        public void FitCenter()
        {
            if (_processedSource == null)
            {
                _zoom = 1.0f;
                _offsetX = 0f;
                _offsetY = 0f;
                Invalidate();
                RaiseEditedChanged();
                return;
            }
            if (_processedSource.Width == _targetW && _processedSource.Height == _targetH)
            {
                ResetExact1To1();
                return;
            }
            bool isHeroCard = (_targetW == 540 && _targetH == 750);
            float fitW = (float)_targetW;
            float fitH = isHeroCard ? CardPlaqueY : (float)_targetH;
            _zoom = Math.Min(fitW / _processedSource.Width, fitH / _processedSource.Height);
            float dw = _processedSource.Width * _zoom;
            float dh = _processedSource.Height * _zoom;
            _offsetX = (_targetW - dw) / 2f;
            _offsetY = isHeroCard ? (CardPlaqueY - dh) : ((_targetH - dh) / 2f);
            Invalidate();
            RaiseEditedChanged();
        }

        public void FillCropCenter()
        {
            if (_processedSource == null) return;
            _zoom = Math.Max((float)_targetW / _processedSource.Width, (float)_targetH / _processedSource.Height);
            float dw = _processedSource.Width * _zoom;
            float dh = _processedSource.Height * _zoom;
            _offsetX = (_targetW - dw) / 2f;
            _offsetY = (_targetH - dh) / 2f;
            Invalidate();
            RaiseEditedChanged();
        }

        public Bitmap RenderOutputBitmap()
        {
            Bitmap outBmp = new Bitmap(_targetW, _targetH, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(outBmp))
            {
                g.Clear(Color.Transparent);
                if (_processedSource != null)
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    RectangleF clipR = new RectangleF(
                        _cropLeft,
                        _cropTop,
                        Math.Max(1f, _cropRight - _cropLeft),
                        Math.Max(1f, _cropBottom - _cropTop));
                    g.SetClip(clipR);
                    g.DrawImage(_processedSource, _offsetX, _offsetY, _processedSource.Width * _zoom, _processedSource.Height * _zoom);
                    g.ResetClip();
                }
            }
            return outBmp;
        }

        private void RebuildProcessedSource()
        {
            if (_processedSource != null)
            {
                _processedSource.Dispose();
                _processedSource = null;
            }
            if (_displaySource != null)
            {
                _displaySource.Dispose();
                _displaySource = null;
            }
            if (_rawSource == null) return;
            Bitmap tmp = _removeBlack ? TamgCrypto.RemoveOuterBlackBackground(_rawSource, _blackThresh) : _rawSource;
            _processedSource = new Bitmap(tmp.Width, tmp.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(_processedSource))
            {
                g.DrawImage(tmp, 0, 0, tmp.Width, tmp.Height);
            }
            if (_removeBlack && tmp != _rawSource) tmp.Dispose();

            int maxDim = Math.Max(_processedSource.Width, _processedSource.Height);
            if (maxDim > 1000)
            {
                float sc = 1000f / maxDim;
                int dw = Math.Max(1, (int)Math.Round(_processedSource.Width * sc));
                int dh = Math.Max(1, (int)Math.Round(_processedSource.Height * sc));
                _displaySource = new Bitmap(dw, dh, PixelFormat.Format32bppPArgb);
                using (Graphics dg = Graphics.FromImage(_displaySource))
                {
                    dg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    dg.DrawImage(_processedSource, 0, 0, dw, dh);
                }
            }
        }

        private float GetViewScale(out RectangleF cropBox)
        {
            int vw = Math.Max(40, Width - 28);
            int vh = Math.Max(40, Height - 40);
            float s = Math.Min((float)vw / _targetW, (float)vh / _targetH);
            float bw = _targetW * s;
            float bh = _targetH * s;
            cropBox = new RectangleF((Width - bw) / 2f, (Height - 28 - bh) / 2f, bw, bh);
            return s;
        }

        private int HitTestCropHandle(Point pt)
        {
            RectangleF box;
            float vs = GetViewScale(out box);
            float cL = box.Left + _cropLeft * vs;
            float cT = box.Top + _cropTop * vs;
            float cR = box.Left + _cropRight * vs;
            float cB = box.Top + _cropBottom * vs;
            const float tol = 9f;

            // Check bottom cut line first (also check plaque guide y=647 if bottom isn't clipped yet)
            if (pt.X >= box.Left - 8 && pt.X <= box.Right + 8)
            {
                if (Math.Abs(pt.Y - cB) <= tol) return 2;
                if (_targetW == 540 && _targetH == 750 && _cropBottom >= _targetH - 1f)
                {
                    float plaqueScreenY = box.Top + CardPlaqueY * vs;
                    if (Math.Abs(pt.Y - plaqueScreenY) <= tol) return 2;
                }
                if (Math.Abs(pt.Y - cT) <= tol) return 3;
            }
            if (pt.Y >= box.Top - 8 && pt.Y <= box.Bottom + 8)
            {
                if (Math.Abs(pt.X - cL) <= tol) return 4;
                if (Math.Abs(pt.X - cR) <= tol) return 5;
            }
            return 0;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Left && _processedSource != null)
            {
                int hit = HitTestCropHandle(e.Location);
                if (hit > 0)
                {
                    _dragMode = hit;
                    if (hit == 2 && _targetW == 540 && _targetH == 750 && _cropBottom >= _targetH - 1f)
                    {
                        RectangleF box;
                        float vs = GetViewScale(out box);
                        float plaqueScreenY = box.Top + CardPlaqueY * vs;
                        if (Math.Abs(e.Y - plaqueScreenY) <= 9f)
                        {
                            _cropBottom = CardPlaqueY;
                            RaiseCropChanged();
                        }
                    }
                }
                else
                {
                    _dragMode = 1;
                }
                _lastMouse = e.Location;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_processedSource == null) return;

            RectangleF box;
            float vs = GetViewScale(out box);
            if (_dragMode == 0)
            {
                int hit = HitTestCropHandle(e.Location);
                if (hit == 2 || hit == 3) Cursor = Cursors.SizeNS;
                else if (hit == 4 || hit == 5) Cursor = Cursors.SizeWE;
                else Cursor = Cursors.SizeAll;
                return;
            }
            if (vs <= 0.001f) return;

            if (_dragMode == 1)
            {
                _offsetX += (e.X - _lastMouse.X) / vs;
                _offsetY += (e.Y - _lastMouse.Y) / vs;
            }
            else if (_dragMode == 2)
            {
                float ny = (e.Y - box.Top) / vs;
                if (_targetW == 540 && _targetH == 750 && Math.Abs(ny - CardPlaqueY) < 8f) ny = CardPlaqueY;
                _cropBottom = Math.Max(_cropTop + 20f, Math.Min((float)_targetH, ny));
                RaiseCropChanged();
            }
            else if (_dragMode == 3)
            {
                float ny = (e.Y - box.Top) / vs;
                _cropTop = Math.Max(0f, Math.Min(_cropBottom - 20f, ny));
                RaiseCropChanged();
            }
            else if (_dragMode == 4)
            {
                float nx = (e.X - box.Left) / vs;
                _cropLeft = Math.Max(0f, Math.Min(_cropRight - 20f, nx));
                RaiseCropChanged();
            }
            else if (_dragMode == 5)
            {
                float nx = (e.X - box.Left) / vs;
                _cropRight = Math.Max(_cropLeft + 20f, Math.Min((float)_targetW, nx));
                RaiseCropChanged();
            }
            _lastMouse = e.Location;
            EnterFastMode();
            Invalidate();
            RaiseEditedChanged();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragMode != 0)
            {
                _dragMode = 0;
                _fastMode = false;
                _idleHqTimer.Stop();
                Invalidate();
                RaiseEditedChanged();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_processedSource == null) return;
            float factor = e.Delta > 0 ? 1.08f : 0.92f;
            float oldZoom = _zoom;
            float newZoom = Math.Max(0.05f, Math.Min(8.0f, oldZoom * factor));
            float cx = _targetW / 2f;
            float cy = _targetH / 2f;
            _offsetX = cx - (cx - _offsetX) * (newZoom / oldZoom);
            _offsetY = cy - (cy - _offsetY) * (newZoom / oldZoom);
            _zoom = newZoom;
            EnterFastMode();
            Invalidate();
            RaiseEditedChanged();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            bool fast = (_dragMode != 0 || _fastMode);
            g.CompositingQuality = fast ? CompositingQuality.HighSpeed : CompositingQuality.HighQuality;
            g.SmoothingMode = fast ? SmoothingMode.HighSpeed : SmoothingMode.AntiAlias;
            g.PixelOffsetMode = fast ? PixelOffsetMode.HighSpeed : PixelOffsetMode.Default;

            RectangleF box;
            float vs = GetViewScale(out box);

            Region oldClip = g.Clip;
            if (_showGrid)
            {
                _checkerBrush.ResetTransform();
                _checkerBrush.TranslateTransform(box.Left, box.Top);
                g.FillRectangle(_checkerBrush, box);
            }
            else
            {
                using (SolidBrush wb = new SolidBrush(Color.White))
                {
                    g.FillRectangle(wb, box);
                }
            }

            if (_processedSource != null)
            {
                Bitmap paintSrc = fast ? (_displaySource ?? _processedSource) : _processedSource;
                float dx = box.Left + _offsetX * vs;
                float dy = box.Top + _offsetY * vs;
                float dw = _processedSource.Width * _zoom * vs;
                float dh = _processedSource.Height * _zoom * vs;

                if (!fast)
                {
                    g.InterpolationMode = InterpolationMode.Bilinear;
                    g.DrawImage(paintSrc, new Rectangle((int)dx, (int)dy, Math.Max(1, (int)dw), Math.Max(1, (int)dh)),
                        0, 0, paintSrc.Width, paintSrc.Height, GraphicsUnit.Pixel, _ghostAttr);
                }

                RectangleF keepBox = new RectangleF(
                    box.Left + _cropLeft * vs,
                    box.Top + _cropTop * vs,
                    Math.Max(1f, (_cropRight - _cropLeft) * vs),
                    Math.Max(1f, (_cropBottom - _cropTop) * vs));

                g.SetClip(keepBox);
                g.InterpolationMode = fast ? InterpolationMode.Low : InterpolationMode.HighQualityBicubic;
                g.DrawImage(paintSrc, dx, dy, dw, dh);
                g.Clip = oldClip;

                if (_cropTop > 0.5f)
                    g.FillRectangle(_cutMaskBrush, box.Left, box.Top, box.Width, keepBox.Top - box.Top);
                if (_cropBottom < _targetH - 0.5f)
                    g.FillRectangle(_cutMaskBrush, box.Left, keepBox.Bottom, box.Width, box.Bottom - keepBox.Bottom);
                if (_cropLeft > 0.5f)
                    g.FillRectangle(_cutMaskBrush, box.Left, keepBox.Top, keepBox.Left - box.Left, keepBox.Height);
                if (_cropRight < _targetW - 0.5f)
                    g.FillRectangle(_cutMaskBrush, keepBox.Right, keepBox.Top, box.Right - keepBox.Right, keepBox.Height);
            }
            else
            {
                g.DrawString("Chọn ảnh hoặc kéo thả ảnh từ máy vào đây", Font, _emptyFgBrush, box, _centerFormat);
            }

            g.DrawRectangle(_borderPen, box.X, box.Y, box.Width, box.Height);

            bool hasCrop = (_cropLeft > 0.5f || _cropTop > 0.5f || _cropRight < _targetW - 0.5f || _cropBottom < _targetH - 0.5f);
            if (hasCrop)
            {
                float cL = box.Left + _cropLeft * vs;
                float cT = box.Top + _cropTop * vs;
                float cW = Math.Max(1f, (_cropRight - _cropLeft) * vs);
                float cH = Math.Max(1f, (_cropBottom - _cropTop) * vs);
                g.DrawRectangle(_cropPen, cL, cT, cW, cH);

                float midX = cL + cW / 2f;
                float botY = cT + cH;
                RectangleF pill = new RectangleF(midX - 52, botY - 9, 104, 18);
                g.FillRectangle(_pillActiveBg, pill);
                g.DrawString(string.Format("↕ Cắt đáy ({0})", (int)Math.Round(_cropBottom)), _pillFont, _pillActiveFg, pill, _centerFormat);
            }
            else if (_targetW == 540 && _targetH == 750)
            {
                float plaqueY = box.Top + CardPlaqueY * vs;
                g.DrawLine(_guidePen, box.Left, plaqueY, box.Right, plaqueY);
                float midX = box.Left + box.Width / 2f;
                RectangleF pill = new RectangleF(midX - 66, plaqueY - 9, 132, 18);
                g.FillRectangle(_pillGuideBg, pill);
                g.DrawString("↕ Kéo vạch này để cắt", _pillFont, _pillGuideFg, pill, _centerFormat);
            }

            string cropNote = hasCrop
                ? string.Format(" | Cắt: [{0},{1}]→[{2},{3}]", (int)Math.Round(_cropLeft), (int)Math.Round(_cropTop), (int)Math.Round(_cropRight), (int)Math.Round(_cropBottom))
                : "";
            string info = string.Format("Khung: {0}×{1} px | Zoom: {2}%{3} (Kéo ảnh / Kéo cạnh để cắt)",
                _targetW, _targetH, (int)Math.Round(_zoom * 100), cropNote);
            g.FillRectangle(_infoBgBrush, 4, Height - 26, Width - 8, 22);
            g.DrawString(info, Font, _infoFgBrush, 10, Height - 23);
        }

        private void RaiseEditedChanged()
        {
            if (EditedChanged != null) EditedChanged(this, EventArgs.Empty);
        }

        private void RaiseCropChanged()
        {
            if (CropChanged != null) CropChanged(this, EventArgs.Empty);
        }

        private void DisposeSources()
        {
            if (_rawSource != null) { _rawSource.Dispose(); _rawSource = null; }
            if (_processedSource != null) { _processedSource.Dispose(); _processedSource = null; }
            if (_displaySource != null) { _displaySource.Dispose(); _displaySource = null; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeSources();
                if (_idleHqTimer != null) { _idleHqTimer.Dispose(); _idleHqTimer = null; }
                if (_checkerBrush != null) { _checkerBrush.Dispose(); _checkerBrush = null; }
                if (_checkerTile != null) { _checkerTile.Dispose(); _checkerTile = null; }
                if (_ghostAttr != null) { _ghostAttr.Dispose(); _ghostAttr = null; }
                if (_cutMaskBrush != null) { _cutMaskBrush.Dispose(); _cutMaskBrush = null; }
                if (_emptyFgBrush != null) { _emptyFgBrush.Dispose(); _emptyFgBrush = null; }
                if (_pillActiveBg != null) { _pillActiveBg.Dispose(); _pillActiveBg = null; }
                if (_pillActiveFg != null) { _pillActiveFg.Dispose(); _pillActiveFg = null; }
                if (_pillGuideBg != null) { _pillGuideBg.Dispose(); _pillGuideBg = null; }
                if (_pillGuideFg != null) { _pillGuideFg.Dispose(); _pillGuideFg = null; }
                if (_infoBgBrush != null) { _infoBgBrush.Dispose(); _infoBgBrush = null; }
                if (_infoFgBrush != null) { _infoFgBrush.Dispose(); _infoFgBrush = null; }
                if (_borderPen != null) { _borderPen.Dispose(); _borderPen = null; }
                if (_cropPen != null) { _cropPen.Dispose(); _cropPen = null; }
                if (_guidePen != null) { _guidePen.Dispose(); _guidePen = null; }
                if (_pillFont != null) { _pillFont.Dispose(); _pillFont = null; }
                if (_centerFormat != null) { _centerFormat.Dispose(); _centerFormat = null; }
            }
            base.Dispose(disposing);
        }
    }
}
