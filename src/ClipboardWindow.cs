using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace CapyCursor
{
    // Sunlit Japanese stationery Two-Pane Rich Preview Clipboard History (Alt + V).
    // Inherits DaylightCardForm for native Win11 smooth rounded corners + real DWM drop shadow,
    // 3-layer porcelain paper elevation, spotlight search bar, tactile ceramic filter/action keycaps & keycap footer.
    internal sealed partial class ClipboardWindow : DaylightCardForm
    {
        public event Action<ClipItem> SendItemToAi;
        public event Action<ClipItem> TranslateItem;
        public Func<int> ThemeModeFunc = null;

        readonly ClipboardManager manager;
        readonly RoundInputBox searchBox = new RoundInputBox();
        readonly Panel splitHost = new Panel();
        readonly Dictionary<string, Bitmap> thumbCache = new Dictionary<string, Bitmap>();
        readonly StringFormat sfLeftWrap = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisWord };

        IntPtr previousForeground = IntPtr.Zero;
        List<ClipItem> filtered = new List<ClipItem>();

        int filterCategory; // 0=全部, 1=文字, 2=图片, 3=置顶
        int selectedIndex;
        int hoveredRow = -1;
        int hoveredFilter = -1;
        int hoveredAction = -1; // 0=paste, 1=tr, 2=ai, 3=pin, 4=del
        int hoveredChrome;      // 1=close, 2=clear
        int scrollOffset;
        int rowHeight = 62;

        Font fTitle, fItem, fBody, fSmall, fMicro, fBold;

        Rectangle rClearBtn, rLeftPane, rRightPane, rRecording, rClearExit;
        readonly Rectangle[] rFilterBtns = new Rectangle[4];
        readonly Rectangle[] rActionBtns = new Rectangle[6];
        readonly ClipBatch batch = new ClipBatch();
        bool choosingBatch, trimBatch;
        string merged = "";
        internal PasteStrip Strip { get; private set; }
        internal Action<Form> ProtectStrip;
        internal Func<ClipItem, List<TactileMenuItem>> NoteMenu;
        Rectangle noteRect;

        static string[] FilterLabels { get { return I18n.English ? FilterLabelsEn : FilterLabelsZh; } }
        static readonly string[] FilterLabelsZh = { "全部", "文字", "图片", "置顶" };
        static readonly string[] FilterLabelsEn = { "All", "Text", "Image", "Pinned" };
        static readonly Regex HexColorRx = new Regex(@"^#([0-9A-Fa-f]{6}|[0-9A-Fa-f]{3})$", RegexOptions.Compiled);

        public ClipboardWindow(ClipboardManager clipManager, Icon appIcon)
            : base(null, appIcon)
        {
            manager = clipManager;
            manager.Changed += HistoryChanged;

            searchBox.Borderless = true;
            searchBox.PlaceholderText = I18n.T("搜索剪贴板历史", "Search clipboard history");
            searchBox.InputTextChanged += delegate { scrollOffset = 0; selectedIndex = 0; RefreshList(); };
            searchBox.InputKeyDown += delegate(object s, KeyEventArgs e) { HandleNavKey(e); };
            Controls.Add(searchBox);

            splitHost.BackColor = Color.Transparent;
            Win32Ui.EnableDoubleBuffer(splitHost);
            splitHost.Paint += OnSplitPaint;
            splitHost.MouseMove += OnSplitMouseMove;
            splitHost.MouseLeave += delegate { hoveredRow = -1; hoveredAction = -1; splitHost.Invalidate(); };
            splitHost.MouseDown += OnSplitMouseDown;
            splitHost.MouseDoubleClick += OnSplitDoubleClick;
            splitHost.MouseWheel += OnSplitWheel;
            Controls.Add(splitHost);

            RebuildLayout(DetectDpi());
            ApplyPalette();
        }

        protected override int ResolveThemeMode()
        {
            return ThemeModeFunc != null ? ThemeModeFunc() : 0;
        }

        float DetectDpi()
        {
            Point pt = Cursor.Position;
            float dpi = DesktopPet.DetectDpi(pt);
            Rectangle wa = Screen.FromPoint(pt).WorkingArea;
            float maxFit = Math.Min((wa.Width * 0.88f) / 676f, (wa.Height * 0.86f) / 496f);
            return (float)MathUtil.Clamp(Math.Min(dpi, maxFit), 1.0, 3.0);
        }

        public void RebuildLayout(float scale)
        {
            EnsureCardSize(676, 496, scale, 12);

            fTitle = UiFonts.Medium(16f * uiScale);
            fItem = UiFonts.GetPx(15f * uiScale);
            fBody = UiFonts.Reading(uiScale);
            fBold = UiFonts.ActionText(uiScale);
            fSmall = UiFonts.Caption(uiScale);
            fMicro = UiFonts.Caption(uiScale);
            searchBox.Font = fItem;

            rowHeight = S(62);
            searchBox.PadX = S(2);
            searchBox.SetBounds(S(48), S(11), Width - S(162), S(32));

            int fx = S(18), fw = S(58);
            for (int i = 0; i < 4; i++)
            {
                rFilterBtns[i] = new Rectangle(fx, S(60), fw, S(28));
                fx += fw + S(6);
            }
            rRecording = new Rectangle(S(290), S(60), S(104), S(28));
            rClearExit = new Rectangle(S(400), S(60), S(I18n.English ? 139 : 158), S(28));
            rClearBtn = new Rectangle(Width - S(I18n.English ? 130 : 106), S(60), S(I18n.English ? 114 : 88), S(28));

            int splitTop = S(96);
            int splitH = Height - splitTop - S(38);
            splitHost.SetBounds(1, splitTop, Width - 2, splitH);

            int leftW = S(298);
            rLeftPane = new Rectangle(0, 0, leftW, splitH);
            rRightPane = new Rectangle(leftW, 0, splitHost.Width - leftW, splitH);

            int actY = splitH - S(46), actH = S(34);
            int rx = rRightPane.Left + S(18);
            rActionBtns[0] = new Rectangle(rx, actY, S(66), actH);
            rActionBtns[1] = new Rectangle(rx + S(72), actY, S(48), actH);
            rActionBtns[2] = new Rectangle(rx + S(126), actY, S(64), actH);
            rActionBtns[5] = new Rectangle(rx + S(196), actY, S(56), actH);
            if (I18n.English)
            {
                rActionBtns[0] = new Rectangle(rx, actY, S(54), actH);
                rActionBtns[1] = new Rectangle(rx + S(60), actY, S(74), actH);
                rActionBtns[2] = new Rectangle(rx + S(140), actY, S(56), actH);
                rActionBtns[5] = new Rectangle(rx + S(202), actY, S(52), actH);
            }
            rActionBtns[3] = new Rectangle(rRightPane.Right - S(90), actY, S(34), actH);
            rActionBtns[4] = new Rectangle(rRightPane.Right - S(50), actY, S(34), actH);
        }

        protected override void OnPaletteApplied()
        {
            searchBox.ApplyTheme(false, pal.SurfaceLift, pal.Hairline, pal.Accent, pal.Text, pal.Muted);
            splitHost.Invalidate();
        }

        internal void RememberPasteTarget()
        {
            IntPtr target = Win32Ui.GetForegroundWindowHandle();
            if (target != Handle) previousForeground = target;
        }

        public void ShowAtCursor()
        {
            CloseStrip();
            RememberPasteTarget();
            RebuildLayout(DetectDpi());
            ApplyPalette();
            searchBox.RealText = "";
            filterCategory = 0;
            scrollOffset = 0;
            selectedIndex = 0;
            RefreshList();

            Point cur = Cursor.Position;
            Rectangle wa = Screen.FromPoint(cur).WorkingArea;
            int x = Math.Min(wa.Right - Width - 12, Math.Max(wa.Left + 12, cur.X - Width / 2));
            int y = Math.Min(wa.Bottom - Height - 12, Math.Max(wa.Top + 12, cur.Y - 40));
            Location = new Point(x, y);

            Show();
            Activate();
            searchBox.Inner.Focus();
        }

        public void ReleaseThumbCache()
        {
            foreach (Bitmap b in thumbCache.Values) b.Dispose();
            thumbCache.Clear();
        }

        public override void CloseForQuit()
        {
            ReleaseThumbCache();
            base.CloseForQuit();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) RefreshList();
            else { ReleaseThumbCache(); filtered.Clear(); ResetBatch(); }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Alt | Keys.D1))
            {
                if (!WindowKeys.Repeat(msg)) HandleNavKey(new KeyEventArgs(keyData));
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            HandleNavKey(e);
            base.OnKeyDown(e);
        }

        void HandleNavKey(KeyEventArgs e)
        {
            if (e.Handled || searchBox.IsComposing) return;
            if (e.KeyCode == Keys.Escape)
            {
                Hide();
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Down && filtered.Count > 0)
            {
                selectedIndex = Math.Min(filtered.Count - 1, selectedIndex + 1);
                EnsureSelectedVisible();
                splitHost.Invalidate();
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Up && filtered.Count > 0)
            {
                selectedIndex = Math.Max(0, selectedIndex - 1);
                EnsureSelectedVisible();
                splitHost.Invalidate();
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Enter && selectedIndex >= 0 && selectedIndex < filtered.Count)
            {
                if (choosingBatch) PasteMerged();
                else PasteAndClose(filtered[selectedIndex]);
                e.Handled = e.SuppressKeyPress = true;
            }
            else if ((e.KeyData == (Keys.Control | Keys.P) || e.KeyData == (Keys.Alt | Keys.D1)) && selectedIndex >= 0 && selectedIndex < filtered.Count)
            {
                manager.TogglePin(filtered[selectedIndex].Id);
                e.Handled = e.SuppressKeyPress = true;
            }
        }

        void EnsureSelectedVisible()
        {
            int step = rowHeight + S(4);
            int top = selectedIndex * step;
            int bot = top + rowHeight;
            int viewH = rLeftPane.Height - S(16);
            if (top < scrollOffset) scrollOffset = top;
            else if (bot > scrollOffset + viewH) scrollOffset = bot - viewH;
            if (scrollOffset < 0) scrollOffset = 0;
        }

        void HistoryChanged()
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired) { BeginInvoke((Action)HistoryChanged); return; }
            if (!Visible) { filtered.Clear(); return; }
            if (choosingBatch) { batch.Prune(manager.Items); UpdateMerged(); }
            string selected = selectedIndex >= 0 && selectedIndex < filtered.Count ? filtered[selectedIndex].Id : null;
            if (thumbCache.Count > 0)
            {
                HashSet<string> keep = new HashSet<string>();
                foreach (ClipItem item in manager.Items) if (item.IsImage) keep.Add(item.Id);
                foreach (string id in new List<string>(thumbCache.Keys))
                    if (!keep.Contains(id)) { thumbCache[id].Dispose(); thumbCache.Remove(id); }
            }
            RefreshList();
            int found = filtered.FindIndex(delegate(ClipItem item) { return item.Id == selected; });
            if (found >= 0) selectedIndex = found;
            if (selectedIndex >= 0) EnsureSelectedVisible();
        }

        void RefreshList()
        {
            if (InvokeRequired) { BeginInvoke((Action)RefreshList); return; }
            List<ClipItem> baseList = manager.Search(searchBox.RealText);
            filtered = new List<ClipItem>(baseList.Count);
            for (int i = 0; i < baseList.Count; i++)
            {
                ClipItem it = baseList[i];
                if (filterCategory == 1 && it.IsImage) continue;
                if (filterCategory == 2 && !it.IsImage) continue;
                if (filterCategory == 3 && !it.Pinned) continue;
                filtered.Add(it);
            }
            selectedIndex = filtered.Count == 0 ? -1 : Math.Max(0, Math.Min(filtered.Count - 1, selectedIndex));
            scrollOffset = Math.Min(scrollOffset, Math.Max(0, filtered.Count * (rowHeight + S(4)) + S(16) - rLeftPane.Height));
            splitHost.Invalidate();
            Invalidate();
        }

        static bool TryParseHexColor(string text, out Color col)
        {
            col = Color.Empty;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string s = text.Trim();
            if (!HexColorRx.IsMatch(s)) return false;
            try { col = ColorTranslator.FromHtml(s); return true; }
            catch { return false; }
        }

        static bool IsUrl(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string s = text.Trim();
            return s.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || s.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        }

        static string GetTypeLabel(ClipItem it)
        {
            if (it.IsImage) return I18n.T("图片", "Image");
            Color c;
            if (TryParseHexColor(it.Text, out c)) return I18n.T("色值", "Color");
            return IsUrl(it.Text) ? I18n.T("链接", "Link") : I18n.T("文本", "Text");
        }

        Bitmap GetImageBitmap(ClipItem it)
        {
            Bitmap b;
            if (thumbCache.TryGetValue(it.Id, out b)) return b;
            try
            {
                using (MemoryStream ms = new MemoryStream(it.ImagePngBytes))
                using (Image src = Image.FromStream(ms))
                {
                    double scale = Math.Min(1.0, (720.0 * uiScale) / Math.Max(src.Width, src.Height));
                    Bitmap copy = new Bitmap(Math.Max(1, (int)(src.Width * scale)), Math.Max(1, (int)(src.Height * scale)));
                    using (Graphics g = Graphics.FromImage(copy))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(src, 0, 0, copy.Width, copy.Height);
                    }
                    thumbCache[it.Id] = copy;
                    return copy;
                }
            }
            catch { return null; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            // Luminous porcelain spotlight header band
            using (SolidBrush topBr = new SolidBrush(pal.SurfaceLift))
                g.FillRectangle(topBr, 1, 1, Width - 2, S(51));

            int gx = S(20), gy = S(18), gs = S(16);
            using (Pen mp = new Pen(pal.SubText, Math.Max(1.5f, 1.65f * uiScale)))
            {
                mp.StartCap = LineCap.Round;
                mp.EndCap = LineCap.Round;
                g.DrawEllipse(mp, gx, gy, gs * 0.74f, gs * 0.74f);
                g.DrawLine(mp, gx + gs * 0.62f, gy + gs * 0.62f, gx + gs * 0.96f, gy + gs * 0.96f);
            }

            // Item count pill + ghost close button
            string cntTxt = filtered.Count + I18n.T(" 条", filtered.Count == 1 ? " clip" : " clips");
            int cntW = Math.Max(S(46), (int)Math.Ceiling(g.MeasureString(cntTxt, fMicro).Width) + S(16));
            Rectangle cntRect = new Rectangle(rClose.Left - S(10) - cntW, S(15), cntW, S(22));
            using (GraphicsPath cp = UiPaint.MakeRoundRect(cntRect, S(11)))
            using (SolidBrush cb = new SolidBrush(pal.SurfaceWell))
                g.FillPath(cb, cp);
            using (SolidBrush ctb = new SolidBrush(pal.SubText))
                g.DrawString(cntTxt, fMicro, ctb, cntRect, SfCenter);

            PaintCloseButton(g, hoveredChrome == 1);
            UiPaint.DrawInsetDivider(g, 1, Width - 1, S(52), pal.Hairline);

            // Tactile category filter pills
            for (int i = 0; i < 4; i++)
            {
                bool sel = (filterCategory == i);
                bool hov = (hoveredFilter == i);
                if (sel)
                {
                    UiPaint.FillTactileButton(g, rFilterBtns[i], S(8), pal.Surface, pal.Hairline, false, false, false);
                }
                else if (hov)
                {
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(rFilterBtns[i], S(8)))
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(18, pal.Text)))
                        g.FillPath(br, gp);
                }
                using (SolidBrush tb = new SolidBrush((sel || hov) ? pal.Text : pal.SubText))
                    g.DrawString(FilterLabels[i], sel ? fBold : fSmall, tb, rFilterBtns[i], SfCenter);
            }

            DrawOption(g, rRecording, manager.Recording ? I18n.T("记录中 · 暂停", "Pause history") : I18n.T("已暂停 · 恢复", "Resume"), manager.Recording, hoveredChrome == 3);
            DrawOption(g, rClearExit, manager.ClearOnExit ? I18n.T("退出清理 · 已开启", "Clear on exit · On") : I18n.T("退出清理 · 已关闭", "Clear on exit · Off"), manager.ClearOnExit, hoveredChrome == 4);
            if (hoveredChrome == 2)
            {
                using (GraphicsPath gp = UiPaint.MakeRoundRect(rClearBtn, S(8)))
                using (SolidBrush br = new SolidBrush(Color.FromArgb(18, pal.Text)))
                    g.FillPath(br, gp);
            }
            using (SolidBrush tb = new SolidBrush(hoveredChrome == 2 ? pal.Text : pal.SubText))
                g.DrawString(I18n.T("清空未置顶", "Clear unpinned"), fSmall, tb, rClearBtn, SfCenter);

            UiPaint.DrawInsetDivider(g, 1, Width - 1, S(95), pal.Hairline);

            // Grounded 3-layer stoneware keycap footer
            int footerTop = Height - S(38);
            PaintFooterTray(g, footerTop);
            int fy = Height - S(29), kx = S(18);
            kx = DrawKeycapHint(g, kx, fy, "↑↓", I18n.T("选择", "Select"), fMicro);
            kx = DrawKeycapHint(g, kx + S(14), fy, "↵", I18n.T("粘贴", "Paste"), fMicro);
            kx = DrawKeycapHint(g, kx + S(14), fy, "Alt+1", I18n.T("置顶", "Pinned"), fMicro);
            kx = DrawKeycapHint(g, kx + S(14), fy, "Esc", I18n.T("关闭", "Close"), fMicro);
            using (SolidBrush ink = new SolidBrush(pal.SubText))
                g.DrawString(I18n.T("文本保存在本机，图片仅本次运行", "Text saved locally · Images in memory"), fMicro, ink,
                    new Rectangle(kx + S(14), footerTop, Width - kx - S(28), S(38)), SfCenter);

            PaintOuterHairline(g, pal.Hairline);
        }

        void DrawOption(Graphics g, Rectangle r, string text, bool enabled, bool hover)
        {
            using (GraphicsPath path = UiPaint.MakeRoundRect(r, S(8)))
            using (SolidBrush fill = new SolidBrush(hover ? pal.Surface : enabled ? pal.SurfaceLift : pal.SurfaceWell))
            using (Pen stroke = new Pen(hover ? pal.Accent : pal.Hairline))
            using (SolidBrush ink = new SolidBrush(enabled ? pal.Text : pal.SubText))
            {
                g.FillPath(fill, path);
                g.DrawPath(stroke, path);
                g.DrawString(text, enabled ? fBold : fSmall, ink, r, SfCenter);
            }
        }

        void OnSplitPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;
            g.Clear(pal.WindowBg);

            // Subtle stone-tinted left list pane so elevated #FFFFFF selected card pops with 3-layer depth
            using (SolidBrush leftBg = new SolidBrush(UiPaint.Blend(pal.WindowBg, pal.SidebarBg, 0.34f)))
                g.FillRectangle(leftBg, rLeftPane);

            using (Pen vp = new Pen(Color.FromArgb(165, pal.Hairline), 1.0f))
                g.DrawLine(vp, rLeftPane.Right, 0, rLeftPane.Right, splitHost.Height);

            PaintLeftList(g);
            PaintRightPreview(g);
        }

        void PaintLeftList(Graphics g)
        {
            g.SetClip(rLeftPane);
            if (filtered.Count == 0)
            {
                using (SolidBrush sb = new SolidBrush(pal.Muted))
                    g.DrawString(manager.Items.Count == 0 ? (manager.Recording ? I18n.T("复制文字或图片后会显示在这里", "Copy text or images to see them here.") : I18n.T("已暂停记录，点上方「恢复」可重新开启", "History paused. Select Resume to start again.")) : I18n.T("没有匹配的记录，试试其他关键词或分类", "No matches. Try another term or filter."), fSmall, sb, rLeftPane, SfCenter);
                g.ResetClip();
                return;
            }

            int step = rowHeight + S(4);
            int contentH = filtered.Count * step + S(16);
            bool overflows = contentH > rLeftPane.Height;
            int padX = S(10);
            int rowW = rLeftPane.Width - padX * 2 - (overflows ? S(6) : 0);

            for (int i = 0; i < filtered.Count; i++)
            {
                int y = S(8) + i * step - scrollOffset;
                if (y + rowHeight < 0 || y > rLeftPane.Height) continue;

                ClipItem it = filtered[i];
                Rectangle r = new Rectangle(padX, y, rowW, rowHeight);
                bool sel = (i == selectedIndex);
                bool hov = (i == hoveredRow) && !sel;

                if (sel)
                {
                    UiPaint.FillSoftSurface(g, r, S(10), pal.Surface, pal.Hairline, pal.Accent, false, false);
                    float barW = Math.Max(3f, 3.2f * uiScale);
                    using (GraphicsPath bp = UiPaint.MakeRoundRect(new RectangleF(r.Left + S(5), r.Top + S(14), barW, r.Height - S(28)), S(2)))
                    using (SolidBrush ab = new SolidBrush(pal.Accent))
                        g.FillPath(ab, bp);
                }
                else if (hov)
                {
                    using (GraphicsPath hp = UiPaint.MakeRoundRect(r, S(10)))
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(145, pal.SurfaceLift)))
                        g.FillPath(hb, hp);
                }

                int icoSz = S(28);
                int ix = r.Left + S(14);
                int iy = r.Top + (r.Height - icoSz) / 2;
                if (choosingBatch && !it.IsImage)
                {
                    int pos = batch.Position(it.Id);
                    using (SolidBrush dot = new SolidBrush(pos == 0 ? pal.SurfaceWell : pal.PrimaryFill))
                    using (SolidBrush num = new SolidBrush(pos == 0 ? pal.SubText : pal.PrimaryText))
                    {
                        g.FillEllipse(dot, ix, iy, icoSz, icoSz);
                        g.DrawString(pos == 0 ? "＋" : pos.ToString(), fSmall, num, new Rectangle(ix, iy, icoSz, icoSz), SfCenter);
                    }
                }
                else DrawItemTypeIcon(g, it, ix, iy, icoSz);

                int tx = ix + icoSz + S(10);
                int tw = Math.Max(S(32), r.Right - tx - S(10));
                using (SolidBrush tb = new SolidBrush(sel ? pal.Text : pal.SubText))
                    g.DrawString(it.PreviewTitle(), sel ? UiFonts.RowTitle(uiScale) : fItem, tb, new RectangleF(tx, r.Top + S(9), tw, S(23)), SfLeft);

                string meta = (it.Pinned ? I18n.T("★ 置顶 · ", "★ Pinned · ") : "") + GetTypeLabel(it) + " · " + it.Time.ToString("HH:mm");
                using (SolidBrush sb = new SolidBrush(it.Pinned ? pal.Accent : pal.Muted))
                    g.DrawString(meta, fMicro, sb, new RectangleF(tx, r.Top + S(35), tw, S(19)), SfLeft);
            }

            if (overflows)
            {
                int trackPad = S(6);
                float usableH = Math.Max(16f, rLeftPane.Height - trackPad * 2f);
                float thumbH = Math.Max(S(28), usableH * ((float)rLeftPane.Height / contentH));
                float maxOff = Math.Max(1f, contentH - rLeftPane.Height);
                float thumbY = trackPad + (usableH - thumbH) * Math.Min(1f, scrollOffset / maxOff);
                float pillW = Math.Max(4f, 4.5f * uiScale);
                RectangleF thumbR = new RectangleF(rLeftPane.Right - pillW - S(5), thumbY, pillW, thumbH);
                UiPaint.DrawTactileScrollBar(g, new Rectangle(rLeftPane.Right - S(12), 0, S(12), rLeftPane.Height), thumbR, pal, uiScale, false, false, 0f);
            }

            g.ResetClip();
        }

        void PaintRightPreview(Graphics g)
        {
            g.SetClip(rRightPane);
            if (choosingBatch)
            {
                Rectangle box = new Rectangle(rRightPane.Left + S(18), S(14), rRightPane.Width - S(36), rRightPane.Height - S(108));
                UiPaint.FillSoftSurface(g, box, S(12), pal.Surface, pal.Hairline, pal.Accent, false, false);
                DrawBatch(g, box);
                return;
            }
            if (selectedIndex < 0 || selectedIndex >= filtered.Count)
            {
                using (SolidBrush sb = new SolidBrush(pal.Muted))
                    g.DrawString(!manager.Recording ? I18n.T("记录已暂停，新的复制内容不会保存", "History is paused. New clips are not saved.") :
                        manager.Items.Count == 0 ? I18n.T("复制文字或图片后，在这里预览", "Copy text or images to preview them here.") : I18n.T("选择左侧记录后，在这里预览", "Choose a clip on the left to preview it."),
                        fSmall, sb, rRightPane, SfCenter);
                g.ResetClip();
                return;
            }

            ClipItem cur = filtered[selectedIndex];
            int px = rRightPane.Left + S(18);
            int pw = rRightPane.Width - S(36);
            Rectangle prevBox = new Rectangle(px, S(14), pw, rRightPane.Height - S(108));
            UiPaint.FillSoftSurface(g, prevBox, S(12), pal.Surface, pal.Hairline, pal.Accent, false, false);

            Color swatchCol;
            if (cur.IsImage)
            {
                Bitmap img = GetImageBitmap(cur);
                if (img != null)
                {
                    int pad = S(14);
                    double sc = Math.Min((double)(prevBox.Width - pad * 2) / Math.Max(1, img.Width),
                                         (double)(prevBox.Height - pad * 2) / Math.Max(1, img.Height));
                    int dw = Math.Max(1, (int)(img.Width * sc));
                    int dh = Math.Max(1, (int)(img.Height * sc));
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(img, new Rectangle(prevBox.Left + (prevBox.Width - dw) / 2, prevBox.Top + (prevBox.Height - dh) / 2, dw, dh));
                }
            }
            else if (TryParseHexColor(cur.Text, out swatchCol))
            {
                Rectangle swR = new Rectangle(prevBox.Left + S(16), prevBox.Top + S(16), prevBox.Width - S(32), S(104));
                using (GraphicsPath swp = UiPaint.MakeRoundRect(swR, S(8)))
                {
                    using (SolidBrush sb = new SolidBrush(swatchCol)) g.FillPath(sb, swp);
                    using (Pen sp = new Pen(Color.FromArgb(145, pal.Hairline), 1.0f)) g.DrawPath(sp, swp);
                }
                using (SolidBrush tb = new SolidBrush(pal.Text))
                    g.DrawString(cur.Text.Trim().ToUpperInvariant(), fTitle, tb, new RectangleF(prevBox.Left + S(16), swR.Bottom + S(14), prevBox.Width - S(32), S(24)), SfLeft);
                using (SolidBrush sb = new SolidBrush(pal.SubText))
                    g.DrawString(string.Format("RGB ({0}, {1}, {2})", swatchCol.R, swatchCol.G, swatchCol.B), fSmall, sb,
                        new RectangleF(prevBox.Left + S(16), swR.Bottom + S(40), prevBox.Width - S(32), S(20)), SfLeft);
            }
            else
            {
                Rectangle txtR = new Rectangle(prevBox.Left + S(20), prevBox.Top + S(18), prevBox.Width - S(40), prevBox.Height - S(36));
                GraphicsState st = g.Save();
                g.SetClip(txtR, CombineMode.Intersect);
                using (SolidBrush tb = new SolidBrush(pal.Text))
                    g.DrawString(cur.Text ?? "", fBody, tb, txtR, sfLeftWrap);
                g.Restore(st);
            }

            string sizeInfo;
            if (cur.IsImage)
            {
                sizeInfo = string.Format(I18n.T("{0} × {1} 像素 · 仅本次运行", "{0} × {1} px · This session"), cur.ImageWidth, cur.ImageHeight);
            }
            else
            {
                sizeInfo = I18n.English ? I18n.Characters((cur.Text ?? "").Length) : (cur.Text ?? "").Length + " 个字符";
            }
            string metaLine = string.Format("{0}  ·  {1}  ·  {2}", GetTypeLabel(cur), sizeInfo, cur.Time.ToString("HH:mm:ss"));
            noteRect = NoteMenu == null ? Rectangle.Empty : new Rectangle(px + pw - S(79), prevBox.Bottom + S(3), S(79), S(27));
            using (SolidBrush mb = new SolidBrush(pal.Muted))
                g.DrawString(metaLine, fMicro, mb, new RectangleF(px + S(2), prevBox.Bottom + S(8), pw - noteRect.Width, S(18)), SfLeft);
            if (!noteRect.IsEmpty)
                using (SolidBrush ink = new SolidBrush(hoveredAction == 6 ? pal.Accent : pal.Text))
                    g.DrawString(I18n.T("随手记 ▾", "Notes ▾"), fSmall, ink, noteRect, SfCenter);

            DrawPreviewBtn(g, rActionBtns[0], I18n.T("粘贴", "Paste"), true, hoveredAction == 0, false);
            DrawPreviewBtn(g, rActionBtns[1], I18n.T("翻译", "Translate"), false, hoveredAction == 1, false);
            DrawPreviewBtn(g, rActionBtns[2], I18n.T("问助手", "Ask AI"), false, hoveredAction == 2, false);
            DrawPreviewBtn(g, rActionBtns[5], I18n.T("多选", "Select"), false, hoveredAction == 5, false);
            DrawPreviewBtn(g, rActionBtns[3], cur.Pinned ? "★" : "☆", false, hoveredAction == 3, cur.Pinned);
            DrawPreviewBtn(g, rActionBtns[4], "×", false, hoveredAction == 4, false);
            g.ResetClip();
        }

        void DrawItemTypeIcon(Graphics g, ClipItem it, int x, int y, int sz)
        {
            if (it.IsImage)
            {
                Bitmap th = GetImageBitmap(it);
                using (GraphicsPath gp = UiPaint.MakeRoundRect(new RectangleF(x, y, sz, sz), S(6)))
                {
                    GraphicsState saved = g.Save();
                    g.SetClip(gp, CombineMode.Intersect);
                    if (th != null) g.DrawImage(th, new Rectangle(x, y, sz, sz));
                    g.Restore(saved);
                    using (Pen p = new Pen(Color.FromArgb(135, pal.Hairline), 0.9f)) g.DrawPath(p, gp);
                }
                return;
            }

            Color sw;
            if (TryParseHexColor(it.Text, out sw))
            {
                int m = S(3);
                using (SolidBrush sb = new SolidBrush(sw)) g.FillEllipse(sb, x + m, y + m, sz - m * 2, sz - m * 2);
                using (Pen p = new Pen(Color.FromArgb(145, pal.Hairline), 1.0f)) g.DrawEllipse(p, x + m, y + m, sz - m * 2, sz - m * 2);
                return;
            }

            using (GraphicsPath bg = UiPaint.MakeRoundRect(new RectangleF(x, y, sz, sz), S(7)))
            using (SolidBrush br = new SolidBrush(pal.SurfaceWell))
                g.FillPath(br, bg);

            using (Pen p = new Pen(pal.SubText, Math.Max(1.3f, 1.4f * uiScale)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                if (IsUrl(it.Text))
                {
                    g.DrawEllipse(p, x + sz * 0.24f, y + sz * 0.24f, sz * 0.52f, sz * 0.52f);
                    g.DrawLine(p, x + sz * 0.24f, y + sz * 0.50f, x + sz * 0.76f, y + sz * 0.50f);
                }
                else
                {
                    g.DrawLine(p, x + sz * 0.25f, y + sz * 0.34f, x + sz * 0.75f, y + sz * 0.34f);
                    g.DrawLine(p, x + sz * 0.25f, y + sz * 0.52f, x + sz * 0.75f, y + sz * 0.52f);
                    g.DrawLine(p, x + sz * 0.25f, y + sz * 0.70f, x + sz * 0.58f, y + sz * 0.70f);
                }
            }
        }

        void DrawPreviewBtn(Graphics g, Rectangle r, string text, bool primary, bool hov, bool accentOn)
        {
            Rectangle keycapR = new Rectangle(r.X, r.Y, r.Width, Math.Max(12, r.Height - 2));
            if (primary)
            {
                UiPaint.FillTactileButton(g, keycapR, S(8), pal.PrimaryFill, Color.Transparent, true, hov, false);
                using (SolidBrush tb = new SolidBrush(pal.PrimaryText))
                    g.DrawString(text, fBold, tb, keycapR, SfCenter);
                return;
            }
            Color fill = accentOn ? pal.AccentSoft : pal.Surface;
            Color bdr = accentOn ? pal.Accent : pal.Hairline;
            UiPaint.FillTactileButton(g, keycapR, S(8), fill, bdr, false, hov, false);
            using (SolidBrush tb = new SolidBrush(accentOn ? pal.Accent : (hov ? pal.Text : pal.SubText)))
                g.DrawString(text, fSmall, tb, keycapR, SfCenter);
        }

        int HitLeftRow(Point pt)
        {
            if (!rLeftPane.Contains(pt)) return -1;
            int step = rowHeight + S(4);
            int idx = (pt.Y - S(8) + scrollOffset) / step;
            if (idx < 0 || idx >= filtered.Count) return -1;
            int y = S(8) + idx * step - scrollOffset;
            return (pt.Y >= y && pt.Y <= y + rowHeight) ? idx : -1;
        }

        void OnSplitMouseMove(object sender, MouseEventArgs e)
        {
            int hr = HitLeftRow(e.Location);
            int ha = -1;
            if (choosingBatch || (selectedIndex >= 0 && selectedIndex < filtered.Count))
            {
                if (choosingBatch) ha = HitBatch(e.Location);
                else if (noteRect.Contains(e.Location)) ha = 6;
                else for (int i = 0; i < rActionBtns.Length; i++) if (rActionBtns[i].Contains(e.Location)) { ha = i; break; }
            }
            if (hr != hoveredRow || ha != hoveredAction)
            {
                hoveredRow = hr;
                hoveredAction = ha;
                splitHost.Cursor = (hr >= 0 || ha >= 0) ? Cursors.Hand : Cursors.Default;
                splitHost.Invalidate();
            }
        }

        void OnSplitMouseDown(object sender, MouseEventArgs e)
        {
            int hr = HitLeftRow(e.Location);
            if (!choosingBatch && NoteMenu != null && (e.Button == MouseButtons.Right ||
                (e.Button == MouseButtons.Left && noteRect.Contains(e.Location))))
            {
                if (hr >= 0) { selectedIndex = hr; splitHost.Invalidate(); }
                if (selectedIndex >= 0 && selectedIndex < filtered.Count)
                    TactilePopupMenu.ShowAt(this, splitHost.PointToScreen(e.Location), NoteMenu(filtered[selectedIndex]), pal, uiScale, S(209));
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            if (hr >= 0)
            {
                selectedIndex = hr;
                if (choosingBatch && e.Clicks == 1) { batch.Toggle(filtered[hr]); UpdateMerged(); }
                splitHost.Invalidate();
                return;
            }
            if (choosingBatch) { ApplyBatch(HitBatch(e.Location)); return; }
            if (selectedIndex < 0 || selectedIndex >= filtered.Count) return;

            ClipItem cur = filtered[selectedIndex];
            if (rActionBtns[0].Contains(e.Location)) PasteAndClose(cur);
            else if (rActionBtns[1].Contains(e.Location)) { Hide(); if (TranslateItem != null) TranslateItem(cur); }
            else if (rActionBtns[2].Contains(e.Location)) { Hide(); if (SendItemToAi != null) SendItemToAi(cur); }
            else if (rActionBtns[3].Contains(e.Location)) manager.TogglePin(cur.Id);
            else if (rActionBtns[4].Contains(e.Location)) manager.Remove(cur.Id);
            else if (rActionBtns[5].Contains(e.Location))
            {
                choosingBatch = true;
                batch.Toggle(cur);
                UpdateMerged();
                splitHost.Invalidate();
            }
        }

        void OnSplitDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || choosingBatch) return;
            int hr = HitLeftRow(e.Location);
            if (hr >= 0 && hr < filtered.Count) PasteAndClose(filtered[hr]);
        }

        void OnSplitWheel(object sender, MouseEventArgs e)
        {
            int step = rowHeight + S(4);
            int maxScroll = Math.Max(0, filtered.Count * step + S(16) - rLeftPane.Height);
            if (maxScroll > 0)
            {
                scrollOffset = (int)MathUtil.Clamp(scrollOffset - (e.Delta / 120) * S(48), 0, maxScroll);
                splitHost.Invalidate();
            }
        }

        internal void CloseStrip()
        {
            if (Strip != null && !Strip.IsDisposed) Strip.Dispose();
            Strip = null;
        }

        void ResetBatch()
        {
            batch.Clear(); merged = ""; choosingBatch = trimBatch = false;
        }

        void UpdateMerged()
        {
            merged = trimBatch ? ClipBatch.TrimGaps(batch.Combined) : batch.Combined;
        }

        Rectangle BatchAction(int index)
        {
            int start = rActionBtns[0].Left;
            int left = index == 0 ? 0 : index == 1 ? 94 : index == 2 ? 170 : 270;
            int width = index == 0 || index == 2 ? 88 : index == 1 ? 70 : 62;
            return new Rectangle(start + S(left), rActionBtns[0].Top, S(width), rActionBtns[0].Height);
        }

        int HitBatch(Point where)
        {
            for (int i = 0; i < 4; i++) if (BatchAction(i).Contains(where)) return i;
            return -1;
        }

        void DrawBatch(Graphics g, Rectangle box)
        {
            Rectangle text = Rectangle.Inflate(box, -S(18), -S(16));
            GraphicsState state = g.Save();
            g.SetClip(text, CombineMode.Intersect);
            using (SolidBrush ink = new SolidBrush(pal.Text))
                g.DrawString(merged.Length == 0 ? I18n.T("依次点选左边的文字，按编号合并。", "Select text clips in the order you want.") : merged, fBody, ink, text, sfLeftWrap);
            g.Restore(state);
            using (SolidBrush ink = new SolidBrush(pal.SubText))
                g.DrawString(I18n.T("已选 ", "Selected · ") + batch.Count + I18n.T(" 条文字  ·  按点选顺序", " clips in order") + (trimBatch ? I18n.T("  ·  已去空行", "  ·  Trimmed") : ""), fMicro,
                    ink, new Rectangle(box.Left, box.Bottom + S(4), box.Width, S(24)), SfLeft);
            g.ResetClip();
            string[] labels = { I18n.T("合并粘贴", "Merge"), I18n.T("去空行", "Trim lines"), I18n.T("逐条粘贴", "One by one"), I18n.T("退出", "Exit") };
            for (int i = 0; i < 4; i++) DrawPreviewBtn(g, BatchAction(i), labels[i], i == 0 && merged.Length > 0,
                hoveredAction == i, i == 1 && trimBatch);
        }

        void PasteMerged()
        {
            if (merged.Length > 0) PasteAndClose(new ClipItem { Text = merged });
        }

        void ApplyBatch(int action)
        {
            if (action == 0) { PasteMerged(); return; }
            if (action == 1) { trimBatch = !trimBatch; UpdateMerged(); }
            if (action == 3) ResetBatch();
            if (action == 2 && batch.Count > 0)
            {
                if (previousForeground == IntPtr.Zero || previousForeground == Handle)
                { TactileDialog.ShowInfo(this, pal, uiScale, I18n.T("逐条粘贴", "One by one"), I18n.T("请先在要填写的窗口里打开剪贴板。", "Open the clipboard from your target window first.")); return; }
                string[] text = batch.Texts;
                if (trimBatch)
                    text = Array.FindAll(Array.ConvertAll(text, ClipBatch.TrimGaps), delegate(string s) { return s.Length > 0; });
                if (text.Length == 0) return;
                CloseStrip();
                Strip = new PasteStrip(manager, text, previousForeground, pal, uiScale);
                Strip.FormClosed += delegate { Strip = null; };
                if (ProtectStrip != null) { IntPtr handle = Strip.Handle; ProtectStrip(Strip); }
                Hide();
                Win32Ui.TrySetForegroundWindow(previousForeground);
                Strip.Show();
                return;
            }
            splitHost.Invalidate();
        }

        void PasteAndClose(ClipItem item)
        {
            if (manager.PutOnSystemClipboard(item)) manager.PasteTo(previousForeground, this);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (rClose.Contains(e.Location)) { Hide(); return; }
            if (rRecording.Contains(e.Location) || rClearExit.Contains(e.Location))
            {
                manager.ChangeRecording(manager.Recording ^ rRecording.Contains(e.Location), manager.ClearOnExit ^ rClearExit.Contains(e.Location));
                Invalidate();
                return;
            }
            if (rClearBtn.Contains(e.Location))
            {
                int count = 0;
                foreach (ClipItem item in manager.Items) if (!item.Pinned) count++;
                if (TactileDialog.ShowConfirm(this, pal, uiScale, I18n.T("清空未置顶记录", "Clear unpinned clips"),
                    (count == 0 ? I18n.T("当前没有未置顶记录。仍要同步清理旧备份吗？", "No unpinned clips. Clear older backups too?") : I18n.T("将从所有分类和本地备份中移除 ", "All categories and local backups will lose ") + count + I18n.T(" 条未置顶记录。", " unpinned clips.")) +
                    I18n.T("系统剪贴板和置顶记录会保留。此操作无法撤销。", "Pinned clips and the system clipboard will stay. This cannot be undone."),
                    I18n.T("确认清空", "Clear clips"), I18n.T("保留记录", "Keep"), true)) manager.ClearUnpinned();
                return;
            }
            for (int i = 0; i < 4; i++)
            {
                if (rFilterBtns[i].Contains(e.Location))
                {
                    filterCategory = i;
                    scrollOffset = 0;
                    selectedIndex = 0;
                    RefreshList();
                    return;
                }
            }
            if (e.Y < S(52)) BeginHeaderDrag(e.Location);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (StepHeaderDrag(e.Location)) return;
            int hc = rClose.Contains(e.Location) ? 1 : (rClearBtn.Contains(e.Location) ? 2 : 0);
            if (rRecording.Contains(e.Location)) hc = 3;
            if (rClearExit.Contains(e.Location)) hc = 4;
            int hf = -1;
            for (int i = 0; i < 4; i++) if (rFilterBtns[i].Contains(e.Location)) { hf = i; break; }
            if (hc != hoveredChrome || hf != hoveredFilter)
            {
                hoveredChrome = hc;
                hoveredFilter = hf;
                hoverClose = (hc == 1);
                Cursor = (hc > 0 || hf >= 0) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                manager.Changed -= HistoryChanged;
                CloseStrip();
                ReleaseThumbCache();
                sfLeftWrap.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
