using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CapyCursor
{
    // 工作台和桌宠菜单共用同一份动作目录。
    internal sealed class PetActionItem
    {
        public readonly string Key;
        public readonly string NameZh;
        public readonly string NameEn;
        public readonly string HintZh;
        public readonly string HintEn;
        public readonly int IconId;
        public readonly bool IsNew;

        public PetActionItem(string key, string nameZh, string nameEn, string hintZh, string hintEn, int iconId, bool isNew)
        {
            Key = key;
            NameZh = nameZh;
            NameEn = nameEn;
            HintZh = hintZh;
            HintEn = hintEn;
            IconId = iconId;
            IsNew = isNew;
        }

        public string GetName(int lang) { return lang == 1 ? NameEn : NameZh; }
        public string GetHint(int lang) { return lang == 1 ? HintEn : HintZh; }
    }

    internal static class PetActionCatalog
    {
        public static readonly PetActionItem[] All =
        {
            new PetActionItem("eager",     "眼巴巴",     "Puppy eyes",    "拖动时抬爪看你",   "Eyes follow you",       19, true),
            new PetActionItem("stretch",   "伸懒腰",     "Stretch",          "伸爪打个哈欠", "Yawn & stretch",   12, true),
            new PetActionItem("dance",     "摇摆舞",     "Dance",      "扭扭屁股抖抖耳", "Sway and hop",  13, true),
            new PetActionItem("headTilt",  "歪头杀",     "Head tilt",        "歪头看着你", "Curious head tilt",    14, true),
            new PetActionItem("bellyRoll", "翻肚撒娇",   "Belly roll",       "躺下蹬蹬腿", "Tiny paw kicks",   15, true),
            new PetActionItem("snack",     "偷吃点心",   "Snack",      "捧起点心啃两口", "Sneak a bite",  16, true),
            new PetActionItem("waveHello", "挥爪招手",   "Wave",       "抬爪打招呼",   "Wave hello",    17, true),
            new PetActionItem("nodOff",    "钓鱼打盹",   "Sleepy nod",       "点个头又惊醒", "Nod off",   18, true),

            // 12 classic actions
            new PetActionItem("walk",      "摇摆散步",   "Waddle", "追鼠标迈小短腿",   "Follows cursor",        0, false),
            new PetActionItem("pounce",    "助跑小跳",   "Hop",       "冲刺蓄力向前扑",   "Chubby hop",            1, false),
            new PetActionItem("swats3",    "短爪三连拍", "Triple pat",  "单击鼠标连环拍",   "Left click",            2, false),
            new PetActionItem("melon",     "抱西瓜啃",   "Melon hug",   "拖到身旁停一会",   "Drag near & hold",             3, false),
            new PetActionItem("roll",      "团子前滚翻", "Roll",       "滚轮触发圆滚翻",   "Scroll wheel",          4, false),
            new PetActionItem("pet",       "摸头冒热气", "Head pat",      "轻蹭小脑袋享受",   "Pet head",              5, false),
            new PetActionItem("juggle",    "头饰抛接",   "Hat toss",      "头顶稳稳接住",     "Balance flip",          6, false),
            new PetActionItem("spin",      "转圈飘爱心", "Spin",       "待办完成撒爱心",   "Task done!",            8, false),
            new PetActionItem("startle",   "受惊弹头饰", "Startle",    "头饰吓得跳起来", "Startle pop",           7, false),
            new PetActionItem("dizzy",     "转晕露肉垫", "Dizzy",   "绕圈转晕晃悠悠",   "Circle fast",           9, false),
            new PetActionItem("squeak",    "仰头咕噜叫", "Squeak",      "右键轻戳咕噜叫",   "Right click",          10, false),
            new PetActionItem("sleep",     "团子打盹",   "Nap & wake",  "闲置缩团呼呼睡",   "Idle nap",             11, false)
        };

        // 动作目录是固定的，绘制、悬停和点选共用同一份只读顺序。
        static readonly IList<PetActionItem> AllActions = Array.AsReadOnly(All);
        static readonly IList<PetActionItem> NewActions = Array.AsReadOnly(Array.FindAll(All, item => item.IsNew));
        static readonly IList<PetActionItem> ClassicActions = Array.AsReadOnly(Array.FindAll(All, item => !item.IsNew));
        static readonly int NewCount = NewActions.Count;
        static readonly string[] LabelsZh = { "全部 " + All.Length, "新动作 " + NewCount, "经典 " + (All.Length - NewCount) };
        static readonly string[] LabelsEn = { "All " + All.Length, "New " + NewCount, "Classic " + (All.Length - NewCount) };
        internal static string[] FilterLabels(int lang) { return lang == 1 ? LabelsEn : LabelsZh; }

        public static IList<PetActionItem> Filter(int mode)
        {
            return mode == 1 ? NewActions : mode == 2 ? ClassicActions : AllActions;
        }

        public static int IndexOf(IList<PetActionItem> items, string key)
        {
            for (int i = 0; i < items.Count; i++)
                if (items[i].Key == key) return i;
            return -1;
        }

        public static PetActionItem PickRandom(Random rng, string excludeKey)
        {
            return PickFrom(All, rng, excludeKey);
        }

        public static PetActionItem PickFrom(IList<PetActionItem> items, Random rng, string excludeKey)
        {
            if (items == null || items.Count == 0) return null;
            if (items.Count == 1) return items[0];
            int skip = IndexOf(items, excludeKey);
            int index = (rng ?? new Random()).Next(items.Count - (skip >= 0 ? 1 : 0));
            if (skip >= 0 && index >= skip) index++;
            return items[index];
        }
    }

    // Reborn 5-Tab Daylight Stationery Studio (Apple x WeChat Desktop x MUJI craft).
    // 0=对话与班子, 4=好友互联 (A2A Hub), 1=萌宠市场, 2=桌宠装扮, 3=偏好设置.
    internal sealed partial class StudioWindow : FramedToolWindow
    {
        const int BaseWidth = 1120;
        const int BaseHeight = 724;
        const int LeftRailWidth = 276;
        const int OfficialRowBaseH = 76;
        int officialRowHeight, petCardHeight, actionCardHeight;
        int TodoRowHeight { get { return Math.Max(1, (rTodoListCard.Height - S(8)) / 3); } }

        // 让可用高度恰好容纳完整的行，绘制、滚轮和点击共用同一份尺寸。
        int FitRows(ref int height, int ideal, int minimum)
        {
            int rows = Math.Max(1, Math.Min(height / Math.Max(1, minimum),
                (int)Math.Round((double)height / Math.Max(1, ideal))));
            int pitch = Math.Max(1, height / rows);
            height = rows * pitch;
            return pitch;
        }
        const int PetChoiceHeight = 100;
        const int OfficialHireBtnW = 78;
        const int OfficialHireBtnH = 32;
        const int WM_NCHITTEST = 0x0084;
        const int HTCLIENT = 1, HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;
        static readonly int[] NavVisualOrder = { 0, 4, 1, 2, 3 };

        [StructLayout(LayoutKind.Sequential)]
        struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        public event Action SettingsChanged;
        internal event Action StealthCaptureChanged;
        public event Action RequestCustomCursor;
        public event Action RequestTogglePause;
        public event Action RequestExit;
        public event Action<string> RequestOpenPetChat;
        public event Action<string> RequestQuickChat;
        public event Action RequestClipboard;
        public event Action RequestCreateLeader;
        public event Action RequestOpenWorkbench;
        internal event Action<string> RequestTaskApproval;
        public event Action<string> RequestPlayDemoAction;
        public event Action<string, Point> RequestDeployLeaderToEdge;
        public event Action RequestDockMainPet;

        internal Point DispatchOrigin()
        {
            if (activeTab == 0)
                return PointToScreen(new Point(rChatHeader.Left + S(22) + S(40) / 2, rChatHeader.Top + rChatHeader.Height / 2));
            if (activeTab == 3 && prefsViewport.Visible)
            {
                Point origin = prefsCanvas.PointToScreen(new Point(rFollowModeBtns[2].Left + rFollowModeBtns[2].Width / 2,
                    rFollowModeTrack.Top + rFollowModeTrack.Height / 2));
                if (prefsViewport.ClientRectangle.Contains(prefsViewport.PointToClient(origin))) return origin;
            }
            return PointToScreen(new Point(rSidebar.Width / 2, Math.Min(Height / 2, S(90))));
        }
        public event Action<string> RequestHideLeaderFromEdge;
        public event Action<string> RequestPromoteLeaderToMain;
        public event Action<string> RequestExportPetEgg;
        public event Action<string> RequestAdoptPetEggFile;
        public event Action<string> RequestLaunchExpertPack;
        public event Action<string, string> RequestHireOfficial;
        public event Action<string, string, int> LeaderTeamImported;
        public event Action<string> RequestOpenWorkTrace;
        public event Action<string> RequestClearPeerAlert;

        sealed class ExpertPackDef
        {
            public string PackId, PetId, Name, Desc, VoiceSample;
        }

        enum MdBlockKind
        {
            Paragraph = 0,
            Heading1 = 1,
            Heading2 = 2,
            Heading3 = 3,
            BulletItem = 4,
            OrderedItem = 5,
            CodeBlock = 6,
            Blank = 7
        }

        enum MdSpanKind
        {
            Plain = 0,
            Bold = 1,
            InlineCode = 2,
            Link = 3
        }

        sealed class MdSpan
        {
            public MdSpanKind Kind;
            public string Text = "";
            public string Url = "";
        }

        sealed class MdWrappedRun
        {
            public MdSpanKind Kind;
            public string Text = "";
            public string Url = "";
            public float X, Y, W, H;
        }

        sealed class MdBlockLayout
        {
            public MdBlockKind Kind;
            public string Prefix = "";
            public string FastPlainText = "";
            public int Top, Height, Width;
            public int PrefixColW;
            public int SourceLines = 1;
            public string TailText;
            public int TailStart;
            public List<MdWrappedRun> Runs;
            public List<string> CodeLines;
        }

        sealed class MdLinkHit
        {
            public Rectangle Rect;
            public string Url = "";
        }

        sealed class A2AHitRegion
        {
            public Rectangle Rect;
            public string Action = "";
            public string Arg1 = "";
            public string Arg2 = "";
            public int HoverId;
        }

        sealed class ChatBubbleLayout
        {
            public AssistantMessageView Msg;
            public int Top;
            public int Height;
            public string DateDividerText = "";
            public Rectangle DateDividerRect;
            public Rectangle BubbleRect;
            public Rectangle TextRect;
            public Rectangle StatusRect;
            public Rectangle ErrorRetryRect;
            public Rectangle ErrorCheckModelRect;
            public Rectangle TeamCardRect;
            public Rectangle TeamAcceptRect;
            public Rectangle TeamDeclineRect;
            public string TeamCardBadge = "";
            public string TeamCardTitle = "";
            public string TeamCardSub = "";
            public Rectangle SpeakBtnRect;
            public Rectangle CopyBtnRect;
            public Rectangle TimeRect;
            public readonly List<MdBlockLayout> MdBlocks = new List<MdBlockLayout>();
            public readonly List<MdLinkHit> LinkHits = new List<MdLinkHit>();
            public readonly List<Rectangle> ArtifactRects = new List<Rectangle>();
            public readonly List<string> ArtifactLabels = new List<string>();
            public readonly List<string> ArtifactTargets = new List<string>();

            // Cached layout inputs for O(1) incremental reuse during streaming
            public string CachedMsgId = "";
            public string CachedRole = "";
            public string CachedText = "";
            public string CachedStatus = "";
            public bool CachedHasWarning;
            public string CachedActiveToolTitle = "";
            public string CachedErrorText = "";
            public string CachedCreatedAt = "";
            public string DateKey = "";
            public string ShortTime = "";
            public string CachedDateDivider = "";
            public string CachedTeamKey = "";
            public int CachedArtifactCount;
            public string CachedArtifactsKey = "";
            public int CachedMaxW;
            public int CachedViewportW;
            public float CachedFontPx;
            public float CachedUiScale;

            public bool SameMetrics(int maxBubW, int viewportW, float fontPx, float scale)
            {
                return CachedMaxW == maxBubW && CachedViewportW == viewportW
                    && Math.Abs(CachedFontPx - fontPx) < 0.01f && Math.Abs(CachedUiScale - scale) < 0.002f;
            }

            public bool MatchesInputs(AssistantMessageView m, int maxBubW, int viewportW, float fontPx, float scale, string artifactsKey, string dateDivider, string teamKey)
            {
                if (m == null) return false;
                return string.Equals(CachedMsgId, m.Id ?? "", StringComparison.Ordinal)
                    && string.Equals(CachedRole, m.Role ?? "", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(CachedText, m.Text ?? "", StringComparison.Ordinal)
                    && string.Equals(CachedStatus, m.Status ?? "", StringComparison.Ordinal)
                    && CachedHasWarning == m.HasWarning
                    && string.Equals(CachedActiveToolTitle, m.ActiveToolTitle ?? "", StringComparison.Ordinal)
                    && string.Equals(CachedErrorText, m.ErrorText ?? "", StringComparison.Ordinal)
                    && string.Equals(CachedCreatedAt, m.CreatedAt ?? "", StringComparison.Ordinal)
                    && string.Equals(CachedDateDivider, dateDivider ?? "", StringComparison.Ordinal)
                    && string.Equals(CachedTeamKey, teamKey ?? "", StringComparison.Ordinal)
                    && CachedArtifactCount == Math.Max(m.ArtifactTitles.Count, m.ArtifactPaths.Count)
                    && string.Equals(CachedArtifactsKey, artifactsKey, StringComparison.Ordinal)
                    && SameMetrics(maxBubW, viewportW, fontPx, scale);
            }

            public void ShiftTopTo(int newTop)
            {
                int dy = newTop - Top;
                if (dy == 0) return;
                Top = newTop;
                if (!DateDividerRect.IsEmpty) DateDividerRect = OffsetY(DateDividerRect, dy);
                BubbleRect = OffsetY(BubbleRect, dy);
                if (!TextRect.IsEmpty) TextRect = OffsetY(TextRect, dy);
                if (!StatusRect.IsEmpty) StatusRect = OffsetY(StatusRect, dy);
                if (!ErrorRetryRect.IsEmpty) ErrorRetryRect = OffsetY(ErrorRetryRect, dy);
                if (!ErrorCheckModelRect.IsEmpty) ErrorCheckModelRect = OffsetY(ErrorCheckModelRect, dy);
                if (!TeamCardRect.IsEmpty) TeamCardRect = OffsetY(TeamCardRect, dy);
                if (!TeamAcceptRect.IsEmpty) TeamAcceptRect = OffsetY(TeamAcceptRect, dy);
                if (!TeamDeclineRect.IsEmpty) TeamDeclineRect = OffsetY(TeamDeclineRect, dy);
                if (!SpeakBtnRect.IsEmpty) SpeakBtnRect = OffsetY(SpeakBtnRect, dy);
                if (!CopyBtnRect.IsEmpty) CopyBtnRect = OffsetY(CopyBtnRect, dy);
                if (!TimeRect.IsEmpty) TimeRect = OffsetY(TimeRect, dy);
                for (int i = 0; i < ArtifactRects.Count; i++)
                    ArtifactRects[i] = OffsetY(ArtifactRects[i], dy);
                for (int i = 0; i < LinkHits.Count; i++)
                    LinkHits[i].Rect = OffsetY(LinkHits[i].Rect, dy);
            }

            static Rectangle OffsetY(Rectangle r, int dy)
            {
                return new Rectangle(r.X, r.Y + dy, r.Width, r.Height);
            }
        }

        sealed class CueTextBox : UiTextBox
        {
            const int WM_PAINT = 0x000F;
            const int WM_IME_STARTCOMPOSITION = 0x010D;
            const int WM_IME_ENDCOMPOSITION = 0x010E;
            const int WM_PRINTCLIENT = 0x0318;
            const int EM_GETLINECOUNT = 0x00BA;

            [DllImport("user32.dll")]
            static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

            string placeholderText = "";
            Color placeholderColor = Color.FromArgb(152, 146, 139);
            bool paintedPlaceholder;
            bool imeComposing;
            public bool Composing { get { return imeComposing; } }

            public string PlaceholderText
            {
                get { return placeholderText; }
                set
                {
                    string next = value ?? "";
                    if (string.Equals(placeholderText, next, StringComparison.Ordinal)) return;
                    placeholderText = next;
                    if (!imeComposing && TextLength == 0 && IsHandleCreated) Invalidate();
                }
            }

            public Color PlaceholderColor
            {
                get { return placeholderColor; }
                set
                {
                    if (placeholderColor == value) return;
                    placeholderColor = value;
                    if (!imeComposing && TextLength == 0 && IsHandleCreated) Invalidate();
                }
            }

            public int GetVisualLineCount()
            {
                if (IsHandleCreated)
                {
                    try
                    {
                        int n = SendMessage(Handle, EM_GETLINECOUNT, IntPtr.Zero, IntPtr.Zero).ToInt32();
                        return Math.Max(1, n);
                    }
                    catch { }
                }
                string t = Text ?? "";
                if (t.Length == 0) return 1;
                int cnt = 1;
                for (int i = 0; i < t.Length; i++) if (t[i] == '\n') cnt++;
                return cnt;
            }

            protected override void OnTextChanged(EventArgs e)
            {
                base.OnTextChanged(e);
                if (TextLength == 0 && !imeComposing)
                {
                    Invalidate();
                }
                else if (paintedPlaceholder)
                {
                    paintedPlaceholder = false;
                    Invalidate();
                }
            }

            protected override void OnGotFocus(EventArgs e)
            {
                base.OnGotFocus(e);
                if (TextLength == 0 && !imeComposing) Invalidate();
            }

            protected override void OnLostFocus(EventArgs e)
            {
                imeComposing = false;
                base.OnLostFocus(e);
                if (TextLength == 0) Invalidate();
            }

            protected override void OnHandleDestroyed(EventArgs e)
            {
                imeComposing = false;
                paintedPlaceholder = false;
                base.OnHandleDestroyed(e);
            }

            protected override void OnSizeChanged(EventArgs e)
            {
                base.OnSizeChanged(e);
                if (TextLength == 0 && !imeComposing) Invalidate();
            }

            protected override void OnFontChanged(EventArgs e)
            {
                base.OnFontChanged(e);
                if (TextLength == 0 && !imeComposing) Invalidate();
            }

            void DrawPlaceholderOnGraphics(Graphics g)
            {
                if (g == null || imeComposing || TextLength != 0 || string.IsNullOrEmpty(placeholderText)) return;
                Rectangle rect = new Rectangle(3, 1, Math.Max(4, ClientSize.Width - 6), Math.Max(4, ClientSize.Height - 2));
                TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                g.TextRenderingHint = UiFonts.Rendering;
                TextRenderer.DrawText(g, placeholderText, Font, rect, placeholderColor, flags);
                paintedPlaceholder = true;
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_IME_STARTCOMPOSITION)
                {
                    imeComposing = true;
                    if (paintedPlaceholder)
                    {
                        paintedPlaceholder = false;
                        if (IsHandleCreated) Invalidate();
                    }
                }
                else if (m.Msg == WM_IME_ENDCOMPOSITION)
                {
                    imeComposing = false;
                }

                base.WndProc(ref m);

                if (m.Msg == WM_IME_ENDCOMPOSITION)
                {
                    if (TextLength == 0 && IsHandleCreated) Invalidate();
                }
                else if (m.Msg == WM_PAINT && !imeComposing && TextLength == 0 && !string.IsNullOrEmpty(placeholderText) && IsHandleCreated)
                {
                    try
                    {
                        using (Graphics g = Graphics.FromHwnd(Handle))
                            DrawPlaceholderOnGraphics(g);
                    }
                    catch { }
                }
                else if (m.Msg == WM_PRINTCLIENT && !imeComposing && TextLength == 0 && !string.IsNullOrEmpty(placeholderText) && m.WParam != IntPtr.Zero)
                {
                    try
                    {
                        using (Graphics g = Graphics.FromHdc(m.WParam))
                            DrawPlaceholderOnGraphics(g);
                    }
                    catch { }
                }
            }
        }

        sealed class LeaderDragGhostForm : Form
        {
            readonly LayeredDibSurface surface = new LayeredDibSurface();
            string lastName = "";
            Image lastAvatar;
            bool lastReady;
            bool lastDockOnLeft;
            float lastScale = -1f;
            int lastMode = -1;
            int lastPadL;

            public LeaderDragGhostForm()
            {
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                TopMost = true;
                StartPosition = FormStartPosition.Manual;
            }

            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.ExStyle |= Win32Ui.WS_EX_LAYERED | Win32Ui.WS_EX_TRANSPARENT | Win32Ui.WS_EX_TOOLWINDOW | Win32Ui.WS_EX_NOACTIVATE;
                    return cp;
                }
            }

            protected override bool ShowWithoutActivation { get { return true; } }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == Win32Ui.WM_MOUSEACTIVATE)
                {
                    m.Result = new IntPtr(Win32Ui.MA_NOACTIVATE);
                    return;
                }
                base.WndProc(ref m);
            }

            static int Px(int basePx, float sc) { return (int)Math.Round(basePx * sc); }

            static Size MeasureGhostCanvas(string leaderName, bool readyToDrop, bool dockOnLeft, float scale, out int padL, out int padT, out int cardW, out int cardH, out int pillW)
            {
                float sc = (float)MathUtil.Clamp(scale, 1.0, 2.5);
                padL = Px(12, sc);
                padT = Px(8, sc);
                int padR = Px(14, sc);
                int padB = Px(16, sc);

                string safeName = string.IsNullOrWhiteSpace(leaderName) ? I18n.T("小蜜", "Honey") : leaderName.Trim();
                string sideWord = dockOnLeft ? I18n.T("左边缘", "Left edge") : I18n.T("右边缘", "Right edge");
                string sideLong = dockOnLeft ? I18n.T("左侧边缘", "left edge") : I18n.T("右侧边缘", "right edge");
                string pillText = readyToDrop ? (I18n.T("松手派去", "Release at the ") + sideWord + " ✓") : (I18n.T("拖到窗口外或", "Drag outside or to the ") + sideLong);

                Font nameFont = UiFonts.GetPx(14.5f * sc, FontStyle.Bold);
                Font pillFont = UiFonts.GetPx(12.0f * sc, readyToDrop ? FontStyle.Bold : FontStyle.Regular);

                int measuredNameW = Px(84, sc);
                int measuredPillW = Px(144, sc);
                using (Bitmap tmp = new Bitmap(1, 1, PixelFormat.Format32bppArgb))
                using (Graphics mg = Graphics.FromImage(tmp))
                {
                    mg.TextRenderingHint = UiFonts.Rendering;
                    measuredNameW = (int)Math.Ceiling(mg.MeasureString(safeName, nameFont).Width);
                    measuredPillW = (int)Math.Ceiling(mg.MeasureString(pillText, pillFont).Width);
                }

                int avSz = Px(36, sc);
                pillW = Math.Max(Px(134, sc), measuredPillW + Px(20, sc));
                int nameColW = Math.Min(Px(176, sc), measuredNameW + Px(8, sc));
                int rightColW = Math.Max(pillW, nameColW);
                cardW = Px(12, sc) + avSz + Px(11, sc) + rightColW + Px(14, sc);
                cardH = Px(60, sc);
                return new Size(padL + cardW + padR, padT + cardH + padB);
            }

            internal static void PaintGhostSurface(Graphics g, int padL, int padT, int cardW, int cardH, int pillW, string leaderName, Image avatar, bool readyToDrop, bool dockOnLeft, float scale, WarmPalette pal)
            {
                float sc = (float)MathUtil.Clamp(scale, 1.0, 2.5);
                WarmPalette p = pal ?? WarmPalette.CreateForMode(0);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = UiFonts.Rendering;

                Rectangle cardR = new Rectangle(padL, padT, cardW, cardH);
                RectangleF cardRf = new RectangleF(cardR.X + 0.5f, cardR.Y + 0.5f, cardR.Width - 1.0f, cardR.Height - 1.0f);
                float rad = Px(15, sc);

                // Multi-stage warm grounded shadow on transparent layered surface
                using (GraphicsPath sp1 = UiPaint.MakeRoundRect(new RectangleF(cardRf.X - 2.0f * sc, cardRf.Y + 6.5f * sc, cardRf.Width + 4.0f * sc, cardRf.Height), rad + 2.0f * sc))
                using (SolidBrush sb1 = new SolidBrush(Color.FromArgb(readyToDrop ? 24 : 18, p.ShadowInk)))
                    g.FillPath(sb1, sp1);
                using (GraphicsPath sp2 = UiPaint.MakeRoundRect(new RectangleF(cardRf.X - 0.8f * sc, cardRf.Y + 3.0f * sc, cardRf.Width + 1.6f * sc, cardRf.Height), rad + 0.8f * sc))
                using (SolidBrush sb2 = new SolidBrush(Color.FromArgb(readyToDrop ? 30 : 24, p.ShadowInk)))
                    g.FillPath(sb2, sp2);

                using (GraphicsPath gp = UiPaint.MakeRoundRect(cardRf, rad))
                {
                    if (readyToDrop)
                    {
                        using (Pen halo = new Pen(Color.FromArgb(64, p.Accent), Math.Max(3.5f, 4.4f * sc)))
                        {
                            halo.LineJoin = LineJoin.Round;
                            g.DrawPath(halo, gp);
                        }
                    }

                    Color cardTop = readyToDrop ? Color.FromArgb(254, 255, 252, 246) : Color.FromArgb(250, p.Surface);
                    Color cardBot = readyToDrop ? Color.FromArgb(254, 254, 245, 232) : Color.FromArgb(248, UiPaint.Shift(p.Surface, -4));
                    using (LinearGradientBrush fillBr = new LinearGradientBrush(new RectangleF(cardRf.X, cardRf.Y - 0.5f, cardRf.Width, cardRf.Height + 1.0f), cardTop, cardBot, LinearGradientMode.Vertical))
                    {
                        fillBr.WrapMode = WrapMode.TileFlipXY;
                        g.FillPath(fillBr, gp);
                    }

                    using (Pen hi = new Pen(Color.FromArgb(225, 255, 255, 255), 1.0f))
                        g.DrawLine(hi, cardRf.Left + rad * 0.7f, cardRf.Top + 1.0f, cardRf.Right - rad * 0.7f, cardRf.Top + 1.0f);

                    Color borderCol = readyToDrop ? Color.FromArgb(238, p.Accent) : Color.FromArgb(215, p.Hairline);
                    using (Pen bPen = new Pen(borderCol, readyToDrop ? Math.Max(1.5f, 1.65f * sc) : Math.Max(1.0f, 1.1f * sc)))
                        g.DrawPath(bPen, gp);
                }

                // Circular 3D pet avatar (36px * scale)
                int avSz = Px(36, sc);
                int avX = cardR.Left + Px(12, sc);
                int avY = cardR.Top + (cardR.Height - avSz) / 2;
                Rectangle avR = new Rectangle(avX, avY, avSz, avSz);
                using (SolidBrush avBg = new SolidBrush(readyToDrop ? p.AccentSoft : p.SurfaceLift))
                    g.FillEllipse(avBg, avR);

                if (avatar != null)
                {
                    GraphicsState saved = g.Save();
                    using (GraphicsPath clipOval = new GraphicsPath())
                    {
                        clipOval.AddEllipse(avR);
                        g.SetClip(clipOval, CombineMode.Intersect);
                        g.DrawImage(avatar, new Rectangle(avX - Px(2, sc), avY - Px(2, sc), avSz + Px(4, sc), avSz + Px(4, sc)));
                    }
                    g.Restore(saved);
                }
                using (Pen avRim = new Pen(readyToDrop ? Color.FromArgb(215, p.Accent) : Color.FromArgb(135, p.Hairline), Math.Max(1.0f, 1.15f * sc)))
                    g.DrawEllipse(avRim, avR);

                // Bold leader name + dynamic status pill
                string safeName = string.IsNullOrWhiteSpace(leaderName) ? I18n.T("小蜜", "Honey") : leaderName.Trim();
                string sideWord = dockOnLeft ? I18n.T("左边缘", "Left edge") : I18n.T("右边缘", "Right edge");
                string sideLong = dockOnLeft ? I18n.T("左侧边缘", "left edge") : I18n.T("右侧边缘", "right edge");
                string pillText = readyToDrop ? (I18n.T("松手派去", "Release at the ") + sideWord + " ✓") : (I18n.T("拖到窗口外或", "Drag outside or to the ") + sideLong);

                Font nameFont = UiFonts.GetPx(14.5f * sc, FontStyle.Bold);
                Font pillFont = UiFonts.GetPx(12.0f * sc, readyToDrop ? FontStyle.Bold : FontStyle.Regular);

                int tx = avX + avSz + Px(11, sc);
                int availW = Math.Max(Px(60, sc), cardR.Right - Px(12, sc) - tx);
                using (StringFormat sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                using (StringFormat sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    using (SolidBrush nb = new SolidBrush(p.Text))
                        g.DrawString(safeName, nameFont, nb, new RectangleF(tx, cardR.Top + Px(7, sc), availW, Px(22, sc)), sfL);

                    int pillH = Px(21, sc);
                    int drawPillW = Math.Min(availW, pillW);
                    Rectangle pillR = new Rectangle(tx, cardR.Top + Px(31, sc), drawPillW, pillH);
                    using (GraphicsPath pp = UiPaint.MakeRoundRect(pillR, pillH * 0.5f))
                    {
                        if (readyToDrop)
                        {
                            Color accentTop = UiPaint.Shift(p.Accent, 14);
                            Color accentBot = UiPaint.Shift(p.Accent, -6);
                            using (LinearGradientBrush pb = new LinearGradientBrush(new RectangleF(pillR.X, pillR.Y - 0.5f, pillR.Width, pillR.Height + 1.0f), accentTop, accentBot, LinearGradientMode.Vertical))
                            {
                                pb.WrapMode = WrapMode.TileFlipXY;
                                g.FillPath(pb, pp);
                            }
                        }
                        else
                        {
                            using (SolidBrush pb = new SolidBrush(p.SurfaceWell))
                                g.FillPath(pb, pp);
                            using (Pen pr = new Pen(Color.FromArgb(120, p.Hairline), 0.9f))
                                g.DrawPath(pr, pp);
                        }
                    }

                    Color pillInk = readyToDrop ? Color.FromArgb(255, 253, 249) : p.SubText;
                    using (SolidBrush tb = new SolidBrush(pillInk))
                        g.DrawString(pillText, pillFont, tb, pillR, sfC);
                }
            }

            internal static Bitmap RenderGhostBitmap(string leaderName, Image avatar, bool readyToDrop, bool dockOnLeft, float scale, WarmPalette pal)
            {
                int padL, padT, cardW, cardH, pillW;
                Size canvas = MeasureGhostCanvas(leaderName, readyToDrop, dockOnLeft, scale, out padL, out padT, out cardW, out cardH, out pillW);
                Bitmap bmp = new Bitmap(canvas.Width, canvas.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    PaintGhostSurface(g, padL, padT, cardW, cardH, pillW, leaderName, avatar, readyToDrop, dockOnLeft, scale, pal);
                }
                return bmp;
            }

            public void UpdateDrag(Point cursorScreenPt, string leaderName, Image avatar, bool readyToDrop, bool dockOnLeft, float scale, WarmPalette pal)
            {
                if (IsDisposed) return;
                float sc = (float)MathUtil.Clamp(scale, 1.0, 2.5);
                int mode = pal != null ? pal.Mode : 0;
                string safeName = leaderName ?? "";

                bool visualChanged = !surface.IsReady
                    || !string.Equals(lastName, safeName, StringComparison.Ordinal)
                    || !object.ReferenceEquals(lastAvatar, avatar)
                    || lastReady != readyToDrop
                    || lastDockOnLeft != dockOnLeft
                    || Math.Abs(lastScale - sc) > 0.005f
                    || lastMode != mode;

                if (visualChanged)
                {
                    int padL, padT, cardW, cardH, pillW;
                    Size canvas = MeasureGhostCanvas(safeName, readyToDrop, dockOnLeft, sc, out padL, out padT, out cardW, out cardH, out pillW);
                    surface.EnsureSize(canvas.Width, canvas.Height);
                    surface.ClearTransparent();
                    PaintGhostSurface(surface.Graphics, padL, padT, cardW, cardH, pillW, safeName, avatar, readyToDrop, dockOnLeft, sc, pal);
                    lastName = safeName;
                    lastAvatar = avatar;
                    lastReady = readyToDrop;
                    lastDockOnLeft = dockOnLeft;
                    lastScale = sc;
                    lastMode = mode;
                    lastPadL = padL;
                }

                Rectangle mon = Screen.FromPoint(cursorScreenPt).Bounds;
                int w = surface.Width;
                int h = surface.Height;
                int offsetX = Px(14, sc) - lastPadL;
                int sx = cursorScreenPt.X + offsetX;
                if (sx + w > mon.Right - 4)
                    sx = Math.Max(mon.Left + 4, cursorScreenPt.X - w - Px(10, sc) + lastPadL);
                sx = (int)MathUtil.Clamp(sx, mon.Left + 4, Math.Max(mon.Left + 4, mon.Right - w - 4));
                int sy = (int)MathUtil.Clamp(cursorScreenPt.Y - h / 2, mon.Top + 4, Math.Max(mon.Top + 4, mon.Bottom - h - 4));

                if (!IsHandleCreated) CreateHandle();
                if (!Visible) Show();
                Win32Ui.RaiseTopMostNoActivate(Handle);
                surface.Present(Handle, sx, sy, 250);
            }

            public void HideQuietly()
            {
                if (!IsDisposed && Visible) Hide();
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    surface.Dispose();
                }
                base.Dispose(disposing);
            }
        }

        sealed class SelectableChatTextBox : UiTextBox
        {
            const int WM_CONTEXTMENU = 0x007B;
            public event Action<Point> RequestTactileContextMenu;

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_CONTEXTMENU)
                {
                    if (RequestTactileContextMenu != null)
                        RequestTactileContextMenu(Cursor.Position);
                    return;
                }
                base.WndProc(ref m);
            }
        }

        sealed class WheelInterceptor : IMessageFilter
        {
            const int WM_MOUSEWHEEL = 0x020A;
            readonly StudioWindow owner;
            public WheelInterceptor(StudioWindow w) { owner = w; }

            public bool PreFilterMessage(ref Message m)
            {
                if (owner != null && !owner.IsDisposed && owner.recordingHotkey >= 0 &&
                    (m.Msg == 0x0201 || m.Msg == 0x0204 || m.Msg == WM_MOUSEWHEEL) &&
                    (m.Msg != 0x0201 || m.HWnd != owner.prefsCanvas.Handle)) owner.EndRecording();
                if (m.Msg != WM_MOUSEWHEEL || owner == null || owner.IsDisposed || !owner.Visible)
                    return false;
                Point screenPt = Cursor.Position;
                Point clientPt = owner.PointToClient(screenPt);
                if (!owner.ClientRectangle.Contains(clientPt)) return false;

                // Allow multiline chat input to scroll natively only if user hovers over it with overflowing lines
                if (owner.activeTab == 0 && owner.chatInput.Visible)
                {
                    Point inChat = owner.chatInput.PointToClient(screenPt);
                    if (owner.chatInput.ClientRectangle.Contains(inChat) && owner.chatInput.GetVisualLineCount() >= 4)
                        return false;
                }
                int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);

                // Allow custom porcelain Todo list to scroll only if it actually overflows
                if (owner.activeTab == 3 && owner.prefsViewport.Visible && owner.todoScroll.CanScroll)
                {
                    Point inPrefs = owner.prefsCanvas.PointToClient(screenPt);
                    Rectangle todoCard = owner.rTodoListCard;
                    if (todoCard.Contains(inPrefs))
                        return owner.RouteTodoWheel(delta);
                }

                return owner.RouteMouseWheel(clientPt, delta);
            }
        }

        static ExpertPackDef[] ExpertPacks { get { return I18n.English ? ExpertPacksEn : ExpertPacksZh; } }
        static readonly ExpertPackDef[] ExpertPacksZh =
        {
            new ExpertPackDef
            {
                PackId = "publisher", PetId = "cat_orange", Name = "自媒体发布总管",
                Desc = "整理多平台发布内容，等你确认。",
                VoiceSample = "喵呜，我是自媒体发布总管！把图文或短视频交给我，多平台自动填好表等你一键发布！"
            },
            new ExpertPackDef
            {
                PackId = "reconcile", PetId = "corgi_peach", Name = "财务对账总管",
                Desc = "核对订单和银行账单，列出差额。",
                VoiceSample = "汪！我是财务对账总管，把订单流水和银行账单拖给我，逐笔核销帮你揪出每一笔差额！"
            },
            new ExpertPackDef
            {
                PackId = "radar", PetId = "fox_cream", Name = "爆款选题总管",
                Desc = "梳理热点，起草短视频开场和文案。",
                VoiceSample = "哈喽，我是爆款选题总管，帮你紧盯同城热题，拆解前3秒钩子直接写出种草初稿！"
            },
            new ExpertPackDef
            {
                PackId = "doc_studio", PetId = "panda_zen", Name = "公文台账总管",
                Desc = "把表格和记录整理成通知或会议纪要。",
                VoiceSample = "你好呀，我是公文台账总管，把零碎表格和会议记录丢给我，精排成规范的正式通知与纪要！"
            }
        };
        static readonly ExpertPackDef[] ExpertPacksEn =
        {
            new ExpertPackDef
            {
                PackId = "publisher", PetId = "cat_orange", Name = "Social publisher",
                Desc = "Prepare posts for multiple platforms and review before publishing.",
                VoiceSample = "Meow! Give me your post or video. I can fill in the details across platforms for your review."
            },
            new ExpertPackDef
            {
                PackId = "reconcile", PetId = "corgi_peach", Name = "Reconciliation",
                Desc = "Compare orders and bank statements.",
                VoiceSample = "Woof! Send me orders and bank statements and I'll flag differences line by line."
            },
            new ExpertPackDef
            {
                PackId = "radar", PetId = "fox_cream", Name = "Topic scout",
                Desc = "Find ideas and write video hooks and copy.",
                VoiceSample = "Hi! I find local trends and turn strong hooks into drafts."
            },
            new ExpertPackDef
            {
                PackId = "doc_studio", PetId = "panda_zen", Name = "Office editor",
                Desc = "Turn spreadsheets and notes into announcements or minutes.",
                VoiceSample = "Hi! I can organize scattered tables and notes into a polished announcement or meeting minutes."
            }
        };

        static string[] ChatStarterPrompts { get { return I18n.English ? ChatStarterPromptsEn : ChatStarterPromptsZh; } }
        static readonly string[] ChatStarterPromptsZh =
        {
            "待办：",
            "请总结附件里的要点，并列出需要我跟进的事项。",
            "15 分钟后提醒我喝水"
        };
        static readonly string[] ChatStarterPromptsEn =
        {
            "To-do: ",
            "Summarize the attachments and list my follow-up actions.",
            "Remind me in 15 minutes to drink water"
        };

        readonly UserSettings settings;
        readonly PetLibrary petLibrary;
        readonly AudioEngine audio;
        readonly ReminderEngine reminders;
        readonly HiveEngineHost hiveEngine;
        readonly VoiceEngine voiceEngine;
        readonly CapyBrain stageBrain = new CapyBrain();
        readonly Random actionRng = new Random();
        readonly System.Windows.Forms.Timer animTimer = new System.Windows.Forms.Timer();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly WheelInterceptor wheelFilter;
        bool wheelFilterAdded;

        BufferedGraphicsContext stageBuffers;
        CapyRenderer stageRenderer;
        LayeredDibSurface stageSurface;
        PetSpec stageFramePet;
        double stageFrameTime;
        readonly Timer releasePreviewTimer = new Timer { Interval = 5000 };
        readonly Timer refreshTeamTimer = new Timer { Interval = 45 };
        long lastTeamLoaded = -1000;
        bool pendingTeamUpdate;
        int StageDrawSize { get { return S(320); } }
        Bitmap stageBackdrop, dressCardBackground;
        WarmPalette backdropPalette, dressCardPalette;
        int dressCardRadius;
        Rectangle backdropShell;
        float backdropScale;
        WarmPalette pal = WarmPalette.CreateForMode(0);

        sealed class TactileInputModal : TactileModalForm
        {
            readonly RoundInputBox box1;
            readonly RoundInputBox box2;
            readonly bool require1;

            public bool Confirmed;
            public string Value1 = "";
            public string Value2 = "";

            public TactileInputModal(
                WarmPalette pal, float dpi, string title, string subtitle,
                string label1, string placeholder1, string initial1, bool multiline1, bool required1,
                string label2, string placeholder2, string initial2,
                string okLabel)
                : base(pal, dpi, title)
            {
                require1 = required1;
                bool hasTwo = !string.IsNullOrEmpty(label2);
                int padX = S(24);
                int btnH = S(38);
                int btnGap = S(10);
                string okTxt = string.IsNullOrEmpty(okLabel) ? I18n.T("确定", "OK") : okLabel;
                int wCancel = MeasureButtonWidth(I18n.T("取消", "Cancel"), fBtn, 88);
                int wOk = MeasureButtonWidth(okTxt, fBtnBold, 108);
                int dlgW = Math.Max(S(468), padX * 2 + wCancel + btnGap + wOk + S(20));

                int contentW = dlgW - padX * 2;
                int subH = string.IsNullOrEmpty(subtitle) ? 0 : Math.Max(S(20), (int)Math.Ceiling(MeasureWrappedText(subtitle, fSubtitle, contentW).Height));
                int labelH = S(20);
                int labelGap = S(6);
                int in1H = multiline1 ? S(92) : S(40);
                int in2H = hasTwo ? S(40) : 0;

                int bodyH = S(16) + (subH > 0 ? (subH + S(12)) : 0) + labelH + labelGap + in1H + (hasTwo ? (S(14) + labelH + labelGap + in2H) : 0) + S(20);
                ConfigureDialogSize(dlgW, HeaderHeightPx + bodyH + FooterHeightPx);

                int y = HeaderHeightPx + S(16);
                if (subH > 0)
                {
                    AddPaintedLabel(new Rectangle(padX, y, contentW, subH), subtitle, fSubtitle, pal.SubText, true);
                    y += subH + S(12);
                }

                Color labelInk = UiPaint.Blend(pal.Text, pal.SubText, 0.22f);
                AddPaintedLabel(new Rectangle(padX, y, contentW, labelH), label1 ?? I18n.T("内容", "Content"), fFieldLabel, labelInk, false);
                y += labelH + labelGap;

                box1 = new RoundInputBox();
                box1.CornerRadius = Sf(10f);
                box1.PadX = S(12);
                box1.PadY = S(7);
                box1.Multiline = multiline1;
                box1.Font = fInput;
                box1.ApplyPalette(pal);
                box1.PlaceholderText = placeholder1 ?? "";
                box1.RealText = initial1 ?? "";
                box1.SetBounds(padX, y, contentW, in1H);
                AddBodyControl(box1);
                y += in1H;

                if (hasTwo)
                {
                    y += S(14);
                    AddPaintedLabel(new Rectangle(padX, y, contentW, labelH), label2, fFieldLabel, labelInk, false);
                    y += labelH + labelGap;

                    box2 = new RoundInputBox();
                    box2.CornerRadius = Sf(10f);
                    box2.PadX = S(12);
                    box2.PadY = S(6);
                    box2.Font = fInput;
                    box2.ApplyPalette(pal);
                    box2.PlaceholderText = placeholder2 ?? "";
                    box2.RealText = initial2 ?? "";
                    box2.SetBounds(padX, y, contentW, in2H);
                    AddBodyControl(box2);
                }

                int btnY = FooterTopPx + (FooterHeightPx - btnH) / 2 + S(1);
                PillButton btnOk = CreateDialogButton(okTxt, PillVariant.Primary, true, false);
                btnOk.SetBounds(dlgW - padX - wOk, btnY, wOk, btnH);
                PillButton btnCancel = CreateDialogButton(I18n.T("取消", "Cancel"), PillVariant.Secondary, false, false);
                btnCancel.SetBounds(btnOk.Left - btnGap - wCancel, btnY, wCancel, btnH);

                PrimarySubmitAction = Submit;
                btnOk.Click += delegate { Submit(); };
                btnCancel.Click += delegate { CancelAndClose(); };
                Shown += delegate { box1.FocusEnd(); };
            }

            void Submit()
            {
                string v1 = (box1.RealText ?? "").Trim();
                if (require1 && v1.Length == 0) { box1.FocusEnd(); return; }
                Value1 = v1;
                Value2 = box2 != null ? (box2.RealText ?? "").Trim() : "";
                Confirmed = true;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        sealed class TactileDelegationModal : TactileModalForm
        {
            readonly RoundInputBox boxObjective;
            readonly RoundInputBox boxBudget;
            readonly RoundInputBox boxHours;
            readonly RoundInputBox boxEndpoint;

            public bool Confirmed;
            public string Objective = "";
            public double MaxSpendYuan = 2.0;
            public int ExpiresHours = 12;
            public string Host = "";
            public int Port = 0;
            public string RelayUrl = "";

            public TactileDelegationModal(WarmPalette pal, float dpi, string peerName)
                : base(pal, dpi, I18n.T("发起加密委托 · ", "Encrypted request · ") + (string.IsNullOrWhiteSpace(peerName) ? I18n.T("好友宠", "Friend") : peerName))
            {
                int padX = S(24);
                int btnH = S(38);
                int btnGap = S(10);
                int wCancel = MeasureButtonWidth(I18n.T("取消", "Cancel"), fBtn, 88);
                int wOk = MeasureButtonWidth(I18n.T("加密发出委托", "Send securely"), fBtnBold, 130);
                int dlgW = Math.Max(S(500), padX * 2 + wCancel + btnGap + wOk + S(20));

                int contentW = dlgW - padX * 2;
                int halfW = (contentW - S(14)) / 2;
                int labelH = S(19);
                int labelGap = S(5);
                int subH = S(20);
                int objH = S(68);
                int inH = S(38);

                int bodyH = S(14) + subH + S(10) + labelH + labelGap + objH + S(12) + labelH + labelGap + inH + S(12) + labelH + labelGap + inH + S(18);
                ConfigureDialogSize(dlgW, HeaderHeightPx + bodyH + FooterHeightPx);

                int y = HeaderHeightPx + S(14);
                AddPaintedLabel(new Rectangle(padX, y, contentW, subH), I18n.T("发出后对方桌宠按预算与时限加密执行，5 秒内可随时撤回", "You have 5 seconds to cancel. The recipient must stay within the budget and time limit."), fSubtitle, pal.SubText, false);
                y += subH + S(10);

                Color labelInk = UiPaint.Blend(pal.Text, pal.SubText, 0.22f);
                AddPaintedLabel(new Rectangle(padX, y, contentW, labelH), I18n.T("请好友宠帮忙做什么", "What should your friend's pet do?"), fFieldLabel, labelInk, false);
                y += labelH + labelGap;
                boxObjective = new RoundInputBox { CornerRadius = Sf(10f), PadX = S(12), PadY = S(7), Multiline = true, Font = fInput };
                boxObjective.ApplyPalette(pal);
                boxObjective.PlaceholderText = I18n.T("例如：帮我整理本周市场简报并列出 3 条关键结论", "e.g. Summarize this week's market news in three points.");
                boxObjective.SetBounds(padX, y, contentW, objH);
                AddBodyControl(boxObjective);
                y += objH + S(12);

                AddPaintedLabel(new Rectangle(padX, y, halfW, labelH), I18n.T("费用上限（元）", "Budget cap (CNY)"), fFieldLabel, labelInk, false);
                AddPaintedLabel(new Rectangle(padX + halfW + S(14), y, halfW, labelH), I18n.T("有效时长（小时）", "Time limit (hours)"), fFieldLabel, labelInk, false);
                y += labelH + labelGap;
                boxBudget = new RoundInputBox { CornerRadius = Sf(10f), PadX = S(12), PadY = S(6), Font = fInput };
                boxBudget.ApplyPalette(pal);
                boxBudget.PlaceholderText = I18n.T("例如 2.0", "e.g. 2.0");
                boxBudget.RealText = "2.0";
                boxBudget.SetBounds(padX, y, halfW, inH);
                AddBodyControl(boxBudget);

                boxHours = new RoundInputBox { CornerRadius = Sf(10f), PadX = S(12), PadY = S(6), Font = fInput };
                boxHours.ApplyPalette(pal);
                boxHours.PlaceholderText = I18n.T("例如 12", "e.g. 12");
                boxHours.RealText = "12";
                boxHours.SetBounds(padX + halfW + S(14), y, halfW, inH);
                AddBodyControl(boxHours);
                y += inH + S(12);

                AddPaintedLabel(new Rectangle(padX, y, contentW, labelH), I18n.T("对方地址（局域网 IP:端口 或公网中转网址）", "Address (LAN IP and port or relay URL)"), fFieldLabel, labelInk, false);
                y += labelH + labelGap;
                boxEndpoint = new RoundInputBox { CornerRadius = Sf(10f), PadX = S(12), PadY = S(6), Font = fInput };
                boxEndpoint.ApplyPalette(pal);
                boxEndpoint.PlaceholderText = I18n.T("例如 192.168.1.25:47777 或 https://relay.example.com", "e.g. 192.168.1.25:47777 or https://relay.example.com");
                boxEndpoint.SetBounds(padX, y, contentW, inH);
                AddBodyControl(boxEndpoint);

                int btnY = FooterTopPx + (FooterHeightPx - btnH) / 2 + S(1);
                PillButton btnOk = CreateDialogButton(I18n.T("加密发出委托", "Send securely"), PillVariant.Primary, true, false);
                btnOk.SetBounds(dlgW - padX - wOk, btnY, wOk, btnH);
                PillButton btnCancel = CreateDialogButton(I18n.T("取消", "Cancel"), PillVariant.Secondary, false, false);
                btnCancel.SetBounds(btnOk.Left - btnGap - wCancel, btnY, wCancel, btnH);

                PrimarySubmitAction = Submit;
                btnOk.Click += delegate { Submit(); };
                btnCancel.Click += delegate { CancelAndClose(); };
                Shown += delegate { boxObjective.FocusEnd(); };
            }

            void Submit()
            {
                string obj = (boxObjective.RealText ?? "").Trim();
                if (obj.Length == 0) { boxObjective.FocusEnd(); return; }
                string ep = (boxEndpoint.RealText ?? "").Trim();
                if (ep.Length == 0) { boxEndpoint.FocusEnd(); return; }

                double budget = 2.0;
                double parsedB;
                if (double.TryParse((boxBudget.RealText ?? "").Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out parsedB) && parsedB > 0)
                    budget = Math.Min(999.0, parsedB);

                int hrs = 12;
                int parsedH;
                if (int.TryParse((boxHours.RealText ?? "").Trim(), out parsedH) && parsedH > 0)
                    hrs = Math.Min(720, parsedH);

                Objective = obj;
                MaxSpendYuan = budget;
                ExpiresHours = hrs;
                Host = "";
                Port = 0;
                RelayUrl = "";

                if (ep.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || ep.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    RelayUrl = ep;
                }
                else
                {
                    int colon = ep.LastIndexOf(':');
                    if (colon > 0 && colon + 1 < ep.Length)
                    {
                        int p;
                        if (int.TryParse(ep.Substring(colon + 1).Trim(), out p) && p > 0 && p <= 65535)
                        {
                            Host = ep.Substring(0, colon).Trim();
                            Port = p;
                        }
                        else
                        {
                            Host = ep;
                            Port = 47777;
                        }
                    }
                    else
                    {
                        Host = ep;
                        Port = 47777;
                    }
                }

                Confirmed = true;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        // 0=对话与班子, 1=萌宠市场, 2=桌宠装扮, 3=偏好设置, 4=好友互联
        int activeTab = 0;
        int dressSubView = 0; // 0=选造型, 1=动作秀, 2=造宠与指针
        int petFilter = 0;    // 0=全部, 1=内置, 2=自制
        int actionFilter = 0; // 0=全部, 1=新动作, 2=经典
        int pendingPrefsSection = 0; // 0=大模型, 1=语音, 2=日常与陪伴, 3=快捷键
        int marketCategoryFilter = 0; // 0=全部, 1=办公效率, 2=内容创作, 3=财务数据, 4=研发巡检
        bool prefsAdvancedExpanded;
        bool previewDemoMode;
        bool lastDemoBannerActive;
        bool showApiKeyPlain;
        string activeActionKey = "";
        static readonly string[] qDemos1 = { "pet", "stretch", "dance", "headTilt" };
        static readonly string[] qDemos2 = { "bellyRoll", "snack", "waveHello" };
        string dressTargetLeaderId = "";

        int hoveredId = -1;
        int pressedId = -1;
        int recordingHotkey = -1;
        bool stealthReady = true;
        bool allowRealClose;
        bool syncingInputs;
        readonly bool[] hotkeyOk = new bool[HotkeySet.Count];

        // Smooth pixel scrollbars (ALL genuinely draggable!)
        readonly TactileScrollState rosterScroll = new TactileScrollState();
        readonly TactileScrollState chatScroll = new TactileScrollState();
        readonly TactileScrollState marketOfficialScroll = new TactileScrollState();
        readonly TactileScrollState dressPetsScroll = new TactileScrollState();
        readonly TactileScrollState dressActionsScroll = new TactileScrollState();
        readonly TactileScrollState dressWorkshopScroll = new TactileScrollState();
        readonly TactileScrollState prefsScroll = new TactileScrollState();
        readonly TactileScrollState todoScroll = new TactileScrollState();
        readonly TactileScrollState a2aScroll = new TactileScrollState();
        TactileScrollState activeDragScroll;
        TactileScrollState[][] scrollGroups;
        Point? hoverPoint;

        // Window drag & stage interaction
        bool draggingWindow;
        Point dragOffset;
        Point stageMouse = new Point(140, 220);
        int stageClicks, stageWheel;
        PointerDrag stageDrag;
        Point lastStagePointer;
        double lastStageInput;
        int stageIdleInterval = 30;
        string queuedDemo;
        double lastAnimTick;

        // Tab 0 · Chat & Leaders state
        readonly List<LeaderBotView> previewLeaders = new List<LeaderBotView>();
        readonly Dictionary<string, List<AssistantMessageView>> chatCache = new Dictionary<string, List<AssistantMessageView>>(StringComparer.Ordinal);
        readonly List<ChatBubbleLayout> chatLayouts = new List<ChatBubbleLayout>();
        readonly List<ChatBubbleLayout> prevChatLayouts = new List<ChatBubbleLayout>();
        TimeZoneInfo chatTimeZone;
        bool chatLayoutEnglish;
        readonly List<string> pendingAttachments = new List<string>();
        readonly List<Rectangle> rAttachmentChipDel = new List<Rectangle>();
        readonly List<Rectangle> rAttachmentChips = new List<Rectangle>();
        readonly Dictionary<string, MessageDispatch> pendingDispatches = new Dictionary<string, MessageDispatch>(StringComparer.Ordinal);
        readonly HashSet<string> sendingBotIds = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> resolvedTeamPartIds = new HashSet<string>(StringComparer.Ordinal);
        readonly System.Windows.Forms.Timer copyFeedbackTimer = new System.Windows.Forms.Timer();
        string selectedLeaderId = "";
        string selectedConvId = "";
        int historyLoadSeq;
        bool chatLoading;
        readonly HashSet<string> liveHistoryIds = new HashSet<string>(StringComparer.Ordinal);
        bool chatDragFilesOver;
        bool rosterDragRoleOver;
        bool marketDragFilesOver;
        bool studioVoiceListening;
        string composerStatusHint = "";
        string submitLabel = I18n.T("发送", "Send");
        bool composerStatusError;
        string speakingMsgId = "";
        string copiedMsgId = "";
        long copiedUntilTicks;
        string chatSelectMsgId = "";
        bool chatSelectIsUser;
        bool bubbleDragPending;
        bool bubbleDragSelecting;
        int bubbleDragLayoutIndex = -1;
        int bubbleDragAnchorChar;
        Point bubbleDragStartClient;
        bool chatLayoutDirty = true;
        bool chatStreamDirty;
        bool chatStreamPinBottomPending;
        long lastChatStreamFlushMs;
        long lastChatStatusPulseMs;

        // Tab 4 · 好友互联 (4-Tier A2A Hub) live & preview state
        TeamStateDto a2aTeam = new TeamStateDto();
        readonly List<BoardSummaryDto> a2aBoards = new List<BoardSummaryDto>();
        string a2aSelectedBoardId = "";
        BoardDetailDto a2aSelectedBoardDetail;
        int boardDetailRequest;
        bool boardLoading;
        DelegationIdentityDto a2aIdentity = new DelegationIdentityDto();
        readonly List<DelegationPeerDto> a2aPeers = new List<DelegationPeerDto>();
        readonly List<DelegationLeaseDto> a2aLeases = new List<DelegationLeaseDto>();
        bool a2aLanListening;
        int a2aLanPort;
        readonly List<GoalItemDto> a2aGoals = new List<GoalItemDto>();
        double a2aGoalsUsedYuan;
        double a2aGoalsBudgetYuan;
        readonly List<RoutineItemDto> a2aRoutines = new List<RoutineItemDto>();
        BrowserStatusDto a2aBrowser = new BrowserStatusDto();
        string a2aStatusMsg = "";
        bool a2aStatusIsErr;
        bool a2aRefreshing;
        bool a2aLayoutDirty = true;
        int a2aContentHeight;
        readonly int[] a2aSectionY = new int[4];
        readonly Rectangle[] rA2AJumpBtns = new Rectangle[4];
        Rectangle rA2AJumpTrack, rA2ARefreshBtn, rA2AViewport, rA2AScrollTrack;
        readonly List<A2AHitRegion> a2aHitRegions = new List<A2AHitRegion>();
        Rectangle rA2ACard1, rA2ACard2, rA2ACard3, rA2ACard4;
        Bitmap chatMeasureBmp;
        Graphics chatMeasureGfx;
        internal int LastChatLayoutMeasuredCount;
        internal int LastChatLayoutReusedCount;

        // Drag-out-to-edge gesture on Tab 0 roster
        string leaderDragBotId, leaderDragName;
        PetSpec leaderDragSpec;
        Point leaderDragStart;
        bool leaderDragActive, leaderDragOutside;
        bool suppressLeaderDragCaptureCancel;
        LeaderDragGhostForm leaderDragGhost;
        bool syncingChatInputScroll;

        // Tab 1 · Official market catalog
        readonly List<OfficialMarketItem> officialMarketItems = new List<OfficialMarketItem>();
        bool officialMarketLoading, officialMarketLoaded;
        string officialMarketStatus = "";

        // Dynamic layout & native resize/maximize state
        float uiScale = 1.0f;
        float realDpi = 1.0f;
        int winW = BaseWidth, winH = BaseHeight;
        bool inRebuildLayout;
        bool userResized;
        Rectangle rSidebar, rDragTop, rMinBtn, rMaxBtn, rCloseBtn;
        readonly Rectangle[] rNavItems = new Rectangle[5];
        readonly Rectangle[] rMoodSwatches = new Rectangle[3];
        Rectangle rPauseBtn, rQuitBtn, rHistory, rNewChat;
        readonly Rectangle[] rCommonActions = new Rectangle[3];

        // Tab 0 geometry
        Rectangle rRosterPane, rRosterHeader, rRosterAddBtn, rRosterListViewport, rRosterScrollTrack;
        Rectangle rChatPane, rChatHeader, rDemoBanner, rDemoBannerBtn, rChatHdrHelperBadge, rChatStreamViewport, rChatScrollTrack, rChatScrollBottomBtn;
        Rectangle rChatHdrDeployBtn, rChatHdrPetBtn, rChatHdrVoiceBtn, rChatHdrMoreBtn;
        Rectangle rComposerCard, rComposerInputWell, rComposerAttachBtn, rComposerVoiceBtn, rComposerSendBtn;
        readonly Rectangle[] rChatStarterBtns = new Rectangle[3];
        readonly CueTextBox chatInput = new CueTextBox();
        readonly SelectableChatTextBox chatSelectBox = new SelectableChatTextBox();

        // Tab 1 geometry
        Rectangle rMarketImportEggBtn, rMarketRefreshBtn, rMarketOfficialCard, rMarketOfficialViewport, rMarketOfficialTrack;
        readonly Rectangle[] rMarketCatBtns = new Rectangle[5];
        readonly RoundInputBox tbMarketSearch = new RoundInputBox();
        readonly Rectangle[] rPackCards = new Rectangle[4];
        readonly Rectangle[] rPackListenBtns = new Rectangle[4];
        readonly Rectangle[] rPackLaunchBtns = new Rectangle[4];

        // Tab 2 geometry
        Rectangle rStageShell, rStagePlay, rSoundBtn, rStageRandomBtn, rDressLeaderPill;
        readonly Rectangle[] rStageQuickBtns = new Rectangle[4];
        readonly Rectangle[] rStageQuickBtns2 = new Rectangle[3];
        readonly Rectangle[] rDressSubBtns = new Rectangle[3];
        Rectangle rPetFilterTrack, rPetGridViewport, rPetScrollTrack, rRandomPetBtn, rGoWorkshopBtn;
        readonly Rectangle[] rPetFilterBtns = new Rectangle[3];
        Rectangle rActionFilterTrack, rActionRandomBtn, rActionGridViewport, rActionScrollTrack;
        readonly Rectangle[] rActionFilterBtns = new Rectangle[3];
        Rectangle rWorkshopScrollTrack;

        // Tab 2 Sub-view 2 (造宠与指针) smooth-scroll host
        readonly Panel workshopViewport = new Panel();
        readonly Panel workshopCanvas = new Panel();
        Rectangle rWsCardA, rWsCardB;
        readonly Label lblWsChatTitle = new UiLabel();
        readonly Label lblWsChatDesc = new UiLabel();
        readonly PillButton btnWsOpenChat = new PillButton();
        readonly Label lblWsPaintTitle = new UiLabel();
        readonly Label lblWsPaintSub = new UiLabel();
        readonly RoundInputBox tbPaintPrompt = new RoundInputBox();
        readonly PillButton[] wsTagBtns = new PillButton[5];
        readonly Label lblPaintStatus = new UiLabel();
        readonly PillButton btnWsImport = new PillButton();
        readonly PillButton btnRunPaint = new PillButton();
        readonly Rectangle[] rToyCards = new Rectangle[6];
        Rectangle rToyCustomCard, rToyCustomPickBtn, rLaserChk, rToyReactChk;
        int wsHoveredId = -1;

        // Tab 3 (偏好设置) centered Apple-Settings single smooth scrollable page
        Rectangle rPrefsJumpTrack, rPrefsScrollTrack;
        readonly Rectangle[] rPrefsJumpBtns = new Rectangle[4];
        readonly int[] prefsSectionY = new int[4];
        readonly Panel prefsViewport = new Panel();
        readonly ViewportCanvas prefsCanvas = new ViewportCanvas();
        readonly PetSizeSlider petSizeSlider = new PetSizeSlider();
        readonly PetSizeSlider bubbleSizeSlider = new PetSizeSlider(true);
        internal event Action<int> PetSizeChanged;
        internal event Action<int> BubbleSizeChanged;
        Rectangle rPrefsCardModel, rPrefsCardVoice, rPrefsCardDaily, rPrefsCardHotkeys;
        int prefsHoveredId = -1;

        // Card 1: 大模型连接
        readonly Label lblAssistStatus = new UiLabel();
        readonly Label lblAssistSafe = new UiLabel();
        readonly Label lblAssistCost = new UiLabel();
        readonly Label lblProv = new UiLabel();
        readonly RoundDropdown cbProvider = new RoundDropdown();
        readonly Label lblAiTip = new UiLabel();
        readonly Label lblUrl = new UiLabel();
        readonly RoundInputBox tbUrl = new RoundInputBox();
        readonly Label lblMod = new UiLabel();
        readonly RoundInputBox tbModel = new RoundInputBox();
        readonly Label lblKey = new UiLabel();
        readonly RoundInputBox tbKey = new RoundInputBox();
        readonly PillButton btnToggleKeyVis = new PillButton();
        readonly PillButton btnTestAi = new PillButton();
        readonly Label lblTestStatus = new UiLabel();
        readonly Label lblPers = new UiLabel();
        readonly RoundSegmented segPersona = new RoundSegmented();
        readonly Label lblImgSection = new UiLabel();
        readonly Label lblImg = new UiLabel();
        readonly RoundInputBox tbImgUrl = new RoundInputBox();
        readonly Label lblImgMod = new UiLabel();
        readonly RoundInputBox tbImgModel = new RoundInputBox();
        readonly Label lblKeyFoot = new UiLabel();
        Rectangle rPrefsAdvToggle;
        double usageCost;
        int usageCalls;
        string cachedCostReadout;
        void UpdateCostLabel()
        {
            cachedCostReadout = usageCalls > 0
                ? string.Format(I18n.T("今日预估：¥{0:0.00}（{1} 次对话）", usageCalls == 1 ? "Today · ¥{0:0.00} est. ({1} chat)" : "Today · ¥{0:0.00} est. ({1} chats)"), usageCost, usageCalls)
                : I18n.T("今日预估：¥0.00", "Today · ¥0.00 est.");
            lblAssistCost.Text = cachedCostReadout;
        }
        long lastUsageFetchTicks;
        volatile bool usageFetching;

        // Card 2: 语音播报与听写
        readonly Label lblVoiceAutoSpeak = new UiLabel();
        readonly RoundSegmented segVoiceAutoSpeak = new RoundSegmented();
        readonly Label lblVoiceAutoSend = new UiLabel();
        readonly RoundSegmented segVoiceAutoSend = new RoundSegmented();
        readonly Label lblVoicePick = new UiLabel();
        readonly RoundDropdown cbVoiceName = new RoundDropdown();
        readonly PillButton btnVoiceTest = new PillButton();
        readonly Label lblVoiceRate = new UiLabel();
        readonly RoundSegmented segVoiceRate = new RoundSegmented();
        readonly Label lblVoiceHint = new UiLabel();
        readonly Label lblVoiceCloudTitle = new UiLabel();
        readonly Label lblVoiceCloudUrl = new UiLabel();
        readonly RoundInputBox tbVoiceCloudUrl = new RoundInputBox();
        readonly Label lblVoiceCloudAsr = new UiLabel();
        readonly RoundInputBox tbVoiceCloudAsr = new RoundInputBox();
        readonly Label lblVoiceCloudTts = new UiLabel();
        readonly RoundInputBox tbVoiceCloudTts = new RoundInputBox();
        readonly Label lblVoiceCloudVoice = new UiLabel();
        readonly RoundInputBox tbVoiceCloudVoice = new RoundInputBox();
        readonly Label lblVoiceCloudKey = new UiLabel();
        readonly RoundInputBox tbVoiceCloudKey = new RoundInputBox();
        readonly List<string> installedVoices = new List<string>();
        string[] cachedInstalledVoices = new string[0];
        volatile bool voiceListLoading;

        // Card 3: 日常闹钟、待办与陪伴偏好
        readonly Label lblAlarmsTitle = new UiLabel();
        readonly Label lblAlarmStatus = new UiLabel();
        readonly PillButton btnAlm3 = new PillButton();
        readonly PillButton btnAlm10 = new PillButton();
        readonly PillButton btnAlm25 = new PillButton();
        readonly PillButton btnAlmClr = new PillButton();
        readonly PillButton btnAutoTasks = new PillButton(), btnInbox = new PillButton();
        readonly Label lblAlarmHint = new UiLabel();
        readonly Label lblTodosTitle = new UiLabel();
        readonly PillButton btnClearDone = new PillButton();
        readonly RoundInputBox tbTodo = new RoundInputBox();
        readonly PillButton btnAddTodo = new PillButton();
        Rectangle rTodoListCard, rTodoScrollTrack;
        int todoHoveredIdx = -1;
        bool todoHoveredDel;
        readonly List<TodoItem> displayedTodos = new List<TodoItem>();

        Rectangle rSizeTrack, rVolTrack, rFollowModeTrack, rDockSideTrack, rThemeTrack, rDockScreenTrack;
        Rectangle rSize0, rSize1, rSize2, rMelonChk, rWheelChk, rTurboChk, rAutoStartChk, rStealthChk;
        readonly Rectangle[] rFollowModeBtns = new Rectangle[3];
        readonly Rectangle[] rDockSideBtns = new Rectangle[2];
        readonly Rectangle[] rDockScreenBtns = new Rectangle[2];
        readonly Rectangle[] rThemeBtns = new Rectangle[3];
        readonly Rectangle[] rVolBtns = new Rectangle[5];

        // Card 4: 全局快捷键
        readonly Rectangle[] rHotkeyRows = new Rectangle[HotkeySet.Count];
        readonly Rectangle[] rHotkeyBtns = new Rectangle[HotkeySet.Count];
        Rectangle rHotkeyResetBtn;

        // Cached fonts from UiFonts (NEVER dispose!)
        Font fPageTitle, fSectionTitle, fBrand, fStageName, fCardTitle, fChatBody, fChatBold, fChatH1, fChatH2, fChatH3, fChatMono, fChatLink, fNav, fBody, fBodyStrike, fSmall, fMicro, fShortcut;
        float lastFontScale = -1f;

        readonly StringFormat sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };
        readonly StringFormat sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        readonly StringFormat sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        readonly StringFormat sfWrap = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter };
        readonly StringFormat sfChatWrap = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.None };
        readonly StringFormat sfCenterWrap = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };

        CapyPose lastStagePose = CapyPose.Default();
        double lastStagePosX = 140, lastStagePosY = 230;
        bool lastStagePoseValid;
        readonly Dictionary<string, Bitmap> petThumbs = new Dictionary<string, Bitmap>();
        Bitmap brandAppIcon;
        bool brandAppIconLoaded;

        public int ActiveTabIndex { get { return activeTab; } }
        public bool IsChatTabActive { get { return activeTab == 0; } }
        public bool Tab4A2AVisible { get { return activeTab == 4; } }
        public bool DemoBannerVisible { get { return activeTab == 0 && IsDemoBannerActive(); } }
        public bool PreviewDemoMode
        {
            get { return previewDemoMode; }
            set
            {
                if (previewDemoMode == value) return;
                previewDemoMode = value;
                lastDemoBannerActive = IsDemoBannerActive();
                RebuildLayout(uiScale);
                Invalidate();
            }
        }
        public bool HasA2AUnread { get { return ComputeA2AUnreadCount() > 0; } }
        public bool CanOpenMarketResult { get { return Visible && activeTab == 1; } }
        public int A2AUnreadCount { get { return ComputeA2AUnreadCount(); } }
        public bool PrefsAdvancedExpanded { get { return prefsAdvancedExpanded; } }
        public string VoiceDestination { get { return selectedLeaderId + "/" + selectedConvId; } }
        public bool IsVoiceDictating { get { return studioVoiceListening; } }
        internal bool IsAnimTimerRunning { get { return animTimer != null && animTimer.Enabled; } }
        internal float CurrentChatFontPx { get { return fChatBody != null ? fChatBody.Size : 0f; } }
        internal bool IsChatSelectActive { get { return chatSelectBox != null && chatSelectBox.Visible; } }
        internal string CopiedMessageId { get { return (!string.IsNullOrEmpty(copiedMsgId) && DateTime.UtcNow.Ticks < copiedUntilTicks) ? copiedMsgId : ""; } }
        internal Rectangle ComposerCardRect { get { return rComposerCard; } }
        internal Rectangle ComposerInputWellRect { get { return rComposerInputWell; } }
        internal Rectangle ComposerInputBounds { get { return chatInput.Bounds; } }
        internal string ComposerPlaceholderText { get { return chatInput.PlaceholderText; } }

        public void SetPrefsAdvancedExpanded(bool expanded)
        {
            if (prefsAdvancedExpanded == expanded) return;
            prefsAdvancedExpanded = expanded;
            RebuildLayout(uiScale);
            prefsCanvas.Invalidate();
            Invalidate();
        }

        bool IsDemoBannerActive()
        {
            return (hiveEngine != null && hiveEngine.IsDemoMode) || previewDemoMode;
        }

        internal bool CheckLeaderDragDeployZone(Point clientPt, Point screenPt)
        {
            return IsLeaderDragInDeployZone(clientPt, screenPt);
        }

        internal Bitmap RenderLeaderDragGhostPreview(string leaderName, Image avatar, bool readyToDrop, bool dockOnLeft)
        {
            Image effAvatar = avatar ?? GetPetThumb(ActivePet);
            return LeaderDragGhostForm.RenderGhostBitmap(leaderName, effAvatar, readyToDrop, dockOnLeft, uiScale, pal);
        }

        void RunOnUi(Action act)
        {
            if (IsDisposed || act == null) return;
            Action safe = delegate { if (!IsDisposed) act(); };
            try
            {
                if (IsHandleCreated && InvokeRequired) BeginInvoke(safe);
                else safe();
            }
            catch { }
        }

        public StudioWindow(UserSettings userSettings, PetLibrary library, AudioEngine audioEngine, ReminderEngine reminderEngine, Icon appIcon)
            : this(userSettings, library, audioEngine, reminderEngine, null, null, appIcon) { }

        public StudioWindow(UserSettings userSettings, PetLibrary library, AudioEngine audioEngine, ReminderEngine reminderEngine, HiveEngineHost engine, VoiceEngine voice, Icon appIcon)
        {
            settings = userSettings;
            I18n.Use(settings.Language);
            submitLabel = I18n.T("发送", "Send");
            petLibrary = library ?? new PetLibrary();
            audio = audioEngine;
            reminders = reminderEngine;
            hiveEngine = engine;
            voiceEngine = voice;
            wheelFilter = new WheelInterceptor(this);
            for (int i = 0; i < HotkeySet.Count; i++) hotkeyOk[i] = true;

            if (hiveEngine == null) SeedPreviewLeaders();

            if (reminders != null)
            {
                reminders.ListChanged += UpdateAlarmLabel;
                reminders.TodosChanged += RefreshTodoList;
            }
            petLibrary.Changed += OnPetLibraryChanged;
            if (hiveEngine != null)
            {
                hiveEngine.LeadersChanged += OnHiveLiveDataChanged;
                hiveEngine.BotStatesChanged += OnHiveLiveDataChanged;
                hiveEngine.ReadyChanged += OnHiveReadyChanged;
                hiveEngine.MessageUpdated += OnHiveMessageUpdated;
                hiveEngine.TurnFinished += OnHiveTurnFinished;
                hiveEngine.TeamStateUpdated += OnHiveTeamStateUpdated;
                hiveEngine.BoardUpdated += OnHiveBoardUpdated;
                hiveEngine.DelegationUpdated += OnHiveDelegationUpdated;
                hiveEngine.GoalUpdated += OnHiveGoalUpdated;
            }
            if (voiceEngine != null)
                voiceEngine.SpeakingChanged += OnVoiceSpeakingChanged;

            Icon = appIcon;
            Text = I18n.T("豚豚 · 工作台", "CapyCursor Studio");
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.Opaque | ControlStyles.ResizeRedraw, true);
            KeyPreview = true;
            TopMost = true;
            ShowInTaskbar = false;
            AllowDrop = true;

            BuildChatComposerControl();
            BuildMarketControls();
            BuildWorkshopScrollPanel();
            BuildPrefsScrollPanel();
            ApplyCaptions();

            lastDemoBannerActive = IsDemoBannerActive();
            ApplyPaletteForMode(settings.ThemeMode);
            RebuildLayout(1.0f);
            EnsureSelectedLeaderValid(false);
            LoadVoicesOffThreadAsync();

            stageBrain.Reset(rStagePlay.Width * 0.5, rStagePlay.Height - S(42), 0);
            animTimer.Interval = 16;
            animTimer.Tick += OnAnimTick;
            releasePreviewTimer.Tick += delegate
            {
                releasePreviewTimer.Stop();
                if (!Visible || activeTab != 2 || WindowState == FormWindowState.Minimized)
                    ReleaseStageResources();
            };
            refreshTeamTimer.Tick += delegate
            {
                refreshTeamTimer.Stop();
                if (!Visible || IsDisposed) return;
                if (activeTab == 4) Invalidate();
                else Invalidate(rSidebar);
            };
            copyFeedbackTimer.Interval = 1850;
            copyFeedbackTimer.Tick += OnCopyFeedbackTimerTick;
        }

        PetSpec ActivePet { get { return petLibrary.FindById(settings.ActivePetId); } }

        void SeedPreviewLeaders()
        {
            previewLeaders.Clear();
            previewLeaders.Add(new LeaderBotView { Id = "preview_bee", Name = I18n.T("小蜜", "Honey"), Role = I18n.T("全能私人助理总管", "Personal assistant"), ConversationId = "preview_conv_bee" });
            previewLeaders.Add(new LeaderBotView { Id = "preview_doc", Name = I18n.T("公文台账总管", "Office editor"), Role = I18n.T("通知纪要与表格精排", "Documents and spreadsheets"), ConversationId = "preview_conv_doc" });
            previewLeaders.Add(new LeaderBotView { Id = "preview_fin", Name = I18n.T("财务对账总管", "Reconciliation"), Role = I18n.T("流水核销与差额排查", "Checking statements"), ConversationId = "preview_conv_fin" });
            previewLeaders.Add(new LeaderBotView { Id = "preview_rad", Name = I18n.T("爆款选题总管", "Topic scout"), Role = I18n.T("热题拆解与种草初稿", "Ideas and social copy"), ConversationId = "preview_conv_rad" });

            List<AssistantMessageView> sample = new List<AssistantMessageView>();
            sample.Add(new AssistantMessageView
            {
                Id = "sample_u1", ConversationId = "preview_conv_bee", BotId = "preview_bee",
                Role = "user", Status = "done", CreatedAt = "09:42",
                Text = I18n.T("小蜜，把这份四季度暖茶销量记录整理成一页能直接发群里的简报，顺便帮我记个下午三点核对原料的待办。", "Honey, make a one-page summary of Q4 tea sales and add a to-do to check supplies at 3 pm.")
            });
            AssistantMessageView a1 = new AssistantMessageView
            {
                Id = "sample_a1", ConversationId = "preview_conv_bee", BotId = "preview_bee",
                Role = "assistant", Status = "done", CreatedAt = "09:42",
                Text = I18n.T("### 四季度暖茶简报整理好啦\n重点数字已经帮你提炼清楚：\n1. 本季共卖出 **8,000 杯**（乌龙茶 `4,800` 杯、桂花奶盖 `3,200` 杯），好评率 **98.5%**。\n2. 下午 3 点的原料核对待办已记进桌面清单，到点我提醒你。\n- 完整排版文档放在下面，点一下就能直接打开查看。", "### Q4 tea sales\nHere are the highlights.\n1. We sold **8,000 cups** this quarter. That includes `4,800` oolong teas and `3,200` osmanthus milk teas. **98.5%** of reviews were positive.\n2. I added the 3 pm inventory check to your to-do list.\n- Open the full report below.")
            };
            a1.ArtifactTitles.Add(I18n.T("Q4 暖茶销量复盘简报.docx", "Q4 tea sales.docx"));
            a1.ArtifactPaths.Add(I18n.T("Q4_暖茶销量复盘简报.docx", "Q4_tea_sales.docx"));
            sample.Add(a1);
            sample.Add(new AssistantMessageView
            {
                Id = "sample_u2", ConversationId = "preview_conv_bee", BotId = "preview_bee",
                Role = "user", Status = "done", CreatedAt = "09:45",
                Text = I18n.T("太顺手了！再顺手帮我把公文台账总管派去右边缘探头值班吧。", "Great! Can you send the office editor to the right edge?")
            });
            sample.Add(new AssistantMessageView
            {
                Id = "sample_a2", ConversationId = "preview_conv_bee", BotId = "preview_bee",
                Role = "assistant", Status = "done", CreatedAt = "09:45",
                Text = I18n.T("没问题～点上面「派去边缘」，或者直接按住左侧头像拖出窗口，就能立刻安排任何一位总管去屏幕边缘打横探头值班啦！", "Click Dock above, or drag an assistant's portrait out to the edge of the screen.")
            });
            chatCache["preview_conv_bee"] = sample;

            SeedPreviewA2AData();
            if (hiveEngine == null)
                SeedPreviewMarketItems();
        }

        void SeedPreviewMarketItems()
        {
            if (officialMarketItems.Count > 0) return;
            officialMarketItems.Add(new OfficialMarketItem
            {
                Id = "off_preview_1", Name = I18n.T("晨间情报简报官", "Morning brief"), ProfileId = "briefing", Kind = "strategy",
                Pitch = I18n.T("远程服务 + 分钟事件源；拉事件免卡，晨间汇总推送", "Gather events and prepare a morning digest.")
            });
            officialMarketItems.Add(new OfficialMarketItem
            {
                Id = "off_preview_2", Name = I18n.T("线上巡检守护宠", "Service monitor"), ProfileId = "ops", Kind = "strategy",
                Pitch = I18n.T("只读巡检，外发仍必卡；发现服务异常立刻预警", "Read-only checks. Sends require approval.")
            });
            officialMarketItems.Add(new OfficialMarketItem
            {
                Id = "off_preview_3", Name = I18n.T("公文台账总管", "Office editor"), ProfileId = "doc_studio", Kind = "playbook",
                Pitch = I18n.T("探路→清单→开工：将会议纪要与零碎表格精排成正式通知", "Turn meeting notes and tables into announcements.")
            });
            officialMarketItems.Add(new OfficialMarketItem
            {
                Id = "off_preview_4", Name = I18n.T("小红书爆文搭档", "RedNote writer"), ProfileId = "content", Kind = "playbook",
                Pitch = I18n.T("拆解爆款标题与正文节奏，按品牌口吻批量产出图文草稿", "Find strong headlines and draft posts in your brand voice.")
            });
            officialMarketItems.Add(new OfficialMarketItem
            {
                Id = "off_preview_5", Name = I18n.T("发票与流水核对宠", "Invoice checker"), ProfileId = "finance", Kind = "strategy",
                Pitch = I18n.T("自动比对订单流水、银行账单与发票台账，标出每一笔差额", "Flag mismatches between orders, statements and invoices.")
            });
            officialMarketItems.Add(new OfficialMarketItem
            {
                Id = "off_preview_6", Name = I18n.T("会议纪要与待办秘书", "Meeting notes"), ProfileId = "office", Kind = "strategy",
                Pitch = I18n.T("从语音记录或长文里提炼决议、负责人和截止日期，一键同步待办", "Extract decisions, owners and deadlines from transcripts or text.")
            });
        }

        void SeedPreviewA2AData()
        {
            a2aTeam = new TeamStateDto
            {
                Kind = "cabinet",
                TeamName = I18n.T("晨光茶社协作组", "Sunrise Tea Team"),
                MyName = I18n.T("我（小蜜）", "Me (Honey)"),
                InviteCode = "SUN-8429-TEA",
                PendingCount = 2
            };
            a2aTeam.Roster.Add(new TeamRosterItemDto { Id = "peer_me", Name = I18n.T("小蜜（本机）", "Honey (local)"), Role = I18n.T("全能私人助理总管", "Personal assistant"), IsCabinet = true, Busy = false });
            a2aTeam.Roster.Add(new TeamRosterItemDto { Id = "peer_lin", Name = I18n.T("小林的橘猫", "Lin's cat"), Role = I18n.T("小红书文案与视觉", "Social posts and visuals"), IsCabinet = false, Busy = false });
            a2aTeam.Roster.Add(new TeamRosterItemDto { Id = "peer_zhou", Name = I18n.T("周姐的柯基", "Zhou's corgi"), Role = I18n.T("门店流水与对账", "Sales and accounts"), IsCabinet = false, Busy = true });
            a2aTeam.JoinRequests.Add(new TeamJoinReqDto { Id = "jr_demo_1", Name = I18n.T("阿宁的垂耳兔", "Ning's bunny"), At = I18n.T("刚刚", "Just now") });
            a2aTeam.Handoffs.Add(new TeamHandoffItemDto
            {
                Id = "ho_demo_in", Dir = "in", PeerId = "peer_lin", PeerName = I18n.T("小林的橘猫", "Lin's cat"),
                Text = I18n.T("帮忙核对下周新品乌龙茶活动海报里的价格和促销日期", "Check the prices and dates on next week's oolong promotion."),
                Status = "pending", Risk = "", CreatedAt = "10:18"
            });
            a2aTeam.Handoffs.Add(new TeamHandoffItemDto
            {
                Id = "ho_demo_out", Dir = "out", PeerId = "peer_zhou", PeerName = I18n.T("周姐的柯基", "Zhou's corgi"),
                Text = I18n.T("整理本月原料采购发票汇总表", "Summarize this month's supplier invoices."),
                Status = "done", Result = I18n.T("已核完 36 笔，无差额", "36 transactions checked. No differences."), CreatedAt = "09:30"
            });

            a2aBoards.Clear();
            BoardSummaryDto b1 = new BoardSummaryDto { Id = "board_demo_1", Name = I18n.T("Q4 新品上线协同板", "Q4 product launch"), Role = "owner", HostName = I18n.T("我", "Me"), Members = 4, Unread = 2, LastSeq = 18 };
            BoardSummaryDto b2 = new BoardSummaryDto { Id = "board_demo_2", Name = I18n.T("每周复盘与排班板", "Weekly review and shifts"), Role = "member", HostName = I18n.T("周姐", "Zhou"), Members = 3, Unread = 0, LastSeq = 9 };
            a2aBoards.Add(b1);
            a2aBoards.Add(b2);
            a2aSelectedBoardId = b1.Id;
            a2aSelectedBoardDetail = new BoardDetailDto { Summary = b1, InviteLink = "BOARD-Q4-NEWTEA-918", WakesToday = 3, SpendMonthCny = 1.45 };
            a2aSelectedBoardDetail.Messages.Add(new BoardMessageDto { Id = "bm1", BoardId = b1.Id, Seq = 16, At = "09:50", AuthorName = I18n.T("周姐的柯基", "Zhou's corgi"), Text = I18n.T("原料成本已经核完，单杯毛利提升 4.2%。", "Ingredient costs checked. Gross margin per cup rose 4.2%.") });
            a2aSelectedBoardDetail.Messages.Add(new BoardMessageDto { Id = "bm2", BoardId = b1.Id, Seq = 17, At = "10:05", AuthorName = I18n.T("小林的橘猫", "Lin's cat"), Text = I18n.T("@小蜜 海报文案定稿放群里了，麻烦确认一下上架时间～", "@Honey The final poster is in the group. Can you confirm the launch time?") });
            a2aSelectedBoardDetail.Messages.Add(new BoardMessageDto { Id = "bm3", BoardId = b1.Id, Seq = 18, At = "10:12", AuthorName = I18n.T("小蜜", "Honey"), Text = I18n.T("收到！我这就核对排期并同步给老板确认。", "Got it. I'll check the schedule and ask for confirmation.") });

            a2aIdentity = new DelegationIdentityDto
            {
                OwnerId = "owner_local",
                DeviceId = "dev_win_01",
                Fingerprint = "8A4F-29C1-E704-5B2D",
                ShareCardText = I18n.T("CAPY-NAMECARD\nowner=我的桌宠小蜜\nfingerprint=8A4F-29C1-E704-5B2D", "CAPY-NAMECARD\nowner=Honey\nfingerprint=8A4F-29C1-E704-5B2D")
            };
            a2aLanListening = true;
            a2aLanPort = 47777;
            a2aPeers.Clear();
            a2aPeers.Add(new DelegationPeerDto { Fingerprint = "3C9E-114A-9D82-6F01", DisplayName = I18n.T("陈工的蓝狐", "Chen's fox"), Note = I18n.T("跨城设计外援 · 擅长海报与排版", "Remote design · Posters and layouts") });
            a2aPeers.Add(new DelegationPeerDto { Fingerprint = "7B12-88F0-4E31-A9C5", DisplayName = I18n.T("林顾问的熊猫", "Lin's panda"), Note = I18n.T("法务合同审阅搭档", "Contract reviews") });

            a2aLeases.Clear();
            a2aLeases.Add(new DelegationLeaseDto
            {
                Id = "lease_demo_1", Role = "requester", PeerName = I18n.T("陈工的蓝狐", "Chen's fox"), PeerFingerprint = "3C9E-114A-9D82-6F01",
                Objective = I18n.T("按冬日暖茶配色做 3 张新品主图草稿", "Draft three product images in our winter colors."), Active = true, ExecutionStatus = "running",
                MaxSpendYuan = 3.0, ExpiresAt = I18n.T("剩余 10 小时", "10 hours left"), ReceiptSummary = I18n.T("已完成第 2 张初稿，正在精修字体", "Two drafts done. Refining the type.")
            });
            a2aLeases.Add(new DelegationLeaseDto
            {
                Id = "lease_demo_2", Role = "grantor", PeerName = I18n.T("林顾问的熊猫", "Lin's panda"), PeerFingerprint = "7B12-88F0-4E31-A9C5",
                Objective = I18n.T("整理季度供应商续签清单与到期提醒", "List suppliers due for renewal this quarter."), Active = false, ExecutionStatus = "completed",
                MaxSpendYuan = 1.5, ExpiresAt = I18n.T("已完成", "Done"), ReceiptSummary = I18n.T("已回传 12 家供应商到期表，无遗漏", "All 12 supplier deadlines returned."), ReceiptStatus = "ok"
            });

            a2aBrowser = new BrowserStatusDto { Enabled = true };
            a2aBrowser.AllowedHosts.Add("creator.xiaohongshu.com");
            a2aBrowser.AllowedHosts.Add("creator.douyin.com");

            a2aGoals.Clear();
            a2aGoals.Add(new GoalItemDto { Id = "goal_demo_1", Title = I18n.T("每周追踪同城暖饮热榜并产出选题库", "Track local tea trends and suggest topics weekly."), Status = "active", StatusText = I18n.T("进行中", "In progress"), ScheduleText = I18n.T("每周一、四 09:00", "Mon, Thu 09:00"), SpentYuan = 1.20, BudgetYuan = 10.00, Runs = 6 });
            a2aGoals.Add(new GoalItemDto { Id = "goal_demo_2", Title = I18n.T("月底自动整理各平台对账差异表", "Summarize reconciliation differences by platform."), Status = "blocked", StatusText = I18n.T("需要处理", "Needs attention"), ScheduleText = I18n.T("每月 28 日 18:00", "Monthly on the 28th at 18:00"), SpentYuan = 0.45, BudgetYuan = 5.00, Runs = 2 });
            a2aGoalsUsedYuan = 1.65;
            a2aGoalsBudgetYuan = 15.00;

            a2aRoutines.Clear();
            a2aRoutines.Add(new RoutineItemDto { Id = "rt_demo_1", Title = I18n.T("早九点汇总昨日店铺好评与待办", "Review yesterday's feedback and to-dos."), ScheduleText = I18n.T("每天 09:00", "Daily 09:00"), Enabled = true });
            a2aRoutines.Add(new RoutineItemDto { Id = "rt_demo_2", Title = I18n.T("周五下午五点生成周报草稿", "Draft a weekly report."), ScheduleText = I18n.T("每周五 17:00", "Fri 17:00"), Enabled = true });
            a2aLayoutDirty = true;
        }

        int ComputeA2AUnreadCount()
        {
            int total = 0;
            if (a2aTeam != null)
            {
                if (a2aTeam.JoinRequests != null) total += a2aTeam.JoinRequests.Count;
                if (a2aTeam.Handoffs != null)
                {
                    for (int i = 0; i < a2aTeam.Handoffs.Count; i++)
                    {
                        TeamHandoffItemDto h = a2aTeam.Handoffs[i];
                        if (h != null && string.Equals(h.Dir, "in", StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(h.Status, "pending", StringComparison.OrdinalIgnoreCase))
                            total++;
                    }
                }
            }
            for (int i = 0; i < a2aBoards.Count; i++)
                if (a2aBoards[i] != null && a2aBoards[i].Unread > 0) total += a2aBoards[i].Unread;
            for (int i = 0; i < a2aLeases.Count; i++)
            {
                DelegationLeaseDto l = a2aLeases[i];
                if (l != null && l.Active) total++;
            }
            return total;
        }

        public void OpenA2ATab(string sectionHint)
        {
            recordingHotkey = -1;
            activeTab = 4;
            hoveredId = -1;
            pressedId = -1;
            ApplyPaletteForMode(settings.ThemeMode);
            RebuildLayout(uiScale);
            RefreshA2AState();
            ShowAndFocus();

            int targetSec = 0;
            if (!string.IsNullOrWhiteSpace(sectionHint))
            {
                string h = sectionHint.Trim().ToLowerInvariant();
                if (h.Contains("board")) targetSec = 1;
                else if (h.Contains("deleg")) targetSec = 2;
                else if (h.Contains("goal") || h.Contains("routine") || h.Contains("browser")) targetSec = 3;
            }
            ScrollA2AToSection(targetSec, false);
            Invalidate();
        }

        public void RefreshA2AState()
        {
            if (IsDisposed) return;
            if (hiveEngine == null || !hiveEngine.IsReady)
            {
                a2aLayoutDirty = true;
                if (Visible) Invalidate();
                return;
            }
            if (a2aRefreshing) { pendingTeamUpdate = true; return; }
            a2aRefreshing = true;

            int remaining = 6;
            // 六组结果可能相继到达。合并相邻的刷新，慢请求也能逐步显示。
            Action markOne = delegate
            {
                a2aLayoutDirty = true;
                if (Visible && !refreshTeamTimer.Enabled) refreshTeamTimer.Start();
                if (--remaining != 0) return;
                a2aRefreshing = false;
                lastTeamLoaded = clock.ElapsedMilliseconds;
                if (pendingTeamUpdate)
                {
                    pendingTeamUpdate = false;
                    RefreshA2AState();
                }
            };

            hiveEngine.GetTeamStateAsync(delegate(TeamStateDto ts)
            {
                RunOnUi(delegate
                {
                    if (ts != null) a2aTeam = ts;
                    markOne();
                });
            });

            hiveEngine.ListBoardsAsync(delegate(List<BoardSummaryDto> boards)
            {
                RunOnUi(delegate
                {
                    a2aBoards.Clear();
                    if (boards != null) a2aBoards.AddRange(boards);
                    bool selExists = false;
                    for (int i = 0; i < a2aBoards.Count; i++)
                        if (a2aBoards[i].Id == a2aSelectedBoardId) { selExists = true; break; }
                    if (!selExists)
                    {
                        a2aSelectedBoardId = a2aBoards.Count > 0 ? a2aBoards[0].Id : "";
                        a2aSelectedBoardDetail = null;
                    }
                    if (!string.IsNullOrEmpty(a2aSelectedBoardId))
                    {
                        LoadSelectedBoard(a2aSelectedBoardId, false);
                    }
                    markOne();
                });
            });

            hiveEngine.GetDelegationIdentityAsync(delegate(DelegationIdentityDto id)
            {
                RunOnUi(delegate
                {
                    if (id != null) a2aIdentity = id;
                    hiveEngine.ListDelegationPeersAsync(delegate(List<DelegationPeerDto> peers)
                    {
                        RunOnUi(delegate
                        {
                            a2aPeers.Clear();
                            if (peers != null) a2aPeers.AddRange(peers);
                            hiveEngine.ListDelegationLeasesAsync(delegate(List<DelegationLeaseDto> leases)
                            {
                                RunOnUi(delegate
                                {
                                    a2aLeases.Clear();
                                    if (leases != null) a2aLeases.AddRange(leases);
                                    markOne();
                                });
                            });
                        });
                    });
                });
            });

            hiveEngine.ListGoalsAsync(delegate(List<GoalItemDto> goals, double used, double budget)
            {
                RunOnUi(delegate
                {
                    a2aGoals.Clear();
                    if (goals != null) a2aGoals.AddRange(goals);
                    a2aGoalsUsedYuan = used;
                    a2aGoalsBudgetYuan = budget;
                    markOne();
                });
            });

            LeaderBotView selLb = GetSelectedLeader();
            string botId = selLb != null ? selLb.Id : "";
            hiveEngine.ListRoutinesAsync(botId, delegate(List<RoutineItemDto> rts)
            {
                RunOnUi(delegate
                {
                    a2aRoutines.Clear();
                    if (rts != null) a2aRoutines.AddRange(rts);
                    markOne();
                });
            });

            hiveEngine.GetBrowserStatusAsync(botId, delegate(BrowserStatusDto bs)
            {
                RunOnUi(delegate
                {
                    if (bs != null) a2aBrowser = bs;
                    markOne();
                });
            });
        }

        void OnHiveTeamStateUpdated(TeamStateDto ts)
        {
            RunOnUi(delegate
            {
                if (ts != null) a2aTeam = ts;
                a2aLayoutDirty = true;
                if (Visible) { Invalidate(rSidebar); if (activeTab == 4) Invalidate(); }
            });
        }

        void OnHiveBoardUpdated(string boardId)
        {
            RunOnUi(delegate { RefreshA2AState(); });
        }

        void OnHiveDelegationUpdated(string reason)
        {
            RunOnUi(delegate { RefreshA2AState(); });
        }

        void OnHiveGoalUpdated(GoalItemDto goal)
        {
            RunOnUi(delegate { RefreshA2AState(); });
        }

        // ==================== PUBLIC COMPATIBILITY & CONTROL API ====================

        public void ApplyPaletteForMode(int themeMode)
        {
            pal = WarmPalette.CreateForMode(themeMode);
            StyleChildControls();
            Invalidate(true);
        }

        public void ApplyTheme(bool dark) { ApplyPaletteForMode(settings.ThemeMode); }

        public void SelectTab(int tabIndex)
        {
            DismissChatSelectBox();
            int mapped = MapLegacyTabIndex(tabIndex);
            if (activeTab == 3 && mapped != 3) MaskKey();
            activeTab = mapped;
            recordingHotkey = -1;
            hoveredId = -1;
            pressedId = -1;
            if (tabIndex == 5) pendingPrefsSection = 3;
            else if (tabIndex == 6) pendingPrefsSection = 2;

            RebuildLayout(uiScale);
            if (activeTab == 0)
            {
                EnsureSelectedLeaderValid(true);
            }
            else if (activeTab == 1)
            {
                EnsureOfficialMarketLoaded(false);
            }
            else if (activeTab == 2)
            {
                EnsureDressTargetLeaderValid();
            }
            else if (activeTab == 3)
            {
                SyncInputsFromSettings();
                ScrollPrefsToSection(pendingPrefsSection, false);
            }
            else if (activeTab == 4 && !a2aRefreshing && clock.ElapsedMilliseconds - lastTeamLoaded > 800)
            {
                RefreshA2AState();
            }
            WakeAnimTimer();
            Invalidate();
        }

        static int MapLegacyTabIndex(int tabIndex)
        {
            if (tabIndex <= 0) return 0;
            if (tabIndex == 1) return 1;
            if (tabIndex == 2) return 2;
            if (tabIndex == 4) return 4;
            return 3; // 3, 5, 6 all map cleanly to Tab 3 (偏好设置)
        }

        public void SelectPetsSubView(int subView)
        {
            if (subView == 0)
            {
                dressSubView = 0;
                SelectTab(2);
            }
            else if (subView == 2)
            {
                SelectTab(1);
            }
            else
            {
                SelectTab(0);
            }
        }

        public void SetPetSubView(int view) { SelectPetsSubView(view); }

        public void SelectDressSubView(int subView)
        {
            dressSubView = (int)MathUtil.Clamp(subView, 0, 2);
            hoveredId = -1;
            if (activeTab != 2) activeTab = 2;
            RebuildLayout(uiScale);
            WakeAnimTimer();
            Invalidate();
        }

        public void SelectDailySubTab(int subTab)
        {
            // Legacy AI sub-tabs: 0=助理与日常 -> section 2 (日常与陪伴), 1=模型 -> section 0 (大模型), 2=语音 -> section 1 (语音)
            if (subTab == 1) pendingPrefsSection = 0;
            else if (subTab == 2) pendingPrefsSection = 1;
            else pendingPrefsSection = 2;
            activeTab = 3;
            RebuildLayout(uiScale);
            SyncInputsFromSettings();
            ScrollPrefsToSection(pendingPrefsSection, false);
            WakeAnimTimer();
            Invalidate();
        }

        public void SetAiSubTab(int sub) { SelectDailySubTab(sub); }

        public void OpenAiTab()
        {
            pendingPrefsSection = 0;
            activeTab = 3;
            recordingHotkey = -1;
            RebuildLayout(uiScale);
            SyncFromSettings();
            ScrollPrefsToSection(0, false);
            ShowNearCursor();
        }

        public void RefreshLeadersUi()
        {
            RunOnUi(delegate
            {
                RefreshAssistantStatus();
                EnsureSelectedLeaderValid(activeTab == 0 && Visible);
                if (activeTab == 0) Invalidate();
            });
        }

        public void UpdateStealthStatus(bool ok)
        {
            stealthReady = ok;
            if (Visible && activeTab == 3) prefsCanvas.Invalidate();
        }

        public void UpdateHotkeyStatus(bool[] statuses)
        {
            if (statuses == null) return;
            for (int i = 0; i < HotkeySet.Count && i < statuses.Length; i++) hotkeyOk[i] = statuses[i];
            if (Visible && activeTab == 3) prefsCanvas.Invalidate();
        }

        internal void SyncPetSize()
        {
            petSizeSlider.Configure(settings.PetSizeAdjust, petLibrary.FindById(settings.ActivePetId), uiScale, pal);
            bubbleSizeSlider.Configure(settings.BubbleSizeAdjust, null, uiScale, pal);
        }

        public void SyncFromSettings()
        {
            ApplyPaletteForMode(settings.ThemeMode);
            SyncInputsFromSettings();
            Invalidate(true);
        }

        public void ShowNearCursor()
        {
            recordingHotkey = -1;
            ApplyPaletteForMode(settings.ThemeMode);
            float dpi = DetectWindowDpi();
            int openW = (userResized && WindowState == FormWindowState.Normal) ? Math.Max((int)Math.Round(980 * dpi), winW) : 0;
            int openH = (userResized && WindowState == FormWindowState.Normal) ? Math.Max((int)Math.Round(640 * dpi), winH) : 0;
            RebuildLayout(dpi, openW, openH);
            SyncInputsFromSettings();
            if (activeTab == 0) EnsureSelectedLeaderValid(true);
            else if (activeTab == 1) EnsureOfficialMarketLoaded(false);

            if (WindowState != FormWindowState.Maximized)
                ClampNormalWindowToWorkingArea(Cursor.Position, true);

            stageBrain.Reset(rStagePlay.Width * 0.5, rStagePlay.Height - S(42), clock.Elapsed.TotalSeconds);
            lastAnimTick = clock.Elapsed.TotalSeconds;
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            if (WindowState == FormWindowState.Normal) ClampNormalWindowToWorkingArea(Cursor.Position, false);
            WakeAnimTimer();
            Activate();
        }

        public void ShowAndFocus()
        {
            ShowNearCursor();
            BringToFront();
            Win32Ui.TrySetForegroundWindow(Handle);
            if (activeTab == 0 && chatInput.Visible) chatInput.Focus();
        }

        public void OpenForLeader(string botId)
        {
            recordingHotkey = -1;
            activeTab = 0;
            hoveredId = -1;
            pressedId = -1;
            ApplyPaletteForMode(settings.ThemeMode);

            if (!Visible)
            {
                float dpi = DetectWindowDpi();
                int openW = (userResized && WindowState == FormWindowState.Normal) ? Math.Max((int)Math.Round(980 * dpi), winW) : 0;
                int openH = (userResized && WindowState == FormWindowState.Normal) ? Math.Max((int)Math.Round(640 * dpi), winH) : 0;
                RebuildLayout(dpi, openW, openH);
                SyncInputsFromSettings();
                if (WindowState != FormWindowState.Maximized)
                    ClampNormalWindowToWorkingArea(Cursor.Position, true);
                stageBrain.Reset(rStagePlay.Width * 0.5, rStagePlay.Height - S(42), clock.Elapsed.TotalSeconds);
                lastAnimTick = clock.Elapsed.TotalSeconds;
                Show();
            }
            else
            {
                RebuildLayout(uiScale);
                if (WindowState == FormWindowState.Normal && IsWindowOnAnyScreen())
                    ClampNormalWindowToWorkingArea(new Point(Left + Width / 2, Top + Height / 2), false);
            }

            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Normal;

            EnsureSelectedLeaderValid(false);
            if (!string.IsNullOrEmpty(botId))
            {
                List<LeaderBotView> list = GetDisplayLeaders();
                bool found = false;
                for (int i = 0; i < list.Count; i++)
                    if (list[i].Id == botId) { found = true; break; }
                if (found) SelectLeaderById(botId);
                else EnsureSelectedLeaderValid(true);
            }
            else
            {
                EnsureSelectedLeaderValid(true);
            }
            UpdateChatInputPlaceholder();
            ScrollRosterToSelectedLeader();

            WakeAnimTimer();
            Invalidate(true);
            Activate();
            BringToFront();
            Win32Ui.TrySetForegroundWindow(Handle);
            if (chatInput.Visible) chatInput.Focus();
        }

        bool IsWindowOnAnyScreen()
        {
            Rectangle cur = new Rectangle(Location, Size);
            Screen[] all = Screen.AllScreens;
            for (int i = 0; i < all.Length; i++)
                if (all[i].Bounds.IntersectsWith(cur)) return true;
            return false;
        }

        void ClampNormalWindowToWorkingArea(Point anchorScreenPt, bool recenter)
        {
            if (WindowState != FormWindowState.Normal) return;
            Rectangle wa = Screen.FromPoint(anchorScreenPt).WorkingArea;
            int marginX = Math.Max(12, S(14));
            int marginTop = Math.Max(10, S(12));
            int marginBot = Math.Max(14, S(14));

            int maxW = Math.Max(600, wa.Width - marginX * 2);
            int maxH = Math.Max(480, wa.Height - marginTop - marginBot);
            int clampedW = Math.Min(winW, maxW);
            int clampedH = Math.Min(winH, maxH);
            if (clampedW != winW || clampedH != winH)
                RebuildLayout(uiScale, clampedW, clampedH);

            int curW = Math.Max(1, Width);
            int curH = Math.Max(1, Height);
            int x = recenter ? (wa.Left + (wa.Width - curW) / 2) : Location.X;
            int y = recenter ? (wa.Top + (wa.Height - marginBot - curH) / 2) : Location.Y;

            int minX = wa.Left + marginX;
            int maxX = Math.Max(minX, wa.Right - marginX - curW);
            int minY = wa.Top + marginTop;
            int maxY = Math.Max(minY, wa.Bottom - marginBot - curH);

            x = (int)MathUtil.Clamp(x, minX, maxX);
            y = (int)MathUtil.Clamp(y, minY, maxY);
            if (Location.X != x || Location.Y != y)
                Location = new Point(x, y);
        }

        public void ReleaseCachedResources()
        {
            if (Visible) return;
            petSizeSlider.ReleasePreview();
            // 工作台隐藏时已关闭自己的菜单，延后清理不能影响新打开的其他菜单。
            CancelLeaderDrag();
            DismissChatSelectBox();
            ReleaseStageResources();
            if (chatMeasureGfx != null) { chatMeasureGfx.Dispose(); chatMeasureGfx = null; }
            if (chatMeasureBmp != null) { chatMeasureBmp.Dispose(); chatMeasureBmp = null; }
            foreach (Bitmap b in petThumbs.Values) b.Dispose();
            petThumbs.Clear();
            if (brandAppIcon != null) { brandAppIcon.Dispose(); brandAppIcon = null; }
            brandAppIconLoaded = false;
        }

        public void CloseForQuit()
        {
            TactilePopupMenu.CloseActive();
            allowRealClose = true;
            animTimer.Stop();
            DetachWheelFilter();
            Close();
        }

        // Voice dictation bridge called by DesktopPet when Studio Tab 0 is active
        public void ToggleComposerVoiceDictation()
        {
            if (voiceEngine == null)
            {
                SetComposerHint(I18n.T("语音引擎尚未就绪", "Voice is not ready yet."), true);
                return;
            }
            if (voiceEngine.IsListening)
            {
                studioVoiceListening = false;
                voiceEngine.StopListening();
                Invalidate(rComposerCard);
            }
            else
            {
                studioVoiceListening = true;
                if (!voiceEngine.StartListening())
                {
                    studioVoiceListening = false;
                    SetComposerHint(I18n.T("未能打开麦克风或离线语音识别", "Cannot access the microphone or offline speech recognition."), true);
                }
                else
                {
                    SetComposerHint(settings.VoiceAutoSend && CaptureDraft() == null ? I18n.T("正在听，说完直接发送", "Listening · Sends when you finish") : I18n.T("正在听，说完可先核对", "Listening · Review before sending"), false);
                }
                Invalidate(rComposerCard);
            }
        }

        public void OnVoiceListeningChangedFromHost(bool listening)
        {
            if (IsDisposed) return;
            studioVoiceListening = listening;
            if (!listening && composerStatusHint.StartsWith(I18n.T("正在听", "Listening"), StringComparison.Ordinal))
                composerStatusHint = "";
            if (activeTab == 0) Invalidate(rComposerCard);
        }

        public void OnVoiceInterimFromHost(string text)
        {
            if (IsDisposed || string.IsNullOrWhiteSpace(text)) return;
            SetComposerHint(I18n.T("听到：", "Heard · ") + TruncateInline(text, 28), false);
        }

        public void OnVoiceFinalFromHost(string text)
        {
            if (IsDisposed) return;
            studioVoiceListening = false;
            if (!string.IsNullOrWhiteSpace(text))
            {
                string cur = chatInput.Text ?? "";
                chatInput.Text = string.IsNullOrWhiteSpace(cur) ? text.Trim() : (cur.TrimEnd() + " " + text.Trim());
                SyncChatInputScrollBars();
                chatInput.SelectionStart = chatInput.TextLength;
                chatInput.Focus();
                if (settings.VoiceAutoSend && string.IsNullOrWhiteSpace(cur) && AttachmentCount == 0 && !IsSelectedLeaderBusy())
                    SendCurrentChatMessage();
                else SetComposerHint(I18n.T("请核对听写内容，按 Enter 发送", "Check the text. Press Enter to send."), false);
            }
            if (activeTab == 0) Invalidate(rComposerCard);
        }

        public void OnVoiceErrorFromHost(string err)
        {
            if (IsDisposed) return;
            studioVoiceListening = false;
            SetComposerHint(string.IsNullOrWhiteSpace(err) ? I18n.T("语音识别遇到小问题", "Speech recognition failed.") : err, true);
        }

        public void RenderSnapshotToBitmap(Bitmap target, bool forceDark, float scale, int tabIndex)
        {
            DismissChatSelectBox();
            int mapped = MapLegacyTabIndex(tabIndex);
            if (activeTab == 3 && mapped != 3) MaskKey();
            activeTab = mapped;
            recordingHotkey = -1;
            if (tabIndex == 5) pendingPrefsSection = 3;
            else if (tabIndex == 6) pendingPrefsSection = 2;

            ApplyPaletteForMode(settings.ThemeMode);
            float clampedSc = (float)MathUtil.Clamp(scale, 1.0, 2.5);
            realDpi = clampedSc;
            int customW = (target != null && target.Width > 8) ? target.Width : (int)Math.Round(BaseWidth * clampedSc);
            int customH = (target != null && target.Height > 8) ? target.Height : (int)Math.Round(BaseHeight * clampedSc);
            RebuildLayout(clampedSc, customW, customH);
            SyncInputsFromSettings();
            if (activeTab == 0)
            {
                EnsureSelectedLeaderValid(false);
                chatLayoutDirty = true;
            }
            else if (activeTab == 2)
            {
                EnsureDressTargetLeaderValid();
            }
            else if (activeTab == 3)
            {
                ScrollPrefsToSection(pendingPrefsSection, false);
            }
            else if (activeTab == 4)
            {
                a2aLayoutDirty = true;
            }

            stageBrain.Reset(rStagePlay.Width * 0.5, rStagePlay.Height - S(42), 1.0);
            if (target == null || target.Width <= 4 || target.Height <= 4) return;

            using (Graphics g = Graphics.FromImage(target))
            {
                Rectangle fullR = new Rectangle(0, 0, target.Width, target.Height);
                PaintWindow(g, fullR, fullR, true);
                if (activeTab == 1)
                    PaintChildControlSnapshot(g, tbMarketSearch);
                else if (activeTab == 2 && dressSubView == 2)
                    RenderViewportSnapshot(g, workshopViewport, workshopCanvas, PaintWorkshopCanvasCore);
                else if (activeTab == 3)
                    RenderViewportSnapshot(g, prefsViewport, prefsCanvas, PaintPrefsCanvasCore);
            }
        }

        bool IsPrefsAdvancedControl(Control c)
        {
            return c == btnSaveVoice || c == btnSaveImage || c == lblUrl || c == tbUrl || c == lblMod || c == tbModel
                || c == lblImgKey || c == tbImgKey || c == lblImgSection || c == lblImg || c == tbImgUrl || c == lblImgMod || c == tbImgModel
                || c == lblVoiceCloudTitle || c == lblVoiceCloudUrl || c == tbVoiceCloudUrl
                || c == lblVoiceCloudAsr || c == tbVoiceCloudAsr || c == lblVoiceCloudTts || c == tbVoiceCloudTts
                || c == lblVoiceCloudVoice || c == tbVoiceCloudVoice || c == lblVoiceCloudKey || c == tbVoiceCloudKey;
        }

        void RenderViewportSnapshot(Graphics g, Panel viewport, Panel canvas, Action<Graphics> paintCanvas)
        {
            if (viewport == null || canvas == null || viewport.Width <= 2 || viewport.Height <= 2) return;
            GraphicsState saved = g.Save();
            g.SetClip(viewport.Bounds, CombineMode.Intersect);
            g.TranslateTransform(viewport.Left + canvas.Left, viewport.Top + canvas.Top);
            paintCanvas(g);
            for (int i = 0; i < canvas.Controls.Count; i++)
            {
                Control c = canvas.Controls[i];
                if (c == null) continue;
                if (canvas == prefsCanvas && !prefsAdvancedExpanded && IsPrefsAdvancedControl(c)) continue;
                int screenTop = canvas.Top + c.Top;
                if (screenTop + c.Height < -4 || screenTop > viewport.Height + 4) continue;
                PaintChildControlSnapshot(g, c);
            }
            g.Restore(saved);
        }

        void PaintChildControlSnapshot(Graphics g, Control c)
        {
            GraphicsState st = g.Save();
            g.TextRenderingHint = UiFonts.Rendering;
            g.TranslateTransform(c.Left, c.Top);
            Rectangle r = new Rectangle(0, 0, c.Width, c.Height);

            Label lbl = c as Label;
            if (lbl != null)
            {
                bool multiLine = (lbl == lblKeyFoot || lbl == lblVoiceHint || lbl == lblAiTip) && r.Height >= S(28);
                StringFormat sf = multiLine ? sfWrap : (lbl.TextAlign == ContentAlignment.MiddleRight ? sfRight : sfLeft);
                using (SolidBrush br = new SolidBrush(lbl.ForeColor))
                    g.DrawString(lbl.Text ?? "", lbl.Font ?? fSmall, br, r, sf);
                g.Restore(st);
                return;
            }

            PillButton pb = c as PillButton;
            if (pb != null)
            {
                if (pb.Variant == PillVariant.Ghost)
                    DrawGhostBtn(g, r, pb.Text ?? "", false, false);
                else if (pb.Variant == PillVariant.Tag)
                {
                    Rectangle tr = new Rectangle(1, 0, Math.Max(4, r.Width - 2), Math.Max(4, r.Height - 2));
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(tr, pb.CornerRadius))
                    {
                        using (SolidBrush br = new SolidBrush(pal.SurfaceWell)) g.FillPath(br, gp);
                        using (Pen bp = new Pen(Color.FromArgb(120, pal.Hairline), 0.9f)) g.DrawPath(bp, gp);
                    }
                    using (SolidBrush tb = new SolidBrush(pal.SubText))
                        g.DrawString(pb.Text ?? "", pb.Font ?? fSmall, tb, tr, sfCenter);
                }
                else
                {
                    bool prim = (pb.Variant == PillVariant.Primary);
                    Rectangle brR = new Rectangle(1, 0, Math.Max(4, r.Width - 2), Math.Max(4, r.Height - 3));
                    UiPaint.FillTactileButton(g, brR, pb.CornerRadius, prim ? pb.AccentColor : pal.Surface, prim ? Color.Transparent : pal.Hairline, prim, false, false);
                    using (SolidBrush tb = new SolidBrush(prim ? pal.PrimaryText : pal.Text))
                        g.DrawString(pb.Text ?? "", pb.Font ?? fNav, tb, brR, sfCenter);
                }
                g.Restore(st);
                return;
            }

            RoundSegmented seg = c as RoundSegmented;
            if (seg != null)
            {
                UiPaint.DrawSegmentedTrack(g, r, seg.CornerRadius, seg.Labels, seg.SelectedIndex, -1, seg.Font ?? fSmall, seg.BoldFont ?? fNav, pal, sfCenter);
                g.Restore(st);
                return;
            }

            RoundDropdown dd = c as RoundDropdown;
            if (dd != null)
            {
                UiPaint.FillTactileInputWell(g, r, dd.CornerRadius, dd.FillColor, pal.Hairline, pal.Accent, false, false);
                string txt = (dd.SelectedIndex >= 0 && dd.SelectedIndex < dd.Items.Count) ? dd.Items[dd.SelectedIndex] : "";
                int padX = Math.Max(10, r.Height / 3);
                using (SolidBrush tb = new SolidBrush(pal.Text))
                    g.DrawString(txt, dd.Font ?? fBody, tb, new RectangleF(padX, 0, Math.Max(10, r.Width - padX - r.Height), r.Height), sfLeft);
                float cx = r.Width - r.Height * 0.52f, cy = r.Height * 0.5f, d = Math.Max(3.5f, r.Height * 0.13f);
                using (Pen pen = new Pen(pal.SubText, Math.Max(1.5f, r.Height * 0.05f)))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, new[] { new PointF(cx - d, cy - d * 0.45f), new PointF(cx, cy + d * 0.55f), new PointF(cx + d, cy - d * 0.45f) });
                }
                g.Restore(st);
                return;
            }

            RoundInputBox ib = c as RoundInputBox;
            if (ib != null)
            {
                UiPaint.FillTactileInputWell(g, r, ib.CornerRadius, ib.FillColor, pal.Hairline, pal.Accent, false, false);
                string raw = ib.RealText;
                bool isPh = string.IsNullOrEmpty(raw);
                string shown = isPh ? ib.PlaceholderText : (ib.UsePasswordChar ? new string('•', Math.Min(18, raw.Length)) : raw);
                Rectangle textR = new Rectangle(ib.PadX, ib.Multiline ? ib.PadY : 0, Math.Max(10, r.Width - ib.PadX * 2), ib.Multiline ? Math.Max(10, r.Height - ib.PadY * 2) : r.Height);
                using (SolidBrush tb = new SolidBrush(isPh ? pal.Muted : pal.Text))
                    g.DrawString(shown ?? "", ib.Font ?? fBody, tb, textR, ib.Multiline ? sfWrap : sfLeft);
                g.Restore(st);
                return;
            }
            g.Restore(st);
        }

        // ==================== CHILD CONTROLS CONSTRUCTION ====================

        void UpdateChatInputPlaceholder()
        {
            LeaderBotView lb = GetSelectedLeader();
            string who = lb != null ? lb.Name : I18n.T("小蜜", "Honey");
            chatInput.PlaceholderText = I18n.T("给", "Message ") + TruncateInline(who, 9) + I18n.T("发消息，或粘贴截图、拖入文件", ", paste a screenshot or drop a file");
        }

        void SyncComposerInputStyle()
        {
            chatInput.BackColor = pal.Surface;
            chatInput.ForeColor = pal.Text;
            chatInput.PlaceholderColor = pal.Muted;
            UpdateChatInputPlaceholder();
        }

        void SyncChatInputScrollBars()
        {
            if (syncingChatInputScroll || chatInput.IsDisposed) return;
            syncingChatInputScroll = true;
            try
            {
                if (!rComposerInputWell.IsEmpty)
                    chatInput.Height = UiFonts.WholeRows(chatInput, rComposerInputWell.Height - S(8) * 2);
                chatInput.SyncEditorScrollBar(chatInput.GetVisualLineCount() >= 4);
            }
            finally { syncingChatInputScroll = false; }
        }

        void BuildChatComposerControl()
        {
            chatInput.BorderStyle = BorderStyle.None;
            chatInput.Multiline = true;
            chatInput.AcceptsReturn = true;
            chatInput.WordWrap = true;
            chatInput.ScrollBars = ScrollBars.None;
            chatInput.KeyDown += OnChatInputKeyDown;
            chatInput.TextChanged += delegate
            {
                submitLabel = reminders == null ? I18n.T("发送", "Send") : ReminderEngine.SubmitLabel(chatInput.Text);
                SyncChatInputScrollBars();
                if (activeTab == 0) Invalidate(rComposerCard);
            };
            chatInput.GotFocus += delegate
            {
                DismissChatSelectBox();
                SyncComposerInputStyle();
                if (activeTab == 0) Invalidate(rComposerCard);
            };
            chatInput.LostFocus += delegate
            {
                SyncComposerInputStyle();
                if (activeTab == 0) Invalidate(rComposerCard);
            };
            Controls.Add(chatInput);

            chatSelectBox.ReadOnly = true;
            chatSelectBox.Multiline = true;
            chatSelectBox.WordWrap = true;
            chatSelectBox.BorderStyle = BorderStyle.None;
            chatSelectBox.ScrollBars = ScrollBars.None;
            chatSelectBox.Visible = false;
            chatSelectBox.TabStop = false;
            chatSelectBox.HideSelection = false;
            chatSelectBox.ShortcutsEnabled = true;
            chatSelectBox.KeyDown += OnChatSelectBoxKeyDown;
            chatSelectBox.RequestTactileContextMenu += OnChatSelectBoxContextMenu;
            Controls.Add(chatSelectBox);
        }

        void BuildMarketControls()
        {
            tbMarketSearch.Visible = false;
            tbMarketSearch.InputTextChanged += delegate
            {
                if (activeTab == 1)
                {
                    marketOfficialScroll.Reset();
                    Invalidate();
                }
            };
            Controls.Add(tbMarketSearch);
        }

        const string PaintSampleZh = "一只圆滚滚的日系手绘小柴犬，戴着红色小围巾，手里捧着一颗小草莓";
        const string PaintSampleEn = "A round hand-drawn Shiba Inu in a little red scarf, holding a strawberry";
        const string PaintHintZh = "点上面灵感词可快速拼接，画图需在「偏好设置」里填好密钥";
        const string PaintHintEn = "Choose ideas above. Set up images in Preferences.";
        bool paintSampleEdited;

        void BuildWorkshopScrollPanel()
        {
            Win32Ui.EnableDoubleBuffer(workshopViewport);
            Win32Ui.EnableDoubleBuffer(workshopCanvas);
            workshopViewport.Visible = false;
            workshopViewport.AutoScroll = false;
            workshopCanvas.Paint += OnWorkshopCanvasPaint;
            workshopCanvas.MouseDown += OnWorkshopCanvasMouseDown;
            workshopCanvas.MouseMove += OnWorkshopCanvasMouseMove;
            workshopCanvas.MouseLeave += delegate
            {
                if (wsHoveredId != -1) { wsHoveredId = -1; workshopCanvas.Cursor = Cursors.Default; workshopCanvas.Invalidate(); }
            };
            workshopViewport.Controls.Add(workshopCanvas);
            Controls.Add(workshopViewport);

            btnWsOpenChat.Variant = PillVariant.Primary;
            btnWsOpenChat.Click += delegate
            {
                LeaderBotView target = GetDressTargetLeader();
                if (RequestOpenPetChat != null) RequestOpenPetChat(target == null ? "" : target.Id);
            };

            lblWsPaintSub.TextAlign = ContentAlignment.MiddleRight;

            tbPaintPrompt.Multiline = true;
            tbPaintPrompt.RealText = I18n.T(PaintSampleZh, PaintSampleEn);
            tbPaintPrompt.InputTextChanged += delegate { paintSampleEdited = true; };

            string[] tags = PaintIdeas();
            for (int i = 0; i < 5; i++)
            {
                PillButton tb = new PillButton { Text = tags[i], Variant = PillVariant.Tag };
                tb.Click += delegate
                {
                    string cur = tbPaintPrompt.RealText.Trim();
                    string tagVal = tb.Text;
                    paintSampleEdited = true;
                    if (!cur.Contains(tagVal))
                        tbPaintPrompt.RealText = string.IsNullOrEmpty(cur) ? tagVal : (cur + I18n.T("，", ", ") + tagVal);
                    tbPaintPrompt.FocusEnd();
                };
                wsTagBtns[i] = tb;
                workshopCanvas.Controls.Add(tb);
            }

            lblPaintStatus.Text = I18n.T(PaintHintZh, PaintHintEn);
            btnWsImport.Variant = PillVariant.Secondary;
            btnWsImport.Click += delegate { ImportLocalSpritePet(); };

            btnRunPaint.Variant = PillVariant.Primary;
            btnRunPaint.Click += OnRunAiPaintClick;

            workshopCanvas.Controls.AddRange(new Control[]
            {
                lblWsChatTitle, lblWsChatDesc, btnWsOpenChat,
                lblWsPaintTitle, lblWsPaintSub, tbPaintPrompt, lblPaintStatus, btnWsImport, btnRunPaint
            });
        }

        void WireSettingInput(RoundInputBox box, bool password, Action onEdited)
        {
            box.UsePasswordChar = password;
            box.InputTextChanged += delegate
            {
                if (syncingInputs) return;
                if (onEdited == null) MarkModelEdited();
                else onEdited();
            };
        }

        static string[] PaintIdeas()
        {
            return new[] { I18n.T("日系手绘", "Sketch"), I18n.T("奶油色", "Cream"), I18n.T("小皇冠", "Crown"), I18n.T("红围巾", "Scarf"), I18n.T("抱草莓", "Berry") };
        }

        void ApplyCaptions()
        {
            UpdateCostLabel();
            tbMarketSearch.PlaceholderText = I18n.T("搜索名称或专长…", "Find an assistant…");
            lblWsChatTitle.Text = I18n.T("聊一句，捏 3D 活体", "Create a 3D pet");
            lblWsChatDesc.Text = I18n.T("描述外形，自带追视、探头和挣扎动作", "Describe a look. It moves, too.");
            btnWsOpenChat.Text = I18n.T("去聊天捏宠", "Create in chat");
            lblWsPaintTitle.Text = I18n.T("让助理画一只", "Draw a pet");
            lblWsPaintSub.Text = I18n.T("一张图，尝试生成 9 个动作", "One sheet · up to 9 poses");
            tbPaintPrompt.PlaceholderText = I18n.T("描述你想画的桌宠，比如：圆滚滚的日系手绘小柴犬，戴红围巾…", "Describe your pet, like a round hand-drawn Shiba Inu with a red scarf…");
            btnWsImport.Text = I18n.T("导入图片抠图", "Import image");
            btnRunPaint.Text = I18n.T("开始画图", "Draw");
            lblAssistSafe.Text = I18n.T("部分操作需确认，删除等操作须长按", "Some actions require approval. Hold to confirm deletion.");
            lblProv.Text = I18n.T("服务商预设", "Provider");
            lblUrl.Text = I18n.T("接口地址", "Endpoint");
            tbUrl.PlaceholderText = "https://…/v1";
            lblMod.Text = I18n.T("模型名称", "Model");
            tbModel.PlaceholderText = I18n.T("填写模型名称", "Enter a model name");
            lblKey.Text = I18n.T("个人密钥", "API key");
            tbKey.PlaceholderText = I18n.T("粘贴模型服务商提供的密钥", "Paste your provider's API key");
            lblPers.Text = I18n.T("捏宠对话语气", "Pet design tone");
            segPersona.Labels = new[] { I18n.T("温暖治愈", "Warm"), I18n.T("干练直答", "Direct") };
            lblImgSection.Text = I18n.T("画图模型 · 选填", "Image model · Optional");
            lblImg.Text = I18n.T("画图地址", "Image endpoint");
            tbImgUrl.PlaceholderText = I18n.T("留空使用对话服务", "Blank uses chat endpoint");
            lblImgKey.Text = I18n.T("画图密钥（选填）", "Image API key");
            tbImgKey.PlaceholderText = I18n.T("与对话服务同地址时可留空", "Optional for the same endpoint");
            lblImgMod.Text = I18n.T("画图模型名", "Image model");
            tbImgModel.PlaceholderText = "Kwai-Kolors/Kolors";
            btnSaveImage.Text = I18n.T("保存画图设置", "Save image settings");
            lblVoiceAutoSpeak.Text = I18n.T("自动朗读回复", "Read replies aloud");
            segVoiceAutoSpeak.Labels = new[] { I18n.T("开启", "On"), I18n.T("关闭", "Off") };
            lblVoiceAutoSend.Text = I18n.T("说完如何处理", "After dictation");
            segVoiceAutoSend.Labels = new[] { I18n.T("先核对", "Review"), I18n.T("直接发", "Send") };
            lblVoicePick.Text = I18n.T("系统播报音色", "System voice");
            btnVoiceTest.Text = I18n.T("试听一句", "Preview");
            lblVoiceRate.Text = I18n.T("播报语速", "Speech rate");
            segVoiceRate.Labels = new[] { I18n.T("偏慢", "Slow"), I18n.T("标准", "Normal"), I18n.T("轻快", "Fast") };
            lblVoiceCloudTitle.Text = I18n.T("云端高精度语音 · 选填（如硅基流动）", "Cloud speech · Optional");
            lblVoiceCloudUrl.Text = I18n.T("云端语音地址", "Speech endpoint");
            tbVoiceCloudUrl.PlaceholderText = I18n.T("留空使用系统离线语音", "Blank uses offline speech");
            lblVoiceCloudAsr.Text = I18n.T("语音听写模型", "Dictation model");
            tbVoiceCloudAsr.PlaceholderText = "FunAudioLLM/SenseVoiceSmall";
            lblVoiceCloudTts.Text = I18n.T("云端朗读模型（选填）", "Read-aloud model");
            tbVoiceCloudTts.PlaceholderText = I18n.T("留空使用系统音色", "Blank uses system voice");
            lblVoiceCloudVoice.Text = I18n.T("云端语音音色（选填）", "Cloud voice");
            tbVoiceCloudVoice.PlaceholderText = I18n.T("填写服务商提供的音色名称", "Enter a voice from your provider");
            lblVoiceCloudKey.Text = I18n.T("语音密钥（选填）", "Speech API key");
            tbVoiceCloudKey.PlaceholderText = I18n.T("与对话服务同地址时可留空", "Optional for the same endpoint");
            btnSaveVoice.Text = I18n.T("保存语音设置", "Save speech settings");
            lblAlarmsTitle.Text = I18n.T("随手小闹钟", "Quick timers");
            btnAlm3.Text = I18n.T("3 分钟", "3 min");
            btnAlm10.Text = I18n.T("10 分钟", "10 min");
            btnAlm25.Text = I18n.T("25 分钟", "25 min");
            btnAlmClr.Text = I18n.T("管理", "Manage");
            btnInbox.Text = I18n.T("今日收集箱", "Inbox");
            btnAutoTasks.Text = I18n.T("自动任务", "Tasks");
            lblAlarmHint.Text = I18n.T("临时闹钟退出后失效。「稍后处理」会保留，重开时补提醒。", "Timers clear on exit. Later reminders survive a restart.");
            lblTodosTitle.Text = I18n.T("待办清单", "To-dos");
            btnClearDone.Text = I18n.T("清理已完成", "Clear done");
            tbTodo.PlaceholderText = I18n.T("写下一项待办，按回车添加…", "Add a to-do and press Enter…");
            btnAddTodo.Text = I18n.T("添加", "Add");
        }

        void BuildPrefsScrollPanel()
        {
            Win32Ui.EnableDoubleBuffer(prefsViewport);
            prefsViewport.Visible = false;
            prefsViewport.AutoScroll = false;
            prefsCanvas.Paint += OnPrefsCanvasPaint;
            prefsCanvas.MouseDown += OnPrefsCanvasMouseDown;
            prefsCanvas.MouseMove += OnPrefsCanvasMouseMove;
            prefsCanvas.MouseUp += OnPrefsCanvasMouseUp;
            prefsCanvas.MouseLeave += delegate
            {
                if (todoScroll.OnMouseLeave()) { WakeAnimTimer(); prefsCanvas.Invalidate(rTodoListCard); }
                if (prefsHoveredId != -1 || todoHoveredIdx != -1) { prefsHoveredId = -1; todoHoveredIdx = -1; todoHoveredDel = false; prefsCanvas.Cursor = Cursors.Default; prefsCanvas.Invalidate(); }
            };
            prefsViewport.Controls.Add(prefsCanvas);
            Controls.Add(prefsViewport);

            // Card 1: 大模型连接
            lblAssistStatus.Text = I18n.T("正在启动本地助手…", "Starting your assistant…"); lblAssistStatus.AutoEllipsis = true;
            lblAssistSafe.AutoEllipsis = true;
            lblAssistCost.Text = cachedCostReadout; lblAssistCost.TextAlign = ContentAlignment.MiddleRight; lblAssistCost.AutoEllipsis = true;

            foreach (AiProviderPreset p in AiProviderPreset.All) cbProvider.Items.Add(p.NameZh);
            cbProvider.SelectedIndexChanged += delegate { ChangeProvider(); };
            WireSettingInput(tbUrl, false, null);
            WireSettingInput(tbModel, false, null);
            WireSettingInput(tbKey, true, null);
            btnResetModel.Variant = PillVariant.Ghost;
            btnResetModel.Click += delegate { ResetOrDisconnect(); };

            btnToggleKeyVis.Text = I18n.T("显示", "Show");
            btnToggleKeyVis.Variant = PillVariant.Secondary;
            btnToggleKeyVis.Click += delegate
            {
                showApiKeyPlain = !showApiKeyPlain;
                tbKey.UsePasswordChar = !showApiKeyPlain;
                btnToggleKeyVis.Text = showApiKeyPlain ? I18n.T("隐藏", "Hide") : I18n.T("显示", "Show");
            };

            btnTestAi.Text = I18n.T("测试并启用", "Test & use");
            btnTestAi.Variant = PillVariant.Primary;
            btnTestAi.Click += delegate { TestAndApply(); };
            lblTestStatus.AutoEllipsis = true;
            lblPers.TextAlign = ContentAlignment.MiddleLeft;
            segPersona.SelectedIndexChanged += delegate { if (!syncingInputs) { settings.AiPersona = segPersona.SelectedIndex; NotifyChanged(); } };

            Action imageChanged = delegate { ExtraEdited(false); };
            WireSettingInput(tbImgUrl, false, imageChanged);
            WireSettingInput(tbImgKey, true, imageChanged);
            WireSettingInput(tbImgModel, false, imageChanged);
            btnSaveImage.Variant = PillVariant.Secondary;
            btnSaveImage.Click += delegate { SaveExtraService(false); };
            lblKeyFoot.Text = I18n.T("测试会向所选服务商发送一条简短请求，可能消耗少量额度。启用后，所有助手共用此模型。", "Testing sends a short request and may use credits. All assistants share this model.");

            // Card 2: 语音播报与听写
            lblVoiceAutoSpeak.TextAlign = ContentAlignment.MiddleLeft;
            segVoiceAutoSpeak.SelectedIndexChanged += delegate { if (!syncingInputs) { settings.VoiceAutoSpeak = (segVoiceAutoSpeak.SelectedIndex == 0); NotifyChanged(); } };

            lblVoiceAutoSend.TextAlign = ContentAlignment.MiddleLeft;
            segVoiceAutoSend.SelectedIndexChanged += delegate { if (!syncingInputs) { settings.VoiceAutoSend = (segVoiceAutoSend.SelectedIndex == 1); NotifyChanged(); } };

            installedVoices.Clear();
            installedVoices.Add("");
            cbVoiceName.Items.Clear();
            cbVoiceName.Items.Add(I18n.T("自动挑选中文音色", "Automatic voice"));
            if (!string.IsNullOrWhiteSpace(settings.VoiceName))
            {
                installedVoices.Add(settings.VoiceName);
                cbVoiceName.Items.Add(VoiceEngine.FriendlyVoiceName(settings.VoiceName));
            }
            cbVoiceName.SelectedIndexChanged += delegate
            {
                if (syncingInputs) return;
                int idx = cbVoiceName.SelectedIndex;
                settings.VoiceName = (idx > 0 && idx < installedVoices.Count) ? installedVoices[idx] : "";
                NotifyChanged();
            };

            btnVoiceTest.Variant = PillVariant.Secondary;
            btnVoiceTest.Click += delegate { if (voiceEngine != null) voiceEngine.Speak(I18n.T("你好呀，我是你的桌面私人助理，有事随时叫我哦！", "Hi, I'm your desktop assistant. Just ask when you need me.")); };

            lblVoiceRate.TextAlign = ContentAlignment.MiddleLeft;
            segVoiceRate.SelectedIndexChanged += delegate { if (!syncingInputs) { settings.VoiceRateIndex = segVoiceRate.SelectedIndex; NotifyChanged(); } };

            lblVoiceHint.Text = I18n.T("正在检测本机离线中文语音支持...", "Checking offline speech support…");

            Action voiceChanged = delegate { ExtraEdited(true); };
            WireSettingInput(tbVoiceCloudUrl, false, voiceChanged);
            WireSettingInput(tbVoiceCloudAsr, false, voiceChanged);
            WireSettingInput(tbVoiceCloudTts, false, voiceChanged);
            WireSettingInput(tbVoiceCloudVoice, false, voiceChanged);
            WireSettingInput(tbVoiceCloudKey, true, voiceChanged);
            btnSaveVoice.Variant = PillVariant.Secondary;
            btnSaveVoice.Click += delegate { SaveExtraService(true); };

            // Card 3: 日常闹钟与待办
            lblAlarmStatus.TextAlign = ContentAlignment.MiddleRight;
            btnAlmClr.Variant = PillVariant.Ghost;
            btnInbox.Variant = PillVariant.SoftAccent;
            btnInbox.Click += delegate { OpenInbox(selectedLeaderId); };
            btnAutoTasks.Variant = PillVariant.Secondary;
            btnAutoTasks.Click += delegate { ShowAutomaticTasks(selectedLeaderId); };
            btnAlm3.Click += delegate { if (reminders != null) reminders.AddAfterSeconds(180, I18n.T("3分钟到了~", "Three minutes are up!")); };
            btnAlm10.Click += delegate { if (reminders != null) reminders.AddAfterSeconds(600, I18n.T("10分钟提醒~", "Ten minutes are up!")); };
            btnAlm25.Click += delegate { if (reminders != null) reminders.AddAfterSeconds(1500, I18n.T("专注完成，歇会儿喝口水", "Focus complete. Take a water break.")); };
            btnAlmClr.Click += delegate { ShowAlarmMenu(); };

            btnClearDone.Variant = PillVariant.Ghost;
            btnClearDone.Click += delegate
            {
                if (reminders == null) return;
                int count = displayedTodos.FindAll(delegate(TodoItem t) { return t.Done; }).Count;
                if (count > 0 && TactileDialog.ShowConfirm(this, pal, uiScale, I18n.T("清理已完成的待办", "Clear completed to-dos"),
                    I18n.T("将从本机列表中移除 ", "Remove ") + count + I18n.T(" 条已完成的待办。未完成的待办会保留。", " completed to-dos from this PC? Open items will stay."),
                    I18n.T("清理已完成", "Clear done"), I18n.T("取消", "Cancel"), true)) reminders.ClearDoneTodos();
            };
            tbTodo.InputKeyDown += delegate(object s, KeyEventArgs ke) { if (ke.KeyCode == Keys.Enter) { ke.SuppressKeyPress = true; AddTodoFromInput(); } };
            btnAddTodo.Variant = PillVariant.Primary;
            btnAddTodo.Click += delegate { AddTodoFromInput(); };

            petSizeSlider.Committed += delegate(int value)
            {
                if (PetSizeChanged != null) PetSizeChanged(value);
                else { settings.PetSizeAdjust = value; NotifyChanged(); }
            };
            bubbleSizeSlider.Committed += delegate(int value)
            {
                if (BubbleSizeChanged != null) BubbleSizeChanged(value);
                else { settings.BubbleSizeAdjust = value; NotifyChanged(); }
            };
            prefsCanvas.Controls.AddRange(new Control[]
            {
                petSizeSlider, bubbleSizeSlider,
                lblAssistStatus, lblAssistSafe, lblAssistCost,
                lblProv, cbProvider, lblAiTip, lblUrl, tbUrl, lblMod, tbModel, lblKey, tbKey, btnToggleKeyVis, btnTestAi, lblTestStatus,
                lblPers, segPersona, btnResetModel, btnSaveImage, btnSaveVoice, lblImgKey, tbImgKey, lblImgSection, lblImg, tbImgUrl, lblImgMod, tbImgModel, lblKeyFoot,
                lblVoiceAutoSpeak, segVoiceAutoSpeak, lblVoiceAutoSend, segVoiceAutoSend,
                lblVoicePick, cbVoiceName, btnVoiceTest, lblVoiceRate, segVoiceRate, lblVoiceHint,
                lblVoiceCloudTitle, lblVoiceCloudUrl, tbVoiceCloudUrl, lblVoiceCloudAsr, tbVoiceCloudAsr,
                lblVoiceCloudTts, tbVoiceCloudTts, lblVoiceCloudVoice, tbVoiceCloudVoice, lblVoiceCloudKey, tbVoiceCloudKey,
                lblAlarmsTitle, lblAlarmStatus, btnAlm3, btnAlm10, btnAlm25, btnAlmClr, btnAutoTasks, btnInbox, lblAlarmHint,
                lblTodosTitle, btnClearDone, tbTodo, btnAddTodo
            });
        }

        void LoadVoicesOffThreadAsync()
        {
            if (voiceListLoading) return;
            voiceListLoading = true;
            string language = I18n.T("zh", "en");
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                string[] voices = new string[0];
                bool hasOfflineStt = false;
                try { voices = VoiceEngine.ListInstalledVoices() ?? new string[0]; } catch { }
                try { hasOfflineStt = VoiceEngine.HasRecognizer(language); } catch { }
                RunOnUi(delegate
                {
                    voiceListLoading = false;
                    if (language != I18n.T("zh", "en")) { LoadVoicesOffThreadAsync(); return; }
                    cachedInstalledVoices = voices;
                    syncingInputs = true;
                    installedVoices.Clear();
                    installedVoices.Add("");
                    cbVoiceName.Items.Clear();
                    cbVoiceName.Items.Add(I18n.T("自动挑选中文音色", "Automatic voice"));
                    for (int i = 0; i < voices.Length; i++)
                    {
                        if (string.IsNullOrWhiteSpace(voices[i])) continue;
                        installedVoices.Add(voices[i]);
                        cbVoiceName.Items.Add(VoiceEngine.FriendlyVoiceName(voices[i]));
                    }
                    int vIdx = 0;
                    if (!string.IsNullOrWhiteSpace(settings.VoiceName))
                    {
                        for (int i = 1; i < installedVoices.Count; i++)
                            if (string.Equals(installedVoices[i], settings.VoiceName, StringComparison.OrdinalIgnoreCase)) { vIdx = i; break; }
                    }
                    cbVoiceName.SetSelectedIndexSilent(vIdx);
                    syncingInputs = false;

                    offlineSpeech = hasOfflineStt;
                    UpdateSpeechHint();
                    if (Visible && activeTab == 3) prefsCanvas.Invalidate();
                });
            });
        }

        bool? offlineSpeech;
        void UpdateSpeechHint()
        {
            if (!offlineSpeech.HasValue) return;
            lblVoiceHint.Text = offlineSpeech.Value
                        ? I18n.T("本机支持离线中文语音，点击输入框旁的「语音」即可听写。", "Offline English is available. Click Voice beside the message box to dictate.")
                        : I18n.T("本机未装系统中文识别包：朗读仍免费可用，说话听写可在下方「高级配置」选填云端语音接口。", "Offline dictation unavailable. Install a speech pack or set up cloud speech under Advanced.");
        }

        // ==================== LIVE ENGINE, CHAT & SETTINGS SYNC ====================

        List<LeaderBotView> GetDisplayLeaders()
        {
            if (hiveEngine == null) return previewLeaders;
            if (paintDepth == 0) return hiveEngine.GetLeaders();
            return paintLeaders ?? (paintLeaders = hiveEngine.GetLeaders());
        }

        LeaderBotView GetSelectedLeader()
        {
            List<LeaderBotView> list = GetDisplayLeaders();
            if (list.Count == 0) return null;
            if (!string.IsNullOrEmpty(selectedLeaderId))
            {
                for (int i = 0; i < list.Count; i++)
                    if (list[i].Id == selectedLeaderId) return list[i];
            }
            return list[0];
        }

        int GetLeaderIndex(string botId)
        {
            List<LeaderBotView> list = GetDisplayLeaders();
            for (int i = 0; i < list.Count; i++)
                if (list[i].Id == botId) return i;
            return 0;
        }

        void EnsureSelectedLeaderValid(bool fetchHistory)
        {
            List<LeaderBotView> list = GetDisplayLeaders();
            if (list.Count == 0) return;

            LeaderBotView picked = null;
            if (!string.IsNullOrEmpty(selectedLeaderId))
            {
                for (int i = 0; i < list.Count; i++)
                    if (list[i].Id == selectedLeaderId) { picked = list[i]; break; }
            }
            if (picked == null)
            {
                string activeId = (hiveEngine != null && hiveEngine.IsReady) ? hiveEngine.ActiveBotId : "";
                if (!string.IsNullOrEmpty(activeId))
                {
                    for (int i = 0; i < list.Count; i++)
                        if (list[i].Id == activeId) { picked = list[i]; break; }
                }
                if (picked == null) picked = list[0];
            }

            bool switched = (selectedLeaderId != picked.Id) || (selectedConvId != (picked.ConversationId ?? ""));
            SwitchChatTarget(picked.Id, picked.ConversationId);
            UpdateChatInputPlaceholder();
            if (switched)
            {
                DismissChatSelectBox();
                chatStreamDirty = false;
                chatStreamPinBottomPending = false;
                chatLayoutDirty = true;
                chatScroll.Reset();
            }
            if (fetchHistory && hiveEngine != null && hiveEngine.IsReady && !string.IsNullOrEmpty(selectedConvId))
                LoadChatHistoryForLeader(selectedLeaderId, selectedConvId, switched);
        }

        void SelectLeaderById(string botId)
        {
            if (string.IsNullOrEmpty(botId)) return;
            List<LeaderBotView> list = GetDisplayLeaders();
            LeaderBotView target = null;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Id == botId) { target = list[i]; break; }
            if (target == null) return;

            bool changed = (selectedLeaderId != target.Id);
            DismissChatSelectBox();
            SwitchChatTarget(target.Id, target.ConversationId);
            UpdateChatInputPlaceholder();
            chatStreamDirty = false;
            chatStreamPinBottomPending = false;
            chatLayoutDirty = true;
            chatScroll.Reset();
            historyLoadSeq++;

            if (hiveEngine != null && hiveEngine.IsReady)
                LoadChatHistoryForLeader(selectedLeaderId, selectedConvId, true);
            else if (changed)
            {
                RebuildChatLayouts();
                chatScroll.ScrollToBottom(false);
            }

            Invalidate();
        }

        void ScrollRosterToSelectedLeader()
        {
            List<LeaderBotView> leaders = GetDisplayLeaders();
            if (leaders.Count == 0 || rRosterListViewport.Height <= 0) return;
            int idx = -1;
            for (int i = 0; i < leaders.Count; i++)
                if (leaders[i].Id == selectedLeaderId) { idx = i; break; }
            if (idx < 0) return;
            int rowH = rosterRowH, rowGap = S(6), padTop = S(6);
            int totalH = padTop + leaders.Count * (rowH + rowGap);
            rosterScroll.SetRowMetrics(rRosterListViewport.Height, totalH, rRosterScrollTrack, rowH + rowGap);
            int rowTop = padTop + idx * (rowH + rowGap);
            int rowBot = rowTop + rowH;
            if (rowTop < rosterScroll.OffsetPx)
                rosterScroll.SetOffsetImmediate(Math.Max(0, rowTop - padTop));
            else if (rowBot > rosterScroll.OffsetPx + rRosterListViewport.Height - S(5))
                rosterScroll.SetOffsetImmediate(rowBot - rRosterListViewport.Height + S(6));
        }

        int HitTestRosterIndex(Point pt)
        {
            if (!rRosterListViewport.Contains(pt)) return -1;
            List<LeaderBotView> leaders = GetDisplayLeaders();
            int rowH = rosterRowH, rowGap = S(6), padTop = S(6);
            int relY = pt.Y - rRosterListViewport.Top + rosterScroll.OffsetPx - padTop;
            if (relY < 0) return -1;
            int idx = relY / (rowH + rowGap);
            return (idx >= 0 && idx < leaders.Count && (relY % (rowH + rowGap)) <= rowH) ? idx : -1;
        }

        bool IsPrimarySecretary(LeaderBotView lb)
        {
            if (lb == null) return true;
            List<LeaderBotView> list = GetDisplayLeaders();
            if (list.Count <= 1) return true;
            if (lb.Id == "preview_bee") return true;
            if (hiveEngine != null && hiveEngine.IsReady)
            {
                string secId = hiveEngine.SecretaryBotId;
                if (!string.IsNullOrEmpty(secId))
                    return string.Equals(lb.Id, secId, StringComparison.Ordinal);
                return string.Equals(lb.OriginalName, "小蜜", StringComparison.Ordinal);
            }
            return false;
        }

        // 历史是请求发出时的快照。保留读取期间到达的消息，同一条只显示一次。
        void MergeLiveHistory(string cid, List<AssistantMessageView> history)
        {
            List<AssistantMessageView> live;
            if (liveHistoryIds.Count == 0 || !chatCache.TryGetValue(cid, out live)) return;
            Dictionary<string, int> positions = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < history.Count; i++)
                if (!string.IsNullOrEmpty(history[i].Id)) positions[history[i].Id] = i;

            foreach (AssistantMessageView item in live)
            {
                if (string.IsNullOrEmpty(item.Id) || !liveHistoryIds.Contains(item.Id)) continue;
                int index;
                if (!positions.TryGetValue(item.Id, out index))
                {
                    history.Add(item);
                    continue;
                }
                AssistantMessageView saved = history[index];
                // 有时引擎已写入完整结果，最后一个分段通知还在队列中。
                if (!IsTerminalStatus(item.Status) && (IsTerminalStatus(saved.Status) ||
                    (saved.Status == item.Status && !string.IsNullOrEmpty(saved.Text) &&
                     saved.Text.Length > (item.Text ?? "").Length && saved.Text.StartsWith(item.Text ?? "", StringComparison.Ordinal)))) continue;
                history[index] = item;
            }
        }

        static bool IsTerminalStatus(string status)
        {
            return status == "done" || status == "error" || status == "stopped";
        }

        void LoadChatHistoryForLeader(string botId, string convId, bool scrollToBottom)
        {
            if (hiveEngine == null || !hiveEngine.IsReady || string.IsNullOrEmpty(convId)) return;
            string reqBot = botId;
            string reqConv = convId;
            int mySeq = ++historyLoadSeq;
            liveHistoryIds.Clear();
            chatLoading = true;
            WakeAnimTimer();
            if (activeTab == 0) Invalidate(rChatStreamViewport);

            hiveEngine.ListMessagesAsync(reqConv, delegate(List<AssistantMessageView> msgs, string err)
            {
                RunOnUi(delegate
                {
                    if (mySeq != historyLoadSeq) return;
                    if (string.IsNullOrEmpty(err) && msgs != null)
                    {
                        MergeLiveHistory(reqConv, msgs);
                        chatCache[reqConv] = msgs;
                    }
                    liveHistoryIds.Clear();
                    chatLoading = false;

                    if (selectedLeaderId == reqBot && (selectedConvId == reqConv || string.IsNullOrEmpty(selectedConvId)))
                    {
                        selectedConvId = reqConv;
                        chatLayoutDirty = true;
                        bool followLatest = scrollToBottom || (chatStreamDirty && chatStreamPinBottomPending);
                        chatStreamDirty = !ChatVisible && followLatest;
                        chatStreamPinBottomPending = chatStreamDirty;
                        if (followLatest && ChatVisible && !chatScroll.IsDragging && !chatSelectBox.Visible)
                        {
                            RebuildChatLayouts();
                            chatScroll.SetOffsetImmediate(chatScroll.MaxOffset);
                            RevealReport();
                        }
                        if (activeTab == 0)
                        {
                            InvalidateChatStreamRegion();
                            Invalidate(rComposerCard);
                        }
                    }
                    WakeAnimTimer();
                });
            });
        }

        List<AssistantMessageView> GetCurrentChatMessages()
        {
            if (string.IsNullOrEmpty(selectedConvId)) return null;
            List<AssistantMessageView> list;
            return chatCache.TryGetValue(selectedConvId, out list) ? list : null;
        }

        bool IsSelectedLeaderBusy()
        {
            if (!string.IsNullOrEmpty(selectedLeaderId) && (pendingDispatches.ContainsKey(selectedLeaderId) || sendingBotIds.Contains(selectedLeaderId))) return true;
            if (hiveEngine != null && hiveEngine.IsReady && !string.IsNullOrEmpty(selectedLeaderId))
            {
                if (hiveEngine.IsConversationBusy(selectedLeaderId, selectedConvId)) return true;
                PetWorkState ws = hiveEngine.GetBotWorkState(selectedLeaderId);
                if (string.IsNullOrEmpty(selectedConvId) && (ws == PetWorkState.Typing || ws == PetWorkState.Searching)) return true;
            }
            List<AssistantMessageView> msgs = GetCurrentChatMessages();
            if (msgs != null && msgs.Count > 0)
            {
                AssistantMessageView last = msgs[msgs.Count - 1];
                if (last != null && last.Role == "assistant" && IsActiveTurnStatus(last.Status))
                    return true;
            }
            return false;
        }

        static bool IsActiveTurnStatus(string status)
        {
            return status == "queued" || status == "thinking" || status == "streaming" || status == "tool_running";
        }

        void OnChatInputKeyDown(object sender, KeyEventArgs e)
        {
            if (chatInput.Composing) return;
            ClipboardManager.PastedAttachment pasted = ClipboardManager.ReadAttachment(e);
            if (pasted != null) { PasteIntoChat(pasted); return; }
            if (e.KeyData == (Keys.Control | Keys.O))
            {
                e.SuppressKeyPress = true;
                PickAttachmentsDialog();
                return;
            }
            if (e.KeyCode == Keys.Enter && !e.Shift && !e.Control && !e.Alt)
            {
                e.SuppressKeyPress = true;
                e.Handled = true;
                if (IsSelectedLeaderBusy())
                {
                    SetComposerHint(I18n.T("当前回复尚未结束，输入已保留", "A reply is in progress. Your input is safe."), false);
                    return;
                }
                SendCurrentChatMessage();
            }
        }

        void SendStarterPrompt(string promptText)
        {
            if (string.IsNullOrWhiteSpace(promptText)) return;
            if (CaptureDraft() != null)
            {
                SetComposerHint(I18n.T("已有草稿，请先核对文字和附件", "Check the existing draft and attachments first."), false);
                chatInput.Focus();
                return;
            }
            if (chatLoading) return;
            if (promptText == ChatStarterPrompts[1])
            {
                string bot = selectedLeaderId, conv = selectedConvId;
                PickAttachmentsDialog();
                if (AttachmentCount == 0 || selectedLeaderId != bot || selectedConvId != conv) return;
            }
            chatInput.Text = promptText == ChatStarterPrompts[1] && pendingAttachments.Count > 1 ?
                AttachmentInfo.OrganizePrompt : promptText;
            chatInput.SelectionStart = chatInput.TextLength;
            chatInput.Focus();
            if (promptText == ChatStarterPrompts[2]) SendCurrentChatMessage();
            else if (promptText == ChatStarterPrompts[0]) SetComposerHint(I18n.T("补充待办内容，按 Enter 保存到本机", "Type a to-do and press Enter to save it locally."), false);
            else SetComposerHint(I18n.T("核对附件后再发送", "Check attachments before sending."), false);
        }

        void ShowAutomaticTasks(string bot)
        {
            if (string.IsNullOrEmpty(bot) && hiveEngine != null) bot = hiveEngine.ActiveBotId;
            if (hiveEngine == null || !hiveEngine.IsReady || string.IsNullOrEmpty(bot))
            { TactileDialog.ShowInfo(this, pal, uiScale, I18n.T("自动任务", "Scheduled tasks"), I18n.T("请在助手连接后再打开任务列表。", "Wait for the assistant to connect, then open Tasks.")); return; }
            string note = AutomaticTaskForm.Open(this, pal, uiScale, hiveEngine, bot, null, ShowScheduledConversation);
            if (note.Length > 0 && activeTab == 0) SetComposerHint(note, false);
        }

        void SendCurrentChatMessage()
        {
            LeaderBotView lb = GetSelectedLeader();
            string localReply;
            bool applied;
            string command = chatInput.Text, recipient = selectedLeaderId;
            if (AttachmentCount == 0 &&
                AutomaticTaskForm.HandleRequest(this, pal, uiScale, hiveEngine, recipient, command,
                    ShowScheduledConversation, out localReply, out applied))
            {
                if (applied && chatInput.Text == command && recipient == selectedLeaderId) chatInput.Text = "";
                SyncChatInputScrollBars();
                SetComposerHint(localReply, !applied);
                if (chatInput.Visible) chatInput.Focus();
                return;
            }
            if (AttachmentCount == 0 && reminders != null &&
                reminders.TryHandleLocalMessage(chatInput.Text, selectedLeaderId, out localReply, out applied))
            {
                bool showList = applied && ReminderEngine.IsAgendaQuery(chatInput.Text);
                if (applied) chatInput.Text = "";
                else chatInput.Focus();
                SyncChatInputScrollBars();
                if (showList) { SetComposerHint("", false); SelectTab(6); return; }
                SetComposerHint(localReply, !applied);
                return;
            }
            if (lb == null || (hiveEngine != null && !hiveEngine.IsReady))
            {
                SetComposerHint(I18n.T("助理连接中，草稿已保留", "Connecting. Your draft is safe."), true);
                return;
            }
            if (lb.Id != selectedLeaderId || openingConversations.Contains(lb.Id) || IsSelectedLeaderBusy())
            {
                SetComposerHint(I18n.T("请等当前操作结束再发送", "Wait for this action to finish."), false);
                return;
            }
            string text = (chatInput.Text ?? "").Trim();
            string[] attachments = pendingAttachments.Count > 0 ? pendingAttachments.ToArray() : null;
            if (text.Length == 0 && AttachmentCount == 0) return;
            byte[] picture = pendingPicture == null ? null : pendingPicture.ImagePng;
            if (attachments != null)
            {
                string problem = AttachmentInfo.FirstProblem(AttachmentInfo.InspectAll(attachments));
                if (problem.Length != 0) { SetComposerHint(problem, true); return; }
            }

            // 演示数据只供离线界面预览。
            if (hiveEngine == null)
            {
                string cid = string.IsNullOrEmpty(selectedConvId) ? ("preview_" + lb.Id) : selectedConvId;
                selectedConvId = cid;
                List<AssistantMessageView> list;
                if (!chatCache.TryGetValue(cid, out list)) { list = new List<AssistantMessageView>(); chatCache[cid] = list; }

                string userDisplay = text + (picture == null ? "" : I18n.T(" [粘贴的图片]", " [Pasted image]"));
                if (attachments != null && attachments.Length > 0)
                    userDisplay = (userDisplay.Length > 0 ? (userDisplay + "\n") : "") + I18n.T("已附带 ", "Attached · ") + attachments.Length + I18n.T(" 个文件", attachments.Length == 1 ? " file" : " files");

                list.Add(new AssistantMessageView
                {
                    Id = "local_u_" + Guid.NewGuid().ToString("N").Substring(0, 6),
                    ConversationId = cid, BotId = lb.Id, Role = "user", Status = "done",
                    CreatedAt = DateTime.Now.ToString("HH:mm"), Text = userDisplay
                });
                list.Add(new AssistantMessageView
                {
                    Id = "local_a_" + Guid.NewGuid().ToString("N").Substring(0, 6),
                    ConversationId = cid, BotId = lb.Id, Role = "assistant", Status = "done",
                    CreatedAt = DateTime.Now.ToString("HH:mm"),
                    Text = I18n.T("界面预览中，这条消息不会发送。", "Preview only. This message will not be sent.")
                });

                chatInput.Text = "";
                SyncChatInputScrollBars();
                ClearPendingAttachments();
                RebuildLayout(uiScale);
                chatLayoutDirty = true;
                RebuildChatLayouts();
                chatScroll.ScrollToBottom(true);
                WakeAnimTimer();
                Invalidate();
                return;
            }

            // Live HiveNex send!
            string targetBot = lb.Id;
            string prevConv = selectedConvId;
            bool wasNearBottom = chatScroll.IsNearBottom(S(96));

            // Optimistic user bubble so send feels instant (WeChat snappy feel)
            string optKey = !string.IsNullOrEmpty(prevConv) ? prevConv : ("pending_" + targetBot);
            List<AssistantMessageView> cacheList;
            if (!chatCache.TryGetValue(optKey, out cacheList))
            {
                cacheList = new List<AssistantMessageView>();
                chatCache[optKey] = cacheList;
            }
            string optId = "__opt_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            AssistantMessageView optUser = new AssistantMessageView
            {
                Id = optId,
                ConversationId = prevConv,
                BotId = targetBot,
                Role = "user",
                Status = "done",
                CreatedAt = DateTime.Now.ToString("HH:mm"),
                Text = text.Length > 0 ? text : picture != null ? I18n.T("请帮我看看这张图", "Explain this image.") : I18n.T("请帮我看看这些附件资料。", "Please review the attachments.")
            };
            if (attachments != null)
            {
                for (int i = 0; i < attachments.Length; i++)
                {
                    optUser.ArtifactTitles.Add(Path.GetFileName(attachments[i]));
                    optUser.ArtifactPaths.Add(attachments[i]);
                }
            }
            cacheList.Add(optUser);
            if (chatLoading && optKey == selectedConvId) liveHistoryIds.Add(optId);

            ChatDraft sentDraft = CaptureDraft();
            chatInput.Text = "";
            SyncChatInputScrollBars();
            ClearPendingAttachments();
            MessageDispatch dispatch = new MessageDispatch();
            pendingDispatches[targetBot] = dispatch;
            sendingBotIds.Add(targetBot);
            if (settings.VoiceAutoSpeak && !string.IsNullOrEmpty(prevConv)) autoReadTurns.Add(prevConv);
            SetComposerHint(I18n.T("正在发给「", "Sending to ") + lb.Name + I18n.T("」…", "…"), false);
            RebuildLayout(uiScale);
            chatLayoutDirty = true;
            if (wasNearBottom) { RebuildChatLayouts(); chatScroll.ScrollToBottom(true); }
            WakeAnimTimer();
            Invalidate();

            hiveEngine.SendToConversationAsync(targetBot, prevConv, text, picture, attachments,
                delegate(string convId, string notice)
                {
                    dispatch.OnAccepted(delegate { StopSubmittedTurn(targetBot, convId); });
                    RunOnUi(delegate
                    {
                        MessageDispatch current;
                        if (!pendingDispatches.TryGetValue(targetBot, out current) || current != dispatch) return;
                        pendingDispatches.Remove(targetBot);
                        sendingBotIds.Remove(targetBot);
                        if (!string.IsNullOrEmpty(convId) && selectedLeaderId == targetBot &&
                            (string.IsNullOrEmpty(selectedConvId) || selectedConvId == convId))
                        {
                            if (selectedConvId != convId)
                            {
                                List<AssistantMessageView> pendingItems;
                                if (chatCache.TryGetValue(optKey, out pendingItems) && optKey != convId)
                                {
                                    chatCache.Remove(optKey);
                                    if (!chatCache.ContainsKey(convId)) chatCache[convId] = pendingItems;
                                }
                                selectedConvId = convId;
                            }
                            LoadChatHistoryForLeader(targetBot, convId, true);
                        }
                        if (selectedLeaderId == targetBot && selectedConvId == convId)
                            SetComposerHint(notice ?? "", false);
                        WakeAnimTimer();
                        Invalidate();
                    });
                },
                delegate(string err)
                {
                    RunOnUi(delegate
                    {
                        MessageDispatch current;
                        if (!pendingDispatches.TryGetValue(targetBot, out current) || current != dispatch) return;
                        pendingDispatches.Remove(targetBot);
                        sendingBotIds.Remove(targetBot);
                        RemoveOptimisticBubble(optKey, optId);
                        if (!string.IsNullOrEmpty(selectedConvId) && selectedConvId != optKey)
                            RemoveOptimisticBubble(selectedConvId, optId);
                        autoReadTurns.Remove(prevConv);
                        RecoverFailedSend(sentDraft, err);
                        chatLayoutDirty = true;
                        WakeAnimTimer();
                        Invalidate();
                    });
                }, dispatch);
        }

        void RemoveOptimisticBubble(string convKey, string optId)
        {
            if (string.IsNullOrEmpty(convKey) || string.IsNullOrEmpty(optId)) return;
            List<AssistantMessageView> list;
            if (!chatCache.TryGetValue(convKey, out list) || list == null) return;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] != null && string.Equals(list[i].Id, optId, StringComparison.Ordinal))
                    list.RemoveAt(i);
            }
        }

        void StopSelectedLeaderTurn()
        {
            if (hiveEngine == null || !hiveEngine.IsReady || string.IsNullOrEmpty(selectedLeaderId)) return;
            SetComposerHint(I18n.T("正在停止…", "Stopping…"), false);
            autoReadTurns.Remove(selectedConvId);
            MessageDispatch dispatch;
            if (pendingDispatches.TryGetValue(selectedLeaderId, out dispatch))
            {
                dispatch.RequestStop();
                return;
            }
            StopSubmittedTurn(selectedLeaderId, selectedConvId);
        }

        void StopSubmittedTurn(string targetBot, string targetConv)
        {
            hiveEngine.StopConversationAsync(targetConv, delegate(bool stopped)
            {
                RunOnUi(delegate
                {
                    if (selectedLeaderId == targetBot && selectedConvId == targetConv && !pendingDispatches.ContainsKey(targetBot))
                        SetComposerHint(stopped ? I18n.T("已停止", "Stopped") : I18n.T("未确认停止，请检查处理状态", "Could not confirm. Check the request status."), !stopped);
                    WakeAnimTimer();
                    Invalidate();
                });
            });
        }

        void StartNewConversationForSelectedLeader()
        {
            StartNewConversationForLeader(GetSelectedLeader());
        }

        void StartNewConversationForLeader(LeaderBotView lb)
        {
            if (lb == null) return;
            DismissChatSelectBox();
            if (selectedLeaderId != lb.Id) SelectLeaderById(lb.Id);
            if (hiveEngine != null && !hiveEngine.IsReady) { SetComposerHint(I18n.T("助理连接中，请稍候", "Connecting…"), true); return; }
            if (sendingBotIds.Contains(lb.Id) || IsSelectedLeaderBusy()) { SetComposerHint(I18n.T("请先停止回复或等回复结束", "Stop the reply or wait for it to finish."), false); return; }
            if (hiveEngine == null)
            {
                if (!string.IsNullOrEmpty(selectedConvId)) chatCache.Remove(selectedConvId);
                chatStreamDirty = false;
                chatStreamPinBottomPending = false;
                chatLayoutDirty = true;
                chatScroll.Reset();
                WakeAnimTimer();
                Invalidate();
                return;
            }
            string targetBot = lb.Id;
            if (!openingConversations.Add(targetBot)) return;
            SetComposerHint(I18n.T("正在新建对话…", "Starting a chat…"), false);
            hiveEngine.StartNewConversationForLeaderAsync(targetBot, delegate(string newCid, string err)
            {
                RunOnUi(delegate
                {
                    openingConversations.Remove(targetBot);
                    if (!string.IsNullOrEmpty(err) || string.IsNullOrEmpty(newCid))
                    {
                        if (selectedLeaderId == targetBot) SetComposerHint(I18n.T("新建对话失败 · ", "Could not start chat · ") + (err ?? I18n.T("请重试", "Try again.")), true);
                        return;
                    }
                    chatCache[newCid] = new List<AssistantMessageView>();
                    if (selectedLeaderId == targetBot)
                    {
                        DismissChatSelectBox();
                        SwitchChatTarget(targetBot, newCid);
                        chatStreamDirty = false;
                        chatStreamPinBottomPending = false;
                        chatLayoutDirty = true;
                        chatScroll.Reset();
                    }
                    if (selectedLeaderId == targetBot && !HasStoredDraft(targetBot))
                        SetComposerHint(I18n.T("已新建对话", "New chat started."), false);
                    WakeAnimTimer();
                    Invalidate();
                });
            });
        }

        void OnHiveMessageUpdated(AssistantMessageView mv)
        {
            if (IsDisposed || mv == null || string.IsNullOrEmpty(mv.ConversationId)) return;
            RunOnUi(delegate
            {
                string cid = mv.ConversationId;
                List<AssistantMessageView> list;
                if (!chatCache.TryGetValue(cid, out list))
                {
                    list = new List<AssistantMessageView>();
                    chatCache[cid] = list;
                }

                // Remove matching optimistic placeholder once real server user message arrives
                if (mv.Role == "user")
                {
                    for (int i = list.Count - 1; i >= 0; i--)
                    {
                        if (list[i].Id != null && list[i].Id.StartsWith("__opt_", StringComparison.Ordinal))
                        {
                            list.RemoveAt(i);
                            break;
                        }
                    }
                }

                int existingIdx = -1;
                int prevTextLen = 0;
                int prevArtCount = 0;
                int prevArtTitleCount = 0;
                string prevStatus = "";
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (!string.IsNullOrEmpty(mv.Id) && list[i].Id == mv.Id)
                    {
                        existingIdx = i;
                        prevTextLen = list[i].Text != null ? list[i].Text.Length : 0;
                        prevArtCount = list[i].ArtifactPaths.Count;
                        prevArtTitleCount = list[i].ArtifactTitles.Count;
                        prevStatus = list[i].Status ?? "";
                        break;
                    }
                }
                if (existingIdx >= 0) list[existingIdx] = mv;
                else list.Add(mv);

                if (cid == selectedConvId || (!string.IsNullOrEmpty(mv.BotId) && mv.BotId == selectedLeaderId && string.IsNullOrEmpty(selectedConvId)))
                {
                    if (string.IsNullOrEmpty(selectedConvId)) selectedConvId = cid;

                    if (chatLoading && !string.IsNullOrEmpty(mv.Id)) liveHistoryIds.Add(mv.Id);
                    bool isTerminal = IsTerminalStatus(mv.Status);
                    if (isTerminal && !string.Equals(mv.Role, "user", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!string.IsNullOrEmpty(mv.BotId)) sendingBotIds.Remove(mv.BotId);
                        else if (!string.IsNullOrEmpty(selectedLeaderId)) sendingBotIds.Remove(selectedLeaderId);
                    }

                    bool isMilestone = isTerminal
                        || string.Equals(mv.Role, "user", StringComparison.OrdinalIgnoreCase)
                        || mv.Status == "awaiting_approval"
                        || mv.Status == "tool_running"
                        || !string.Equals(prevStatus, mv.Status ?? "", StringComparison.Ordinal);
                    bool isFirstToken = (existingIdx < 0) || (prevTextLen == 0 && !string.IsNullOrEmpty(mv.Text));
                    bool artifactsChanged = (mv.ArtifactPaths.Count != prevArtCount || mv.ArtifactTitles.Count != prevArtTitleCount);

                    if (chatScroll.IsNearBottom(S(96)))
                        chatStreamPinBottomPending = true;

                    chatLayoutDirty = true;
                    chatStreamDirty = true;

                    long nowMs = clock.ElapsedMilliseconds;
                    if (isMilestone || isFirstToken || artifactsChanged || (nowMs - lastChatStreamFlushMs) >= 33)
                    {
                        FlushPendingChatStream(nowMs);
                        if (isMilestone && activeTab == 0 && Visible)
                        {
                            Invalidate(rComposerCard);
                            Invalidate(rChatHeader);
                        }
                    }

                    WakeAnimTimer();
                }
            });
        }

        bool ChatVisible
        {
            get { return Visible && activeTab == 0 && WindowState != FormWindowState.Minimized; }
        }

        void FlushPendingChatStream(long nowMs)
        {
            // 收起或切到其他页面时只更新消息，回到对话再按最新内容排版。
            if (!ChatVisible) return;
            chatStreamDirty = false;
            lastChatStreamFlushMs = nowMs;
            lastChatStatusPulseMs = nowMs;

            bool shouldPin = chatStreamPinBottomPending || chatScroll.IsNearBottom(S(96));
            chatStreamPinBottomPending = false;

            if (chatLayoutDirty)
                RebuildChatLayouts();

            if (shouldPin && !chatScroll.IsDragging && !chatSelectBox.Visible)
                chatScroll.SetOffsetImmediate(chatScroll.MaxOffset);

            if (activeTab == 0 && Visible)
                InvalidateChatStreamRegion();
        }

        void InvalidateChatStreamRegion()
        {
            if (!rChatStreamViewport.IsEmpty) Invalidate(rChatStreamViewport);
            if (!rChatScrollTrack.IsEmpty) Invalidate(rChatScrollTrack);
        }

        void InvalidateActiveChatStatusRegion()
        {
            if (activeTab != 0 || !Visible) return;
            if (chatLoading || chatLayouts.Count == 0)
            {
                InvalidateChatStreamRegion();
                return;
            }
            ChatBubbleLayout lastLay = chatLayouts[chatLayouts.Count - 1];
            if (lastLay == null || lastLay.StatusRect.IsEmpty) return;

            int baseX = rChatStreamViewport.Left;
            int baseY = rChatStreamViewport.Top - chatScroll.OffsetPx;
            Rectangle sr = new Rectangle(
                baseX + lastLay.StatusRect.X - S(2),
                baseY + lastLay.StatusRect.Y - S(2),
                lastLay.StatusRect.Width + S(4),
                lastLay.StatusRect.Height + S(4));
            Rectangle clipped = Rectangle.Intersect(sr, rChatStreamViewport);
            if (!clipped.IsEmpty)
                Invalidate(clipped);
        }

        string ResolveBotIdForConversation(string cid)
        {
            if (string.IsNullOrEmpty(cid)) return "";
            List<LeaderBotView> list = GetDisplayLeaders();
            for (int i = 0; i < list.Count; i++)
                if (list[i] != null && string.Equals(list[i].ConversationId, cid, StringComparison.Ordinal))
                    return list[i].Id;
            return string.Equals(cid, selectedConvId, StringComparison.Ordinal) ? selectedLeaderId : "";
        }

        readonly HashSet<string> autoReadTurns = new HashSet<string>(StringComparer.Ordinal);

        void OnHiveTurnFinished(string cid, string mid, string status)
        {
            RunOnUi(delegate
            {
                if (autoReadTurns.Remove(cid) && status == "done" && selectedConvId == cid &&
                    Visible && activeTab == 0 && ContainsFocus && settings.VoiceAutoSpeak &&
                    voiceEngine != null && !voiceEngine.IsListening && !voiceEngine.IsSpeaking)
                {
                    List<AssistantMessageView> messages = GetCurrentChatMessages();
                    if (messages != null)
                    {
                        string answer = ConversationAnswer.ReadTurn(messages, mid);
                        if (answer.Length > 0)
                            ToggleSpeakChatMessage(new AssistantMessageView { Id = mid, Text = answer });
                    }
                }
                string finishedBot = ResolveBotIdForConversation(cid);
                if (!string.IsNullOrEmpty(finishedBot))
                    sendingBotIds.Remove(finishedBot);

                if (cid == selectedConvId)
                {
                    if (!string.IsNullOrEmpty(selectedLeaderId)) sendingBotIds.Remove(selectedLeaderId);
                    composerStatusHint = "";
                    if (chatStreamDirty)
                        FlushPendingChatStream(clock.ElapsedMilliseconds);
                    LoadChatHistoryForLeader(selectedLeaderId, selectedConvId, chatScroll.IsNearBottom(S(96)));
                    if (activeTab == 0 && Visible)
                    {
                        Invalidate(rComposerCard);
                        Invalidate(rChatHeader);
                    }
                }
                WakeAnimTimer();
            });
        }

        void OnVoiceSpeakingChanged(bool speaking)
        {
            RunOnUi(delegate
            {
                if (!speaking) speakingMsgId = "";
                if (activeTab == 0) Invalidate(rChatStreamViewport);
            });
        }

        void SetComposerHint(string msg, bool isErr)
        {
            composerStatusHint = msg ?? "";
            composerStatusError = isErr;
            if (activeTab == 0) Invalidate(rComposerCard);
        }

        void PickAttachmentsDialog()
        {
            bool wasTop = TopMost;
            try
            {
                TopMost = false;
                using (OpenFileDialog dlg = new OpenFileDialog
                {
                    Title = I18n.T("选择附件，核对后发送", "Select attachments to review"),
                    Filter = I18n.T("所有文件 (*.*)|*.*", "All files (*.*)|*.*"),
                    Multiselect = true,
                    CheckFileExists = true
                })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK && dlg.FileNames != null && dlg.FileNames.Length > 0)
                        AddPendingAttachments(dlg.FileNames);
                }
            }
            catch { }
            finally { TopMost = wasTop; }
        }

        void AddPendingAttachments(string[] paths)
        {
            if (paths == null || paths.Length == 0) return;
            bool added = false;
            int skippedOverCap = 0;
            for (int i = 0; i < paths.Length; i++)
            {
                string p = (paths[i] ?? "").Trim();
                if (p.Length == 0) continue;
                if (p.EndsWith(".petegg.json", StringComparison.OrdinalIgnoreCase))
                {
                    if (RequestAdoptPetEggFile != null) RequestAdoptPetEggFile(p);
                    continue;
                }
                if (pendingAttachments.Exists(a => string.Equals(a, p, StringComparison.OrdinalIgnoreCase))) continue;
                if (AttachmentCount < 8)
                {
                    pendingAttachments.Add(p);
                    added = true;
                }
                else
                {
                    skippedOverCap++;
                }
            }
            if (skippedOverCap > 0)
                SetComposerHint(I18n.T("一次最多 8 项，另有 ", "First 8 kept. ") + skippedOverCap + I18n.T(" 项未添加", skippedOverCap == 1 ? " item not added." : " items not added."), true);
            else
            {
                AttachmentInfo[] entries = AttachmentInfo.InspectAll(pendingAttachments.ToArray());
                string problem = AttachmentInfo.FirstProblem(entries);
                if (problem.Length > 0) SetComposerHint(problem, true);
                else if (!added) SetComposerHint(I18n.T("已在附件中，未重复添加", "Already attached."), false);
                else if (Array.Exists(entries, item => item.IsFolder)) SetComposerHint(I18n.T("文件夹只发顶层清单，最多 40 项", "Folders send at most 40 top-level names."), false);
                else SetComposerHint(I18n.T("可在「管理」中查看本机清单", "See Manage for the local list."), false);
            }
            if (added)
            {
                RebuildLayout(uiScale);
                chatLayoutDirty = true;
                Invalidate();
                chatInput.Focus();
            }
        }

        void OpenArtifactTarget(string botId, string targetPath)
        {
            if (string.IsNullOrWhiteSpace(targetPath)) return;
            try
            {
                if (Path.IsPathRooted(targetPath) && File.Exists(targetPath))
                {
                    Process.Start("explorer.exe", "/select,\"" + targetPath + "\"");
                    return;
                }
                if (hiveEngine != null && hiveEngine.IsReady)
                {
                    hiveEngine.OpenWorkspaceArtifact(botId, targetPath);
                    return;
                }
                SetComposerHint(I18n.T("文件预览：", "File preview · ") + Path.GetFileName(targetPath), false);
            }
            catch { }
        }

        internal static bool IsMarkdownRoleExtension(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            string p = path.Trim();
            return p.EndsWith(".md", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".markdown", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool IsAgentTeamFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                string p = path.Trim();
                if (!Directory.Exists(p)) return false;
                string agentsSub = Path.Combine(p, "agents");
                if (Directory.Exists(agentsSub) && Directory.GetFiles(agentsSub, "*.md", SearchOption.TopDirectoryOnly).Length > 0)
                    return true;
                string claudeSub = Path.Combine(Path.Combine(p, ".claude"), "agents");
                if (Directory.Exists(claudeSub) && Directory.GetFiles(claudeSub, "*.md", SearchOption.TopDirectoryOnly).Length > 0)
                    return true;
                return Directory.GetFiles(p, "*.md", SearchOption.TopDirectoryOnly).Length > 0;
            }
            catch { return false; }
        }

        void ImportMarkdownRoleOrTeamInStudio(string fileOrFolderPath)
        {
            if (string.IsNullOrWhiteSpace(fileOrFolderPath)) return;
            string cleanPath = fileOrFolderPath.Trim();
            if (hiveEngine == null || !hiveEngine.IsReady)
            {
                activeTab = 0;
                RebuildLayout(uiScale);
                SetComposerHint(I18n.T("后台助理就绪后即可导入角色守则或专家团文件夹", "Connect to import assistant instructions or team folders."), true);
                Invalidate();
                return;
            }

            // If user dropped an already-exported handbook .md for an existing leader, sync it cleanly first
            if (File.Exists(cleanPath) && IsMarkdownRoleExtension(cleanPath))
            {
                string syncErr;
                if (hiveEngine.SyncLeaderHandbookFromFile(cleanPath, out syncErr))
                {
                    activeTab = 0;
                    RebuildLayout(uiScale);
                    EnsureSelectedLeaderValid(false);
                    SetComposerHint(I18n.T("已同步更新工作守则（", "Updated instructions (") + Path.GetFileName(cleanPath) + I18n.T("）！", ")"), false);
                    Invalidate();
                    return;
                }
            }

            officialMarketStatus = I18n.T("正在导入助手和专家团队…", "Importing assistants and teams…");
            SetComposerHint(I18n.T("正在导入助手和专家团队…", "Importing assistants and teams…"), false);
            Invalidate();

            hiveEngine.ImportMarkdownRoleOrTeamAsync(cleanPath, delegate(string leadBotId, string leadName, int count, string err)
            {
                RunOnUi(delegate
                {
                    officialMarketStatus = "";
                    if (!string.IsNullOrEmpty(err) || string.IsNullOrEmpty(leadBotId))
                    {
                        string failMsg = I18n.T("导入未成功：", "Import failed · ") + (string.IsNullOrEmpty(err) ? I18n.T("未找到有效的角色说明文档", "No valid instructions found.") : err);
                        officialMarketStatus = failMsg;
                        SetComposerHint(failMsg, true);
                        Invalidate();
                        return;
                    }

                    string displayLead = string.IsNullOrWhiteSpace(leadName) ? I18n.T("新总管", "New assistant") : leadName;
                    int specCount = Math.Max(0, count);
                    if (LeaderTeamImported != null)
                        LeaderTeamImported(leadBotId, displayLead, specCount);

                    activeTab = 0;
                    RebuildLayout(uiScale);
                    EnsureSelectedLeaderValid(false);
                    SelectLeaderById(leadBotId);
                    ScrollRosterToSelectedLeader();
                    string toast = specCount > 0
                        ? string.Format(I18n.T("已导入专家班子（由「{0}」带领 {1} 位幕后专家）上岗！", "Imported {0} with {1} specialists."), displayLead, specCount)
                        : string.Format(I18n.T("已导入守则并添加「{0}」", "Imported instructions and added {0}."), displayLead);
                    SetComposerHint(toast, false);
                    WakeAnimTimer();
                    Invalidate(true);
                });
            });
        }

        void OnPetLibraryChanged()
        {
            RunOnUi(delegate { Invalidate(true); });
        }

        void OnHiveLiveDataChanged() { RefreshLeadersUi(); }

        void OnHiveReadyChanged(bool ok, string msg)
        {
            RunOnUi(delegate
            {
                RefreshAssistantStatus();
                if (!ok)
                {
                    foreach (MessageDispatch dispatch in pendingDispatches.Values) dispatch.RequestStop();
                    sendingBotIds.Clear();
                    openingConversations.Clear();
                    autoReadTurns.Clear();
                    SetComposerHint(I18n.T("连接中断，草稿已保留", "Disconnected. Your draft is safe."), true);
                }
                EnsureSelectedLeaderValid(activeTab == 0);
                if (ok) RefreshA2AState();
                if (ok && activeTab == 1 && !officialMarketLoaded) EnsureOfficialMarketLoaded(false);
                Invalidate();
            });
        }

        void EnsureOfficialMarketLoaded(bool force)
        {
            if (officialMarketLoading || (!force && officialMarketLoaded)) return;
            if (hiveEngine == null || !hiveEngine.IsReady)
            {
                officialMarketStatus = hiveEngine == null
                    ? I18n.T("连接后台助理后可浏览官方精选助手，也可点右上角「导入萌宠蛋 / 守则」直接领养。", "Connect to browse featured assistants, or use Import to add a pet egg or instructions.")
                    : I18n.T("后台助理正在唤醒，稍候自动加载官方精选助手目录...", "Starting your assistant. Featured pets will load shortly.");
                return;
            }

            officialMarketLoading = true;
            officialMarketStatus = I18n.T("正在加载官方精选助手目录...", "Loading featured assistants…");
            if (Visible && activeTab == 1) Invalidate();

            hiveEngine.ListOfficialMarketAsync(delegate(List<OfficialMarketItem> items, string err)
            {
                RunOnUi(delegate
                {
                    officialMarketLoading = false;
                    if (!string.IsNullOrEmpty(err))
                    {
                        officialMarketStatus = I18n.T("暂时没连上官方目录：", "Catalog unavailable · ") + err;
                    }
                    else
                    {
                        officialMarketLoaded = true;
                        officialMarketItems.Clear();
                        if (items != null) officialMarketItems.AddRange(items);
                        marketOfficialScroll.Reset();
                        officialMarketStatus = officialMarketItems.Count == 0
                            ? I18n.T("当前没有精选助手，可先添加上方的团队或导入守则。", "No featured assistants. Add a team above or import instructions.")
                            : "";
                    }
                    if (activeTab == 1) Invalidate();
                });
            });
        }

        public void RefreshAssistantStatus()
        {
            if (IsDisposed) return;
            if (IsHandleCreated && InvokeRequired) { BeginInvoke((Action)RefreshAssistantStatus); return; }
            lblAssistSafe.Text = I18n.T("部分操作需确认，删除等操作须长按", "Some actions require approval. Hold to confirm deletion.");
            if (hiveEngine == null)
            {
                lblAssistStatus.ForeColor = pal.SubText;
                lblAssistStatus.Text = I18n.T("独立预览模式 · 本地数据隔离", "Preview · Separate local data");
                lblAssistCost.Text = cachedCostReadout;
            }
            else if (hiveEngine.IsReady)
            {
                LeaderBotView active = hiveEngine.GetActiveLeader();
                int count = Math.Max(1, hiveEngine.GetLeaders().Count);
                string who = active != null ? active.Name : I18n.T("小蜜", "Honey");
                string mode = hiveEngine.IsDemoMode ? I18n.T("演示模式", "Demo") : I18n.T("模型已配置", "Model set up");
                lblAssistStatus.ForeColor = pal.Success;
                lblAssistStatus.Text = string.Format(I18n.T("{2}   ·   当前助手 {0}   ·   共 {1} 位", "{2}   ·   {0}   ·   {1} total"), who, count, mode);
                lblAssistCost.Text = cachedCostReadout;
                RefreshUsageReadoutAsync();
            }
            else
            {
                lblAssistStatus.ForeColor = pal.SubText;
                lblAssistStatus.Text = string.IsNullOrEmpty(hiveEngine.LastError) ? I18n.T("正在启动本地助手…", "Starting your assistant…") : hiveEngine.LastError;
                lblAssistCost.Text = cachedCostReadout;
            }

            bool nowDemoBanner = IsDemoBannerActive();
            if (nowDemoBanner != lastDemoBannerActive)
            {
                lastDemoBannerActive = nowDemoBanner;
                if (fPageTitle != null)
                {
                    RebuildLayout(uiScale);
                    Invalidate();
                }
            }
            else if (activeTab == 0 && Visible)
            {
                Invalidate(rDemoBanner);
            }
        }

        void RefreshUsageReadoutAsync()
        {
            if (hiveEngine == null || !hiveEngine.IsReady || usageFetching) return;
            long now = DateTime.UtcNow.Ticks;
            if (lastUsageFetchTicks > 0 && (now - lastUsageFetchTicks) < TimeSpan.FromSeconds(8).Ticks) return;
            usageFetching = true;
            lastUsageFetchTicks = now;

            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    JsonValue data = hiveEngine.InvokeSync("usage.summary", JsonValue.Object(), 5000);
                    if (data != null && data.Kind == JsonKind.Object)
                    {
                        JsonValue today = data.Get("today");
                        double todayCost = today != null ? today.GetDouble("costCny", 0) : 0;
                        int totalCalls = data.GetInt("calls", 0);
                        RunOnUi(delegate { usageCost = todayCost; usageCalls = totalCalls; UpdateCostLabel(); });
                    }
                }
                catch { }
                finally { usageFetching = false; }
            });
        }

        void AddTodoFromInput()
        {
            string txt = tbTodo.RealText.Trim();
            if (string.IsNullOrEmpty(txt) || reminders == null) return;
            if (reminders.AddTodo(txt) == null) { tbTodo.FocusEnd(); return; }
            tbTodo.RealText = "";
            tbTodo.FocusEnd();
            todoScroll.ScrollTo(0, false);
        }

        void RefreshTodoList()
        {
            if (IsDisposed) return;
            if (IsHandleCreated && InvokeRequired) { BeginInvoke((Action)RefreshTodoList); return; }
            displayedTodos.Clear();
            if (reminders != null)
            {
                foreach (TodoItem t in reminders.Todos)
                    displayedTodos.Add(t);
            }
            int done = displayedTodos.FindAll(delegate(TodoItem t) { return t.Done; }).Count;
            lblTodosTitle.Text = displayedTodos.Count == 0 ? I18n.T("待办清单", "To-dos") : I18n.T("待办清单   ·   ", "To-dos   ·   ") + (displayedTodos.Count - done) + I18n.T(" 项未完成", " open");
            btnClearDone.Enabled = done > 0;
            int rowH = TodoRowHeight;
            todoScroll.SetRowMetrics(Math.Max(1, rTodoListCard.Height - S(8)), displayedTodos.Count * rowH, rTodoScrollTrack, rowH);
            if (Visible && activeTab == 3) prefsCanvas.Invalidate();
        }

        void ShowAlarmMenu()
        {
            if (reminders == null) return;
            List<TactileMenuItem> items = new List<TactileMenuItem>();
            items.Add(TactileMenuItem.Header(reminders.ActiveReminders.Count == 0 ? I18n.T("暂无正在计时的闹钟", "No active timers") : I18n.T("点击取消指定闹钟", "Click to cancel a timer")));
            foreach (ReminderItem current in reminders.ActiveReminders)
            {
                ReminderItem item = current;
                items.Add(TactileMenuItem.Action(item.FireAt.ToString("MM/dd HH:mm:ss") + "  " + item.Label,
                    delegate { reminders.Cancel(item.Id); }, rightHint: I18n.T("取消", "Cancel")));
            }
            if (reminders.ActiveReminders.Count > 1)
            {
                items.Add(TactileMenuItem.Separator());
                items.Add(TactileMenuItem.Action(I18n.T("取消所有闹钟", "Cancel all timers"), delegate {
                    if (TactileDialog.ShowConfirm(this, pal, uiScale, I18n.T("取消所有闹钟", "Cancel all timers"), I18n.T("当前所有本地倒计时都会结束。", "All local countdowns and Later reminders will stop."), I18n.T("全部取消", "Cancel all"), I18n.T("保留", "Keep"), true))
                        reminders.ClearAll();
                }));
            }
            TactilePopupMenu.ShowBelow(this, btnAlmClr.RectangleToScreen(btnAlmClr.ClientRectangle), items, pal, uiScale, S(350));
        }

        void UpdateAlarmLabel()
        {
            if (IsDisposed) return;
            if (IsHandleCreated && InvokeRequired) { BeginInvoke((Action)UpdateAlarmLabel); return; }
            if (reminders == null || reminders.ActiveReminders.Count == 0)
            {
                lblAlarmStatus.ForeColor = pal.Muted;
                lblAlarmStatus.Text = I18n.T("暂无闹钟", "No timers");
            }
            else
            {
                lblAlarmStatus.ForeColor = pal.Accent;
                ReminderItem next = reminders.ActiveReminders[0];
                lblAlarmStatus.Text = reminders.ActiveReminders.Count + I18n.T(" 个 · 下次 ", " set · Next ") +
                    next.FireAt.ToString(next.FireAt.Date == DateTime.Today ? "HH:mm:ss" : I18n.T("MM月dd日 HH:mm", "MMM d HH:mm"), System.Globalization.CultureInfo.InvariantCulture) + "  " + next.Label;
            }
        }

        void SyncInputsFromSettings()
        {
            syncingInputs = true;
            LoadModelForm();
            LoadExtraServices();
            segPersona.SetSelectedSilent(settings.AiPersona == 1 ? 1 : 0);

            segVoiceAutoSpeak.SetSelectedSilent(settings.VoiceAutoSpeak ? 0 : 1);
            segVoiceAutoSend.SetSelectedSilent(settings.VoiceAutoSend ? 1 : 0);
            segVoiceRate.SetSelectedSilent((int)MathUtil.Clamp(settings.VoiceRateIndex, 0, 2));
            int vIdx = 0;
            if (!string.IsNullOrEmpty(settings.VoiceName))
            {
                for (int i = 1; i < installedVoices.Count; i++)
                    if (string.Equals(installedVoices[i], settings.VoiceName, StringComparison.OrdinalIgnoreCase)) { vIdx = i; break; }
            }
            cbVoiceName.SetSelectedIndexSilent(vIdx);
            syncingInputs = false;
            RefreshAssistantStatus();
            UpdateAlarmLabel();
            RefreshTodoList();
            StyleChildControls();
        }

        void StyleChildControls()
        {
            SyncComposerInputStyle();
            chatSelectBox.BackColor = chatSelectIsUser ? GetUserBubbleFill() : pal.Surface;
            chatSelectBox.ForeColor = pal.Text;

            workshopViewport.BackColor = pal.WindowBg;
            workshopCanvas.BackColor = pal.WindowBg;
            lblWsChatTitle.ForeColor = pal.Text; lblWsChatTitle.BackColor = Color.Transparent;
            lblWsChatDesc.ForeColor = pal.SubText; lblWsChatDesc.BackColor = Color.Transparent;
            lblWsPaintTitle.ForeColor = pal.Text; lblWsPaintTitle.BackColor = Color.Transparent;
            lblWsPaintSub.ForeColor = pal.Muted; lblWsPaintSub.BackColor = Color.Transparent;
            lblPaintStatus.BackColor = Color.Transparent;
            if (lblPaintStatus.ForeColor != pal.Success && lblPaintStatus.ForeColor != pal.Danger && lblPaintStatus.ForeColor != pal.Accent)
                lblPaintStatus.ForeColor = pal.Muted;
            tbPaintPrompt.ApplyPalette(pal);
            btnWsOpenChat.ApplyPalette(pal);
            btnWsImport.ApplyPalette(pal);
            btnRunPaint.ApplyPalette(pal);
            btnRunPaint.AccentColor = Inks[2];
            foreach (PillButton pb in wsTagBtns)
                pb.ApplyTheme(false, pal.SurfaceWell, pal.Hairline, pal.PrimaryFill, pal.AccentSoft, pal.Text, pal.PrimaryText, pal.SubText);

            tbMarketSearch.ApplyPalette(pal);

            prefsViewport.BackColor = pal.WindowBg;
            prefsCanvas.BackColor = pal.WindowBg;
            SyncPetSize();
            foreach (RoundSegmented seg in new[] { segPersona, segVoiceAutoSpeak, segVoiceAutoSend, segVoiceRate })
                seg.ApplyPalette(pal);
            // 设置卡片内是纯色。子控件直接用卡片底色，避免每个透明控件再重绘整张卡片。
            // 语音提示的下边缘与高级配置分隔线重合，这一行需要透出分隔线。
            foreach (Control child in prefsCanvas.Controls)
                child.BackColor = child == lblVoiceHint ? Color.Transparent : pal.Surface;
            foreach (Label l in new[] { lblAlarmsTitle, lblTodosTitle, lblImgSection, lblVoiceCloudTitle })
                l.ForeColor = pal.Text;
            foreach (Label l in new[] { lblAssistSafe, lblAssistCost, lblProv, lblUrl, lblMod, lblKey, lblImg, lblImgMod, lblImgKey, lblPers, lblVoiceAutoSpeak, lblVoiceAutoSend, lblVoicePick, lblVoiceRate, lblVoiceCloudUrl, lblVoiceCloudAsr, lblVoiceCloudTts, lblVoiceCloudVoice, lblVoiceCloudKey })
                l.ForeColor = pal.SubText;
            foreach (Label l in new[] { lblAiTip, lblAlarmHint, lblKeyFoot, lblVoiceHint })
                l.ForeColor = pal.Muted;
            if (string.IsNullOrEmpty(lblTestStatus.Text)) lblTestStatus.ForeColor = pal.SubText;

            cbProvider.ApplyPalette(pal);
            cbVoiceName.ApplyPalette(pal);
            foreach (RoundInputBox ib in new[] { tbUrl, tbModel, tbKey, tbImgUrl, tbImgModel, tbImgKey, tbTodo, tbVoiceCloudUrl, tbVoiceCloudAsr, tbVoiceCloudTts, tbVoiceCloudVoice, tbVoiceCloudKey })
                ib.ApplyPalette(pal);

            foreach (PillButton pb in new[] { btnToggleKeyVis, btnTestAi, btnResetModel, btnSaveImage, btnSaveVoice, btnVoiceTest, btnAlm3, btnAlm10, btnAlm25, btnAlmClr, btnAutoTasks, btnInbox, btnAddTodo, btnClearDone })
            {
                pb.ApplyPalette(pal);
                if (pb.Variant == PillVariant.Primary) pb.AccentColor = Inks[3];
            }

            workshopCanvas.Invalidate();
            prefsCanvas.Invalidate();
        }

        void OnRunAiPaintClick(object sender, EventArgs e)
        {
            string prompt = tbPaintPrompt.RealText.Trim();
            if (string.IsNullOrEmpty(prompt))
            {
                lblPaintStatus.ForeColor = pal.Danger;
                lblPaintStatus.Text = I18n.T("先写一句你想画的小动物样子吧", "Describe the pet you want first.");
                return;
            }
            string url = !string.IsNullOrWhiteSpace(settings.AiImgUrl) ? settings.AiImgUrl : settings.AiBaseUrl;
            string key = AiClient.ServiceKey(url, settings.AiImgKey, settings);
            string mod = string.IsNullOrWhiteSpace(settings.AiImgModel) ? "Kwai-Kolors/Kolors" : settings.AiImgModel;
            if (string.IsNullOrWhiteSpace(key) && !HiveEngineHost.IsLocalhostUrl(url))
            {
                lblPaintStatus.ForeColor = pal.Danger;
                lblPaintStatus.Text = I18n.T("请在「偏好设置 → 高级配置」填写画图服务的密钥，或导入本机图片", "Add an image API key in Settings or import an image.");
                return;
            }

            LeaderBotView target = GetDressTargetLeader();
            string targetId = target == null ? "" : target.Id;
            btnRunPaint.Enabled = false;
            lblPaintStatus.ForeColor = pal.Accent;
            lblPaintStatus.Text = I18n.T("正在画同一只宠物的 9 个动作，画完自动去底…", "Drawing up to nine poses and removing the background…");
            AiClient.GeneratePetSpriteAsync(url, key, mod, prompt,
                delegate(byte[] png, bool animated)
                {
                    if (IsDisposed) return;
                    BeginInvoke((Action)delegate
                    {
                        btnRunPaint.Enabled = true;
                        string shortName = prompt.Length > 7 ? prompt.Substring(0, 7) : prompt;
                        string subtitle = animated ? I18n.T("绘图定制 · 9 个动作", "Illustration · 9 poses")
                            : I18n.T("绘图定制 · 单张贴图", "Illustration · Single pose");
                        PetSpec created = PetSpec.FromSpriteImage(shortName, subtitle, "", "");
                        if (SaveAndDressSprite(created, png, targetId))
                            lblPaintStatus.Text = animated ? I18n.T("造型已保存，9 个动作已就绪", "Saved to your collection with 9 poses.") :
                                I18n.T("未识别出整套动作，已保存为单张造型", "Saved a single pose. No complete sheet found.");
                    });
                },
                delegate(string err)
                {
                    if (IsDisposed) return;
                    BeginInvoke((Action)delegate { btnRunPaint.Enabled = true; lblPaintStatus.ForeColor = pal.Danger; lblPaintStatus.Text = err; });
                });
        }

        // ==================== FONTS & LAYOUT ====================

        float DetectWindowDpi()
        {
            Point pt = Cursor.Position;
            float dpi = DesktopPet.DetectDpi(pt);
            realDpi = (float)MathUtil.Clamp(dpi, 1.0, 2.5);
            Rectangle wa = Screen.FromPoint(pt).WorkingArea;
            float maxFit = Math.Min((wa.Width * 0.92f) / BaseWidth, (wa.Height * 0.90f) / BaseHeight);
            return (float)MathUtil.Clamp(Math.Min(dpi, maxFit), 1.0, 2.5);
        }

        int S(int px) { return (int)Math.Round(px * uiScale); }

        void RebuildFonts(float fontScale)
        {
            if (fPageTitle != null && Math.Abs(fontScale - lastFontScale) < 0.005f) return;
            lastFontScale = fontScale;

            fPageTitle = UiFonts.GetPx(23f * fontScale, FontStyle.Bold);
            fSectionTitle = UiFonts.Medium(17f * fontScale);
            fBrand = UiFonts.GetPx(18f * fontScale, FontStyle.Bold);
            fStageName = UiFonts.GetPx(18.0f * fontScale, FontStyle.Bold);
            fCardTitle = UiFonts.Medium(16f * fontScale);
            fChatBody = UiFonts.Reading(fontScale);
            fChatBold = UiFonts.GetPx(17.0f * fontScale, FontStyle.Bold);
            fChatH1 = UiFonts.GetPx(20.4f * fontScale, FontStyle.Bold);
            fChatH2 = UiFonts.GetPx(18.6f * fontScale, FontStyle.Bold);
            fChatH3 = UiFonts.GetPx(17.4f * fontScale, FontStyle.Bold);
            fChatMono = UiFonts.GetPx("Consolas", 14.5f * fontScale, FontStyle.Regular);
            fChatLink = UiFonts.GetPx(17.0f * fontScale, FontStyle.Underline);
            fNav = UiFonts.RowTitle(fontScale);
            fBody = UiFonts.GetPx(15.0f * fontScale);
            fBodyStrike = UiFonts.GetPx(15.0f * fontScale, FontStyle.Strikeout);
            fSmall = UiFonts.Note(fontScale);
            fMicro = UiFonts.Caption(fontScale);
            fShortcut = UiFonts.Keycap(13.5f * fontScale);

            chatInput.Font = fChatBody;
            chatSelectBox.Font = fChatBody;
            tbMarketSearch.Font = fSmall;

            foreach (Control c in new Control[] { lblWsChatTitle, lblWsPaintTitle, lblAlarmsTitle, lblTodosTitle, lblImgSection, lblVoiceCloudTitle })
                c.Font = fCardTitle;
            foreach (Control c in new Control[] { btnWsOpenChat, btnRunPaint, btnAddTodo, btnTestAi, btnVoiceTest, btnAutoTasks, btnInbox })
                c.Font = fNav;
            foreach (Control c in new Control[] { tbPaintPrompt, btnWsImport, cbProvider, cbVoiceName, tbUrl, tbModel, tbKey, tbImgUrl, tbImgModel, tbImgKey, tbTodo, tbVoiceCloudUrl, tbVoiceCloudAsr, tbVoiceCloudTts, tbVoiceCloudVoice, tbVoiceCloudKey })
                c.Font = fBody;
            foreach (Control c in new Control[] { lblWsChatDesc, lblWsPaintSub, lblPaintStatus, lblAssistStatus, lblAssistSafe, lblAssistCost, lblAlarmStatus, lblProv, lblUrl, lblMod, lblKey, lblImg, lblImgMod, lblImgKey, lblPers, lblTestStatus, lblVoiceAutoSpeak, lblVoiceAutoSend, lblVoicePick, lblVoiceRate, lblVoiceCloudUrl, lblVoiceCloudAsr, lblVoiceCloudTts, lblVoiceCloudVoice, lblVoiceCloudKey, btnToggleKeyVis, btnAlm3, btnAlm10, btnAlm25, btnAlmClr, btnClearDone, btnResetModel, btnSaveImage, btnSaveVoice })
                c.Font = fSmall;
            foreach (Control c in new Control[] { lblAlarmHint, lblKeyFoot, lblVoiceHint, lblAiTip })
                c.Font = fMicro;
            foreach (PillButton b in wsTagBtns) b.Font = fSmall;

            foreach (RoundSegmented seg in new[] { segPersona, segVoiceAutoSpeak, segVoiceAutoSend, segVoiceRate })
            { seg.Font = fSmall; seg.BoldFont = fNav; }
        }

        void RebuildLayout(float scale)
        {
            bool sameScale = Math.Abs(scale - uiScale) <= 0.005f;
            int keepW = (sameScale && winW >= 600) ? winW : 0;
            int keepH = (sameScale && winH >= 400) ? winH : 0;
            if (!sameScale && WindowState == FormWindowState.Maximized && ClientSize.Width >= 600 && ClientSize.Height >= 400)
            {
                keepW = ClientSize.Width;
                keepH = ClientSize.Height;
            }
            RebuildLayout(scale, keepW, keepH);
        }

        void RebuildLayout(float scale, int overrideW, int overrideH)
        {
            uiScale = (float)MathUtil.Clamp(scale, 1.0, 2.5);
            winW = overrideW > 0 ? overrideW : S(BaseWidth);
            winH = overrideH > 0 ? overrideH : S(BaseHeight);

            if (overrideW == 0 && overrideH == 0 && WindowState == FormWindowState.Normal)
            {
                Point probePt = (Visible && IsWindowOnAnyScreen()) ? new Point(Left + Math.Max(1, Width) / 2, Top + Math.Max(1, Height) / 2) : Cursor.Position;
                Rectangle wa = Screen.FromPoint(probePt).WorkingArea;
                int marginX = Math.Max(12, S(14));
                int marginTop = Math.Max(10, S(12));
                int marginBot = Math.Max(14, S(14));
                winW = Math.Min(winW, Math.Max(600, wa.Width - marginX * 2));
                winH = Math.Min(winH, Math.Max(480, wa.Height - marginTop - marginBot));
            }

            // 跨屏时 Windows 推荐的尺寸可能已被工作区截短，不能仍按原比例布置所有列。
            float fit = Math.Min(winW / 980f, winH / 640f);
            uiScale = Math.Min(uiScale, Math.Max(0.85f, fit));
            int minW = S(980), minH = S(640);
            RebuildFonts(Math.Min(Math.Max(uiScale, realDpi), uiScale * 1.10f));

            inRebuildLayout = true;
            try
            {
                Size desiredMin = new Size(Math.Min(minW, winW), Math.Min(minH, winH));
                if (MinimumSize != desiredMin) MinimumSize = desiredMin;
                if (WindowState != FormWindowState.Maximized && (Size.Width != winW || Size.Height != winH))
                    Size = new Size(winW, winH);
            }
            finally
            {
                inRebuildLayout = false;
            }

            int sideW = Math.Min(S(LeftRailWidth), Math.Max(S(248), winW / 4));
            rSidebar = new Rectangle(0, 0, sideW, winH);
            languageButton = new Rectangle(sideW - S(75), S(19), S(67), S(32));
            rDragTop = new Rectangle(0, 0, winW, S(64));

            // Top-right crisp window controls: Minimize (—), Maximize/Restore (□), Close/Hide (×)
            int wcSz = S(28);
            rCloseBtn = new Rectangle(winW - S(42), S(16), wcSz, wcSz);
            rMaxBtn = new Rectangle(rCloseBtn.Left - S(4) - wcSz, S(16), wcSz, wcSz);
            rMinBtn = new Rectangle(rMaxBtn.Left - S(4) - wcSz, S(16), wcSz, wcSz);

            LayoutRail();

            int mainX = sideW;
            int mainW = winW - sideW;

            chatInput.Visible = (activeTab == 0);
            if (chatSelectBox.Visible) DismissChatSelectBox();
            tbMarketSearch.Visible = (activeTab == 1);
            workshopViewport.Visible = (activeTab == 2 && dressSubView == 2);
            prefsViewport.Visible = (activeTab == 3);

            LayoutChatTab(mainX, mainW);
            LayoutMarketTab(mainX, mainW);
            LayoutDressTab(mainX, mainW);
            LayoutPrefsTab(mainX, mainW);
            LayoutA2ATab(mainX, mainW);

            chatLayoutDirty = true;
            a2aLayoutDirty = true;
        }

        void LayoutChatTab(int mainX, int mainW)
        {
            int hdrH = S(68);
            int rosterW = rSidebar.Width - 1;
            int rosterTop = sectionBounds.Top;
            int headerH = S(winH >= S(690) ? 48 : 42);
            rRosterPane = new Rectangle(0, rosterTop, rosterW, sectionBounds.Height);
            rRosterHeader = new Rectangle(0, rosterTop, rosterW, headerH);
            rRosterAddBtn = new Rectangle(rosterW - S(86), rosterTop + (headerH - S(30)) / 2, S(68), S(30));
            rNewChat = new Rectangle(S(16), sectionBounds.Bottom - S(38), rosterW - S(114), S(36));
            rHistory = new Rectangle(rNewChat.Right + S(8), rNewChat.Top, S(74), rNewChat.Height);
            rRosterListViewport = Rectangle.FromLTRB(0, rRosterHeader.Bottom, rosterW, rNewChat.Top - S(8));
            int rosterH = rRosterListViewport.Height - S(6);
            rosterRowH = FitRows(ref rosterH, S(72), S(61)) - S(6);
            rRosterListViewport.Height = rosterH + S(6);
            rRosterScrollTrack = new Rectangle(rosterW - S(12), rRosterListViewport.Top + S(4), S(10), rRosterListViewport.Height - S(8));

            int chatX = mainX;
            int chatW = winW - chatX;
            rChatPane = new Rectangle(chatX, 0, chatW, winH);
            rChatHeader = new Rectangle(chatX, 0, chatW, hdrH);

            // 右端预留系统窗口按钮。
            int ctrlH = S(32), ctrlY = S(16), gap = S(6);
            int rightEdge = rMinBtn.Left - S(14);
            int moreW = S(36), voiceW = S(68), petW = S(68), depW = S(86);
            rChatHdrMoreBtn = new Rectangle(rightEdge - moreW, ctrlY, moreW, ctrlH);
            rChatHdrVoiceBtn = new Rectangle(rChatHdrMoreBtn.Left - gap - voiceW, ctrlY, voiceW, ctrlH);
            rChatHdrPetBtn = new Rectangle(rChatHdrVoiceBtn.Left - gap - petW, ctrlY, petW, ctrlH);
            rChatHdrDeployBtn = new Rectangle(rChatHdrPetBtn.Left - gap - depW, ctrlY, depW, ctrlH);

            // 输入和工具栏共用卡片，附件位于文字上方。
            int compMarginX = S(20), compMarginBot = S(16);
            int attachStripH = AttachmentCount > 0 ? S(36) : 0;
            int compH = S(154) + attachStripH;
            rComposerCard = new Rectangle(chatX + compMarginX, winH - compMarginBot - compH, chatW - compMarginX * 2, compH);

            int toolH = S(34);
            int toolY = rComposerCard.Bottom - S(46);
            int wellTop = rComposerCard.Top + S(10) + attachStripH;
            int wellH = toolY - S(5) - wellTop;
            rComposerInputWell = new Rectangle(rComposerCard.Left + S(12), wellTop, Math.Max(S(80), rComposerCard.Width - S(24)), wellH);

            int inputPadX = S(10), inputPadY = S(6);
            int inputH = UiFonts.WholeRows(chatInput, Math.Max(S(80), rComposerInputWell.Height - inputPadY * 2));
            chatInput.SetBounds(rComposerInputWell.Left + inputPadX, rComposerInputWell.Top + (rComposerInputWell.Height - inputH) / 2, Math.Max(S(60), rComposerInputWell.Width - inputPadX * 2), inputH);

            rComposerAttachBtn = new Rectangle(rComposerCard.Left + S(14), toolY, S(86), toolH);
            int vBtnW = studioVoiceListening ? S(92) : S(68);
            rComposerVoiceBtn = new Rectangle(rComposerAttachBtn.Right + S(8), toolY, vBtnW, toolH);
            rComposerSendBtn = new Rectangle(rComposerCard.Right - S(14) - S(80), toolY, S(80), toolH);

            // Optional calm warm-apricot Demo Mode Banner right above the chat stream
            int streamTop = hdrH;
            if (IsDemoBannerActive())
            {
                int banH = S(38);
                rDemoBanner = new Rectangle(chatX + S(16), hdrH + S(8), Math.Max(S(180), chatW - S(32)), banH);
                int bBtnW = S(104), bBtnH = S(26);
                rDemoBannerBtn = new Rectangle(rDemoBanner.Right - S(10) - bBtnW, rDemoBanner.Top + (banH - bBtnH) / 2, bBtnW, bBtnH);
                streamTop = rDemoBanner.Bottom + S(4);
            }
            else
            {
                rDemoBanner = Rectangle.Empty;
                rDemoBannerBtn = Rectangle.Empty;
            }

            // Middle live conversation stream (inset scrollbar right of 6px resize border)
            int streamH = Math.Max(S(100), rComposerCard.Top - streamTop - S(10));
            rChatStreamViewport = new Rectangle(chatX, streamTop, chatW, streamH);
            rChatScrollTrack = new Rectangle(rChatStreamViewport.Right - S(18), streamTop + S(8), S(12), Math.Max(S(24), streamH - S(16)));

            // 回到底部放在输入栏的操作区，长回复和附件始终可读、可点击。
            rChatScrollBottomBtn = new Rectangle(rComposerSendBtn.Left - S(116), toolY, S(102), toolH);

            if (WideStarters)
            {
                int cardH = S(streamH < S(325) ? 88 : 102), gapX = S(14);
                int cardW = Math.Min(S(210), (chatW - S(74) - 2 * gapX) / 3);
                int left = chatX + (chatW - 3 * cardW - 2 * gapX) / 2;
                int above = streamH < S(325) ? S(116) : S(182);
                int top = streamTop + (streamH - cardH + above) / 2;
                for (int i = 0; i < 3; i++)
                    rChatStarterBtns[i] = new Rectangle(left + i * (cardW + gapX), top, cardW, cardH);
                return;
            }
            int stW = Math.Min(S(372), rChatStreamViewport.Width - S(52));
            int stH = streamH < S(325) ? S(37) : S(44), stGap = S(8);
            int stX = rChatStreamViewport.Left + (rChatStreamViewport.Width - stW) / 2;
            int blockAbove = streamH < S(325) ? S(109) : S(152);
            int stStartY = streamTop + (streamH - stH * 3 - stGap * 2 + blockAbove) / 2;
            for (int i = 0; i < 3; i++)
                rChatStarterBtns[i] = new Rectangle(stX, stStartY + i * (stH + stGap), stW, stH);
        }

        void LayoutMarketTab(int mainX, int mainW)
        {
            int padX = S(28);
            int x = mainX + padX;
            int w = mainW - padX * 2;

            int topBtnY = S(18), topBtnH = S(32);
            int rightEdge = rMinBtn.Left - S(14);
            rMarketRefreshBtn = new Rectangle(rightEdge - S(72), topBtnY, S(72), topBtnH);
            rMarketImportEggBtn = new Rectangle(rMarketRefreshBtn.Left - S(8) - S(158), topBtnY, S(158), topBtnH);

            // Section 1: 2x2 Expert Packs
            int packTop = S(116), gap = S(16);
            int packW = (w - gap) / 2;
            int packH = S(winH >= S(690) ? 130 : 124);
            for (int i = 0; i < 4; i++)
            {
                Rectangle pc = new Rectangle(x + (i % 2) * (packW + gap), packTop + (i / 2) * (packH + gap), packW, packH);
                rPackCards[i] = pc;
                int by = pc.Bottom - S(42), bh = S(32);
                int launchW = S(98), listenW = S(66);
                rPackLaunchBtns[i] = new Rectangle(pc.Right - S(16) - launchW, by, launchW, bh);
                rPackListenBtns[i] = new Rectangle(rPackLaunchBtns[i].Left - S(8) - listenW, by, listenW, bh);
            }

            // Section 2: Compact search box + category filter pills + Official Assistants scrollable porcelain card
            int sec2HdrY = packTop + packH * 2 + gap + S(16);
            int filterBarY = sec2HdrY;
            int filterH = S(32);
            int searchW = Math.Min(S(220), Math.Max(S(150), (int)(w * 0.28f)));
            tbMarketSearch.CornerRadius = S(9);
            tbMarketSearch.PadX = S(10);
            tbMarketSearch.SetBounds(x + w - searchW, filterBarY, searchW, filterH);

            LayoutSections(rMarketCatBtns);

            int offTop = filterBarY + filterH + S(10);
            int offH = Math.Max(S(140), winH - offTop - S(20));
            rMarketOfficialCard = new Rectangle(x, offTop, w, offH);
            int listH = offH - 2 * S(6);
            officialRowHeight = FitRows(ref listH, S(OfficialRowBaseH), S(64));
            rMarketOfficialViewport = new Rectangle(x + S(6), offTop + (offH - listH) / 2, w - S(22), listH);
            rMarketOfficialTrack = new Rectangle(rMarketOfficialCard.Right - S(14), offTop + S(8), S(12), offH - S(16));
        }

        void LayoutDressTab(int mainX, int mainW)
        {
            int padY = S(20), leftPad = S(22);
            int stageW = Math.Min(S(300), (int)(mainW * 0.34f));
            rStageShell = new Rectangle(mainX + leftPad, padY, stageW, winH - padY * 2);
            rStagePlay = new Rectangle(rStageShell.Left + S(10), rStageShell.Top + S(10), stageW - S(20), Math.Max(S(260), rStageShell.Height - S(268)));
            rSoundBtn = new Rectangle(rStagePlay.Right - S(72), rStagePlay.Top + S(10), S(62), S(26));

            int qLeft = rStageShell.Left + S(12), qFullW = stageW - S(24), qH = S(32), qGap = S(5);
            int q1Y = rStageShell.Bottom - S(118);
            int qW = (qFullW - qGap * 3) / 4;
            for (int i = 0; i < 4; i++)
            {
                int bx = qLeft + i * (qW + qGap);
                int bw = (i == 3) ? (qLeft + qFullW - bx) : qW;
                rStageQuickBtns[i] = new Rectangle(bx, q1Y, bw, qH);
            }

            int q2Y = q1Y + qH + S(8), randW = Math.Min(S(88), qFullW / 3);
            int q2Avail = qFullW - randW - qGap;
            int q2W = (q2Avail - qGap * 2) / 3;
            for (int i = 0; i < 3; i++)
            {
                int bx = qLeft + i * (q2W + qGap);
                int bw = (i == 2) ? (qLeft + q2Avail - bx) : q2W;
                rStageQuickBtns2[i] = new Rectangle(bx, q2Y, bw, qH);
            }
            rStageRandomBtn = new Rectangle(qLeft + q2Avail + qGap, q2Y, randW, qH);

            // Right side of Tab 2
            int rx = rStageShell.Right + S(26);
            int rw = winW - rx - S(26);

            LayoutSections(rDressSubBtns);
            int contentTop = S(94);
            int contentBottom = winH - S(22);

            // Sub-view 0: 选造型
            int pfW = S(210);
            rPetFilterTrack = new Rectangle(rx, contentTop, pfW, S(32));
            int pfw = pfW / 3;
            for (int i = 0; i < 3; i++)
                rPetFilterBtns[i] = new Rectangle(rPetFilterTrack.Left + i * pfw, rPetFilterTrack.Top, i == 2 ? pfW - pfw * 2 : pfw, rPetFilterTrack.Height);

            int petGridTop = contentTop + S(44);
            int btnBarH = S(38);
            int petGridH = Math.Max(S(140), contentBottom - petGridTop - btnBarH - S(12));
            petCardHeight = FitRows(ref petGridH, S(PetChoiceHeight) + S(12), S(88)) - S(12);
            rPetGridViewport = new Rectangle(rx, petGridTop, rw - S(16), petGridH);
            rPetScrollTrack = new Rectangle(rx + rw - S(13), petGridTop + S(4), S(12), petGridH - S(8));

            int bHalf = (rw - S(12)) / 2;
            rRandomPetBtn = new Rectangle(rx, contentBottom - btnBarH, bHalf, btnBarH);
            rGoWorkshopBtn = new Rectangle(rx + bHalf + S(12), contentBottom - btnBarH, rw - bHalf - S(12), btnBarH);

            // Sub-view 1: 动作秀
            int afW = Math.Min(S(296), rw - S(124));
            rActionFilterTrack = new Rectangle(rx, contentTop, afW, S(32));
            int afw = afW / 3;
            for (int i = 0; i < 3; i++)
                rActionFilterBtns[i] = new Rectangle(rActionFilterTrack.Left + i * afw, rActionFilterTrack.Top, i == 2 ? afW - afw * 2 : afw, rActionFilterTrack.Height);
            rActionRandomBtn = new Rectangle(rx + rw - S(112), contentTop, S(112), S(32));

            int actGridTop = contentTop + S(44);
            int actGridH = Math.Max(S(140), contentBottom - actGridTop);
            actionCardHeight = FitRows(ref actGridH, S(68) + S(10), S(69)) - S(10);
            rActionGridViewport = new Rectangle(rx, actGridTop, rw - S(16), actGridH);
            rActionScrollTrack = new Rectangle(rx + rw - S(13), actGridTop + S(4), S(12), actGridH - S(8));

            // Sub-view 2: 造宠与指针 (smooth scroll host)
            int wsVpW = rw - S(16);
            int wsVpH = Math.Max(S(160), contentBottom - contentTop);
            workshopViewport.SetBounds(rx, contentTop, wsVpW, wsVpH);
            rWorkshopScrollTrack = new Rectangle(rx + rw - S(13), contentTop + S(4), S(12), wsVpH - S(8));
            LayoutWorkshopCanvas(wsVpW, wsVpH);
        }

        void LayoutWorkshopCanvas(int vpW, int vpH)
        {
            int px = S(20), iw = vpW - px * 2;

            // Card A: 造宠工坊
            int cATop = S(2);
            int btnChatW = S(126);
            lblWsChatTitle.SetBounds(px, cATop + S(16), iw - btnChatW - S(12), S(24));
            lblWsChatDesc.SetBounds(px, cATop + S(43), iw - btnChatW - S(12), S(22));
            btnWsOpenChat.CornerRadius = S(9);
            btnWsOpenChat.SetBounds(vpW - px - btnChatW, cATop + S(22), btnChatW, S(34));

            int paintY = cATop + S(84);
            lblWsPaintTitle.SetBounds(px, paintY, iw / 2, S(24));
            lblWsPaintSub.SetBounds(px + iw / 2, paintY + S(2), iw / 2, S(22));

            int boxY = paintY + S(32), boxH = S(108);
            tbPaintPrompt.CornerRadius = S(10); tbPaintPrompt.PadX = S(12); tbPaintPrompt.PadY = S(10);
            tbPaintPrompt.SetBounds(px, boxY, iw, boxH);

            int tagY = boxY + boxH + S(12), tagGap = S(8), tagW = (iw - tagGap * 4) / 5;
            for (int i = 0; i < 5; i++)
            {
                wsTagBtns[i].CornerRadius = S(8);
                wsTagBtns[i].SetBounds(px + i * (tagW + tagGap), tagY, tagW, S(30));
            }

            lblPaintStatus.SetBounds(px, tagY + S(39), iw, S(22));
            int actY = tagY + S(68);
            btnWsImport.CornerRadius = S(9); btnWsImport.SetBounds(px, actY, S(142), S(36));
            btnRunPaint.CornerRadius = S(9); btnRunPaint.SetBounds(vpW - px - S(130), actY, S(130), S(36));
            rWsCardA = new Rectangle(S(2), cATop, vpW - S(4), actY + S(36) + S(18) - cATop);

            // Card B: 逗宠指针
            int cBTop = rWsCardA.Bottom + S(16);
            int toyTop = cBTop + S(52);
            int toyGap = S(10), toyW = (iw - toyGap * 2) / 3, toyH = S(58);
            for (int i = 0; i < 6; i++)
                rToyCards[i] = new Rectangle(px + (i % 3) * (toyW + toyGap), toyTop + (i / 3) * (toyH + toyGap), toyW, toyH);

            int custY = toyTop + 2 * (toyH + toyGap) + S(2);
            rToyCustomCard = new Rectangle(px, custY, iw, S(48));
            rToyCustomPickBtn = new Rectangle(rToyCustomCard.Right - S(112), custY + S(9), S(100), S(30));

            int swY = rToyCustomCard.Bottom + S(14);
            rLaserChk = new Rectangle(px, swY, iw, S(44));
            rToyReactChk = new Rectangle(px, swY + S(44), iw, S(44));
            int cBEnd = rToyReactChk.Bottom + S(36);
            rWsCardB = new Rectangle(S(2), cBTop, vpW - S(4), cBEnd - cBTop);

            int totalH = rWsCardB.Bottom + S(12);
            dressWorkshopScroll.SetMetrics(vpH, totalH, rWorkshopScrollTrack);
            workshopCanvas.SetBounds(0, -dressWorkshopScroll.OffsetPx, vpW, totalH);
        }

        void LayoutPrefsTab(int mainX, int mainW)
        {
            int colW = Math.Min(S(760), mainW - S(64));
            int colX = mainX + (mainW - colW) / 2;

            rPrefsJumpTrack = LayoutSections(rPrefsJumpBtns);
            int vpTop = S(88);
            int vpH = Math.Max(S(160), winH - vpTop - S(16));
            prefsViewport.SetBounds(colX, vpTop, colW, vpH);
            rPrefsScrollTrack = new Rectangle(Math.Min(winW - S(20), colX + colW + S(8)), vpTop + S(6), S(12), vpH - S(12));

            LayoutPrefsCanvas(colW, vpH);
        }

        void LayoutTwoColInputs(int px, int y, int half, int ctrlH, Label l1, RoundInputBox tb1, Label l2, RoundInputBox tb2)
        {
            l1.SetBounds(px, y, half, S(21));
            tb1.CornerRadius = S(10); tb1.PadX = S(12); tb1.SetBounds(px, y + S(27), half, ctrlH);
            int rx = px + half + S(16);
            l2.SetBounds(rx, y, half, S(21));
            tb2.CornerRadius = S(10); tb2.PadX = S(12); tb2.SetBounds(rx, y + S(27), half, ctrlH);
        }

        void LayoutPrefsCanvas(int w, int vpH)
        {
            int px = S(24), iw = w - px * 2, half = (iw - S(16)) / 2;
            int ctrlH = S(40), cardGap = S(24);
            bool adv = prefsAdvancedExpanded;

            // Card 1: 大模型连接
            int c1Top = S(4);
            prefsSectionY[0] = 0;
            int y = c1Top + S(56);
            lblAssistStatus.SetBounds(px, y, iw, S(22));
            int safeW = (int)(iw * 0.62f);
            lblAssistSafe.SetBounds(px + S(14), y + S(28), safeW, S(21));
            lblAssistCost.SetBounds(px + S(14) + safeW, y + S(28), iw - S(14) - safeW, S(21));

            y += S(76);
            lblProv.SetBounds(px, y, iw, S(21));
            cbProvider.CornerRadius = S(10); cbProvider.SetBounds(px, y + S(28), iw, ctrlH);
            lblAiTip.SetBounds(px, y + S(74), iw, S(24));

            y += S(112);
            lblKey.SetBounds(px, y, iw, S(21));
            int testW = S(114), eyeW = S(64);
            int keyW = Math.Max(S(120), iw - testW - eyeW - S(18));
            tbKey.CornerRadius = S(10); tbKey.PadX = S(12); tbKey.SetBounds(px, y + S(28), keyW, ctrlH);
            btnToggleKeyVis.CornerRadius = S(10); btnToggleKeyVis.SetBounds(tbKey.Right + S(8), y + S(28), eyeW, ctrlH);
            btnTestAi.CornerRadius = S(10); btnTestAi.SetBounds(w - px - testW, y + S(28), testW, ctrlH);
            lblTestStatus.SetBounds(px, y + S(73), iw - S(104), S(24));
            btnResetModel.SetBounds(w - px - S(98), y + S(70), S(98), S(30));

            y += S(110);
            lblPers.SetBounds(px, y, S(118), S(34));
            segPersona.CornerRadius = S(10); segPersona.SetBounds(w - px - S(228), y, S(228), S(34));

            y += S(50);
            lblKeyFoot.SetBounds(px, y, iw, S(38));

            y += S(50);
            rPrefsAdvToggle = new Rectangle(px, y, iw, S(36));
            y = rPrefsAdvToggle.Bottom + S(16);

            lblUrl.Visible = tbUrl.Visible = lblMod.Visible = tbModel.Visible = adv;
            btnSaveImage.Visible = btnSaveVoice.Visible = lblImgKey.Visible = tbImgKey.Visible = lblImgSection.Visible = lblImg.Visible = tbImgUrl.Visible = lblImgMod.Visible = tbImgModel.Visible = adv;
            if (adv)
            {
                LayoutTwoColInputs(px, y, half, ctrlH, lblUrl, tbUrl, lblMod, tbModel);
                y += S(82);
                lblImgSection.SetBounds(px, y, iw, S(24));
                LayoutTwoColInputs(px, y + S(32), half, ctrlH, lblImg, tbImgUrl, lblImgMod, tbImgModel);
                lblImgKey.SetBounds(px, y + S(114), iw, S(21));
                tbImgKey.CornerRadius = S(10); tbImgKey.PadX = S(12); tbImgKey.SetBounds(px, y + S(140), iw - S(138), ctrlH);
                btnSaveImage.SetBounds(px + iw - S(126), y + S(140), S(126), ctrlH);
                y += S(190);
            }

            rPrefsCardModel = new Rectangle(S(2), c1Top, w - S(4), y + S(10) - c1Top);

            // Card 2: 语音播报与听写
            int c2Top = rPrefsCardModel.Bottom + cardGap;
            prefsSectionY[1] = Math.Max(0, c2Top - S(4));
            y = c2Top + S(60);
            lblVoiceAutoSpeak.SetBounds(px, y, S(114), S(34));
            segVoiceAutoSpeak.CornerRadius = S(9); segVoiceAutoSpeak.SetBounds(px + S(116), y, half - S(116), S(34));
            lblVoiceAutoSend.SetBounds(px + half + S(16), y, S(114), S(34));
            segVoiceAutoSend.CornerRadius = S(9); segVoiceAutoSend.SetBounds(px + half + S(132), y, half - S(116), S(34));

            y += S(56);
            lblVoicePick.SetBounds(px, y, iw, S(21));
            int tryW = S(112);
            cbVoiceName.CornerRadius = S(10); cbVoiceName.SetBounds(px, y + S(28), iw - tryW - S(12), ctrlH);
            btnVoiceTest.CornerRadius = S(10); btnVoiceTest.SetBounds(w - px - tryW, y + S(28), tryW, ctrlH);

            y += S(84);
            lblVoiceRate.SetBounds(px, y, S(102), S(34));
            segVoiceRate.CornerRadius = S(9); segVoiceRate.SetBounds(px + S(106), y, S(254), S(34));
            lblVoiceHint.SetBounds(px, y + S(48), iw, S(34));
            y += S(94);

            lblVoiceCloudTitle.Visible = lblVoiceCloudUrl.Visible = tbVoiceCloudUrl.Visible =
                lblVoiceCloudAsr.Visible = tbVoiceCloudAsr.Visible =
                lblVoiceCloudTts.Visible = tbVoiceCloudTts.Visible =
                lblVoiceCloudVoice.Visible = tbVoiceCloudVoice.Visible =
                lblVoiceCloudKey.Visible = tbVoiceCloudKey.Visible = adv;

            if (adv)
            {
                lblVoiceCloudTitle.SetBounds(px, y, iw, S(24));
                LayoutTwoColInputs(px, y + S(32), half, ctrlH, lblVoiceCloudUrl, tbVoiceCloudUrl, lblVoiceCloudAsr, tbVoiceCloudAsr);
                LayoutTwoColInputs(px, y + S(114), half, ctrlH, lblVoiceCloudTts, tbVoiceCloudTts, lblVoiceCloudVoice, tbVoiceCloudVoice);
                lblVoiceCloudKey.SetBounds(px, y + S(196), iw, S(21));
                tbVoiceCloudKey.CornerRadius = S(10); tbVoiceCloudKey.PadX = S(12); tbVoiceCloudKey.SetBounds(px, y + S(224), iw - S(138), ctrlH);
                btnSaveVoice.SetBounds(px + iw - S(126), y + S(224), S(126), ctrlH);
                y += S(274);
            }

            rPrefsCardVoice = new Rectangle(S(2), c2Top, w - S(4), y + S(10) - c2Top);

            // Card 3: 日常闹钟、待办与陪伴偏好
            int c3Top = rPrefsCardVoice.Bottom + cardGap;
            prefsSectionY[2] = Math.Max(0, c3Top - S(4));
            btnAutoTasks.CornerRadius = btnInbox.CornerRadius = S(10);
            btnInbox.SetBounds(w - px - S(238), c3Top + S(12), S(118), S(38));
            btnAutoTasks.SetBounds(w - px - S(112), c3Top + S(12), S(112), S(38));
            y = c3Top + S(60);
            lblAlarmsTitle.SetBounds(px, y, iw / 2, S(24));
            lblAlarmStatus.SetBounds(px + iw / 2, y + S(2), iw / 2, S(22));
            int by = y + S(36), gapA = S(10), clrW = S(82), almW = (iw - clrW - gapA * 3) / 3;
            PillButton[] alms = { btnAlm3, btnAlm10, btnAlm25 };
            for (int i = 0; i < 3; i++) { alms[i].CornerRadius = S(10); alms[i].SetBounds(px + i * (almW + gapA), by, almW, S(34)); }
            btnAlmClr.CornerRadius = S(10); btnAlmClr.SetBounds(w - px - clrW, by, clrW, S(34));
            lblAlarmHint.SetBounds(px, by + S(46), iw, S(22));

            y = by + S(88);
            lblTodosTitle.SetBounds(px, y, iw - S(112), S(24));
            btnClearDone.CornerRadius = S(9); btnClearDone.SetBounds(w - px - S(102), y - S(2), S(102), S(28));
            int iy = y + S(38), addW = S(88);
            tbTodo.CornerRadius = S(10); tbTodo.PadX = S(12); tbTodo.SetBounds(px, iy, iw - addW - S(10), S(38));
            btnAddTodo.CornerRadius = S(10); btnAddTodo.SetBounds(w - px - addW, iy, addW, S(38));

            // Custom-painted porcelain scrollable todo list (zero raw Win32 ListBox!)
            rTodoListCard = new Rectangle(px, iy + S(46), iw, 3 * S(41) + S(8));
            rTodoScrollTrack = new Rectangle(rTodoListCard.Right - S(14), rTodoListCard.Top + S(6), S(10), rTodoListCard.Height - S(12));
            todoScroll.SetRowMetrics(Math.Max(1, rTodoListCard.Height - S(8)), displayedTodos.Count * TodoRowHeight, rTodoScrollTrack, TodoRowHeight);

            // Companion & appearance segmented controls (drawn directly on prefsCanvas)
            y = rTodoListCard.Bottom + S(26);
            int trH = S(36);
            petSizeSlider.SetBounds(px, y, iw, S(142));
            bubbleSizeSlider.SetBounds(px, petSizeSlider.Bottom + S(4), iw, S(142));
            SyncPetSize();
            y = bubbleSizeSlider.Bottom + S(6);
            rSizeTrack = new Rectangle(px, y + S(24), half, trH);
            int s3 = rSizeTrack.Width / 3;
            rSize0 = new Rectangle(rSizeTrack.Left, rSizeTrack.Top, s3, trH);
            rSize1 = new Rectangle(rSizeTrack.Left + s3, rSizeTrack.Top, s3, trH);
            rSize2 = new Rectangle(rSizeTrack.Left + s3 * 2, rSizeTrack.Top, rSizeTrack.Width - s3 * 2, trH);

            rVolTrack = new Rectangle(px + half + S(16), y + S(24), half, trH);
            int vw = rVolTrack.Width / 5;
            for (int i = 0; i < 5; i++)
                rVolBtns[i] = new Rectangle(rVolTrack.Left + i * vw, rVolTrack.Top, i == 4 ? rVolTrack.Width - vw * 4 : vw, trH);

            y = rSizeTrack.Bottom + S(20);
            rFollowModeTrack = new Rectangle(px, y + S(24), half, trH);
            int fw3 = rFollowModeTrack.Width / 3;
            for (int i = 0; i < 3; i++)
                rFollowModeBtns[i] = new Rectangle(rFollowModeTrack.Left + i * fw3, rFollowModeTrack.Top, i == 2 ? rFollowModeTrack.Width - fw3 * 2 : fw3, trH);

            rDockSideTrack = new Rectangle(px + half + S(16), y + S(24), half, trH);
            int dsw = rDockSideTrack.Width / 2;
            rDockSideBtns[0] = new Rectangle(rDockSideTrack.Left, rDockSideTrack.Top, dsw, trH);
            rDockSideBtns[1] = new Rectangle(rDockSideTrack.Left + dsw, rDockSideTrack.Top, rDockSideTrack.Width - dsw, trH);

            y = rFollowModeTrack.Bottom + S(20);
            rThemeTrack = new Rectangle(px, y + S(24), half, trH);
            int tw3 = rThemeTrack.Width / 3;
            for (int i = 0; i < 3; i++)
                rThemeBtns[i] = new Rectangle(rThemeTrack.Left + i * tw3, rThemeTrack.Top, i == 2 ? rThemeTrack.Width - tw3 * 2 : tw3, trH);

            rDockScreenTrack = new Rectangle(px + half + S(16), y + S(24), half, trH);
            int dscrw = rDockScreenTrack.Width / 2;
            rDockScreenBtns[0] = new Rectangle(rDockScreenTrack.Left, rDockScreenTrack.Top, dscrw, trH);
            rDockScreenBtns[1] = new Rectangle(rDockScreenTrack.Left + dscrw, rDockScreenTrack.Top, rDockScreenTrack.Width - dscrw, trH);

            y = rThemeTrack.Bottom + S(20);
            int swRowH = S(46);
            rMelonChk = new Rectangle(px, y, iw, swRowH);
            rWheelChk = new Rectangle(px, y + swRowH, iw, swRowH);
            rTurboChk = new Rectangle(px, y + swRowH * 2, iw, swRowH);
            rAutoStartChk = new Rectangle(px, y + swRowH * 3, iw, swRowH);
            rStealthChk = new Rectangle(px, y + swRowH * 4, iw, swRowH);

            rPrefsCardDaily = new Rectangle(S(2), c3Top, w - S(4), rStealthChk.Bottom + S(14) - c3Top);

            // Card 4: 全局快捷键
            int c4Top = rPrefsCardDaily.Bottom + cardGap;
            prefsSectionY[3] = Math.Max(0, c4Top - S(4));
            rHotkeyResetBtn = new Rectangle(w - px - S(102), c4Top + S(14), S(102), S(28));
            rHotkeyUndoBtn = new Rectangle(rHotkeyResetBtn.Left - S(70), rHotkeyResetBtn.Top, S(66), S(28));
            int hkY = c4Top + S(80), hkRowH = S(winH >= S(666) ? 50 : 46);
            for (int i = 0; i < HotkeySet.Count; i++)
            {
                Rectangle row = new Rectangle(px, hkY + Array.IndexOf(HotkeyOrder, i) * hkRowH, iw, hkRowH);
                rHotkeyRows[i] = row;
                int hotkeyWidth = Math.Min(S(184), iw / 2);
                rHotkeyBtns[i] = new Rectangle(row.Right - S(8) - hotkeyWidth, row.Top + S(8), hotkeyWidth, hkRowH - S(16));
            }
            rAltMiddle = new Rectangle(px, hkY + HotkeySet.Count * hkRowH, iw, hkRowH);
            rHideFullscreen = new Rectangle(px, rAltMiddle.Bottom, iw, hkRowH);
            rPrefsCardHotkeys = new Rectangle(S(2), c4Top, w - S(4), rHideFullscreen.Bottom + S(38) - c4Top);

            int totalH = rPrefsCardHotkeys.Bottom + S(20);
            prefsScroll.SetMetrics(vpH, totalH, rPrefsScrollTrack);
            prefsCanvas.SetBounds(0, -prefsScroll.OffsetPx, w, totalH);
        }

        void LayoutA2ATab(int mainX, int mainW)
        {
            int padX = S(28);
            int colW = Math.Min(S(820), mainW - padX * 2);
            int colX = mainX + (mainW - colW) / 2;

            int topBtnY = S(18), topBtnH = S(32);
            int rightEdge = rMinBtn.Left - S(14);
            rA2ARefreshBtn = new Rectangle(rightEdge - S(72), topBtnY, S(72), topBtnH);

            rA2AJumpTrack = LayoutSections(rA2AJumpBtns);
            int vpTop = S(88);
            int vpH = Math.Max(S(160), winH - vpTop - S(16));
            rA2AViewport = new Rectangle(colX, vpTop, colW, vpH);
            rA2AScrollTrack = new Rectangle(Math.Min(winW - S(20), colX + colW + S(8)), vpTop + S(6), S(12), vpH - S(12));
            a2aLayoutDirty = true;
        }

        void ScrollA2AToSection(int secIdx, bool animate)
        {
            if (a2aLayoutDirty) RebuildA2ALayout();
            int idx = (int)MathUtil.Clamp(secIdx, 0, 3);
            a2aScroll.ScrollTo(a2aSectionY[idx], animate);
            if (animate) WakeAnimTimer();
            Invalidate();
        }

        int GetActiveA2AJumpIndex()
        {
            if (a2aScroll.CanScroll && a2aScroll.MaxOffset - a2aScroll.OffsetPx <= S(18))
                return 3;
            int off = a2aScroll.OffsetPx + S(48);
            for (int i = 3; i >= 0; i--)
                if (off >= a2aSectionY[i]) return i;
            return 0;
        }

        void ScrollPrefsToSection(int sectionIdx, bool animate)
        {
            int idx = (int)MathUtil.Clamp(sectionIdx, 0, 3);
            pendingPrefsSection = idx;
            prefsScroll.ScrollTo(prefsSectionY[idx], animate);
            if (!animate)
                prefsCanvas.Top = -prefsScroll.OffsetPx;
            else
                WakeAnimTimer();
            Invalidate();
        }

        int GetActivePrefsJumpIndex()
        {
            if (prefsScroll.CanScroll && prefsScroll.MaxOffset - prefsScroll.OffsetPx <= S(18))
                return 3;
            int off = prefsScroll.OffsetPx + S(48);
            for (int i = 3; i >= 0; i--)
                if (off >= prefsSectionY[i]) return i;
            return 0;
        }

        // ==================== ANIMATION LOOP (0% IDLE CPU + SCROLLBARS + STAGE) ====================

        Bitmap RenderStagePet(CapyPose pose, PetSpec pet)
        {
            int size = Math.Min(480, CapyRenderer.ClampPixelSize(StageDrawSize));
            // 局部遮挡、悬停和列表滚动可能重复请求同一帧，直接复用舞台已有的位图。
            // 静态快照没有动作时间，不能与实时预览混用。
            if (pose.FxTime > 0 && stageFrameTime == pose.FxTime && stageFramePet == pet &&
                stageSurface != null && stageSurface.IsReady && stageSurface.Width == size)
                return stageSurface.Bitmap;
            stageFramePet = null;
            if (stageRenderer == null) stageRenderer = new CapyRenderer(size);
            else stageRenderer.Resize(size);
            if (stageSurface == null) stageSurface = new LayeredDibSurface();
            stageSurface.EnsureSize(size, size);
            if (!stageSurface.IsReady) return stageRenderer.Render(pose, pet);
            stageRenderer.RenderDirect(stageSurface.Bits, stageSurface.Graphics, pose, pet);
            stageFrameTime = pose.FxTime;
            stageFramePet = pet;
            return stageSurface.Bitmap;
        }

        bool AnyScrollAnimating()
        {
            return rosterScroll.IsAnimating || chatScroll.IsAnimating || marketOfficialScroll.IsAnimating ||
                   dressPetsScroll.IsAnimating || dressActionsScroll.IsAnimating ||
                   dressWorkshopScroll.IsAnimating || prefsScroll.IsAnimating ||
                   todoScroll.IsAnimating || a2aScroll.IsAnimating;
        }

        bool IsChatStreamingOrBusy()
        {
            if (chatLoading || (!string.IsNullOrEmpty(selectedLeaderId) && sendingBotIds.Contains(selectedLeaderId))) return true;
            List<AssistantMessageView> msgs = GetCurrentChatMessages();
            if (msgs != null && msgs.Count > 0)
            {
                AssistantMessageView last = msgs[msgs.Count - 1];
                if (last != null && last.Role == "assistant" && IsActiveTurnStatus(last.Status))
                    return true;
            }
            return false;
        }

        bool ShouldKeepAnimTimerRunning()
        {
            if (!Visible || WindowState == FormWindowState.Minimized || IsDisposed) return false;
            if (activeTab == 2 || drawerMoving) return true;
            if (AnyScrollAnimating()) return true;
            if (activeTab == 0 && (chatStreamDirty || IsChatStreamingOrBusy())) return true;
            return false;
        }

        int GetDesiredAnimInterval(bool anyScrollMoved, bool stageNeedsFast)
        {
            if (drawerMoving || anyScrollMoved || AnyScrollAnimating() || stageNeedsFast) return 15;
            if (activeTab == 2) return stageIdleInterval;
            if (activeTab == 0 && chatStreamDirty) return 33;
            return 120;
        }

        void WakeAnimTimer()
        {
            if (animTimer == null || IsDisposed || Disposing) return;
            if (activeTab == 2 && Visible && WindowState != FormWindowState.Minimized)
                releasePreviewTimer.Stop();
            else if (stageRenderer != null && !releasePreviewTimer.Enabled)
                releasePreviewTimer.Start();
            if (!ShouldKeepAnimTimerRunning())
            {
                if (animTimer.Enabled) animTimer.Stop();
                return;
            }
            int wantInterval = GetDesiredAnimInterval(false, activeTab == 2);
            if (!animTimer.Enabled)
            {
                lastAnimTick = clock.Elapsed.TotalSeconds;
                animTimer.Interval = wantInterval;
                animTimer.Start();
            }
            else if (wantInterval < animTimer.Interval)
            {
                animTimer.Interval = wantInterval;
            }
        }

        void OnAnimTick(object sender, EventArgs e)
        {
            if (!Visible || WindowState == FormWindowState.Minimized)
            {
                animTimer.Stop();
                return;
            }
            double now = clock.Elapsed.TotalSeconds;
            double dt = now - lastAnimTick;
            if (dt < 0.006) return;
            lastAnimTick = now;
            long nowMs = clock.ElapsedMilliseconds;

            if (drawerMoving) StepDrawer(nowMs);
            bool anyScrollMoved = false;
            if (rosterScroll.StepSmooth(dt)) { anyScrollMoved = true; if (activeTab == 0) Invalidate(rRosterPane); }
            if (chatScroll.StepSmooth(dt))
            {
                anyScrollMoved = true;
                if (chatSelectBox.Visible) DismissChatSelectBox();
                if (activeTab == 0) InvalidateChatStreamRegion();
            }
            if (marketOfficialScroll.StepSmooth(dt)) { anyScrollMoved = true; if (activeTab == 1) Invalidate(rMarketOfficialCard); }
            if (dressPetsScroll.StepSmooth(dt)) { anyScrollMoved = true; if (activeTab == 2 && dressSubView == 0) Invalidate(new Rectangle(rPetGridViewport.Left, rPetGridViewport.Top, rPetScrollTrack.Right - rPetGridViewport.Left + 2, rPetGridViewport.Height)); }
            if (dressActionsScroll.StepSmooth(dt)) { anyScrollMoved = true; if (activeTab == 2 && dressSubView == 1) Invalidate(new Rectangle(rActionGridViewport.Left, rActionGridViewport.Top, rActionScrollTrack.Right - rActionGridViewport.Left + 2, rActionGridViewport.Height)); }
            if (dressWorkshopScroll.StepSmooth(dt))
            {
                anyScrollMoved = true;
                if (activeTab == 2 && dressSubView == 2)
                {
                    workshopCanvas.Top = -dressWorkshopScroll.OffsetPx;
                    Invalidate(rWorkshopScrollTrack);
                }
            }
            if (prefsScroll.StepSmooth(dt))
            {
                anyScrollMoved = true;
                if (activeTab == 3)
                {
                    prefsCanvas.Top = -prefsScroll.OffsetPx;
                    Invalidate(rPrefsScrollTrack);
                    Invalidate(rPrefsJumpTrack);
                }
            }
            if (todoScroll.StepSmooth(dt))
            {
                anyScrollMoved = true;
                if (activeTab == 3) prefsCanvas.Invalidate(rTodoListCard);
            }
            if (a2aScroll.StepSmooth(dt))
            {
                anyScrollMoved = true;
                if (activeTab == 4)
                {
                    Invalidate(rA2AViewport);
                    Invalidate(rA2AScrollTrack);
                    Invalidate(rA2AJumpTrack);
                }
            }

            if (anyScrollMoved && hoverPoint.HasValue && activeDragScroll == null &&
                !leaderDragActive && !bubbleDragSelecting)
            {
                // 手指滚动时指针可以完全不动，内容却已经移到了另一行。
                Point pt = hoverPoint.Value;
                if ((activeTab == 0 && (rRosterListViewport.Contains(pt) || rChatStreamViewport.Contains(pt))) ||
                    (activeTab == 1 && rMarketOfficialViewport.Contains(pt)) ||
                    (activeTab == 2 && (dressSubView == 0 ? rPetGridViewport.Contains(pt) :
                        dressSubView == 1 && rActionGridViewport.Contains(pt))) ||
                    (activeTab == 4 && rA2AViewport.Contains(pt)))
                    UpdateStudioHover(pt, false, true);
            }

            bool stageNeedsFast = false;
            if (activeTab == 2 && !drawerMoving)
            {
                Point liveClient = PointToClient(Cursor.Position);
                bool inStageNow = rStagePlay.Contains(liveClient);
                if (!lastStagePoseValid || (inStageNow && liveClient != lastStagePointer) ||
                    stageClicks != 0 || stageWheel != 0 || queuedDemo != null)
                    lastStageInput = now;
                lastStagePointer = liveClient;
                double stageMouseX, stageMouseY;
                if (inStageNow)
                {
                    stageMouse = new Point(liveClient.X - rStagePlay.Left, liveClient.Y - rStagePlay.Top);
                    stageMouseX = stageMouse.X;
                    stageMouseY = Math.Min(stageMouse.Y, rStagePlay.Height - S(10));
                }
                else
                {
                    stageMouseX = liveClient.X - rStagePlay.Left;
                    stageMouseY = liveClient.Y - rStagePlay.Top;
                }

                double stageUnitPx = StageDrawSize / CapyRenderer.CanvasWidthUnits;
                BrainInput bi = new BrainInput
                {
                    Time = now, Dt = dt, MouseX = stageMouseX, MouseY = stageMouseY,
                    BoundsLeft = S(14), BoundsTop = S(36),
                    BoundsWidth = Math.Max(80, rStagePlay.Width - S(28)),
                    BoundsHeight = Math.Max(80, rStagePlay.Height - S(52)),
                    UnitPixels = stageUnitPx,
                    ClickMask = stageClicks, WheelDelta = stageWheel,
                    WatchingDrag = stageDrag.Update(stageDrag.Down, liveClient, uiScale),
                    AllowMelon = settings.AllowMelon, AllowWheelRoll = true, AllowTurboClick = settings.AllowTurboClick,
                    ActiveToy = settings.CursorToy, ToyReaction = settings.ToyReaction,
                    DemoAction = queuedDemo,
                    FollowMode = inStageNow ? PetFollowMode.FollowMouse : PetFollowMode.StayPut
                };
                stageClicks = 0; stageWheel = 0; queuedDemo = null;

                BrainOutput bo = stageBrain.Step(bi);
                if (bo.SoundCue != null) audio.Play(bo.SoundCue);
                // 指针停在舞台上不代表持续互动。过渡和动作仍以高帧率播放。
                double quiet = now - lastStageInput;
                stageNeedsFast = quiet < 0.35 || bo.RecommendedFps > 20;
                stageIdleInterval = quiet < 2.0 ? 30 :
                    (bo.RecommendedFps <= 6 ? 125 : bo.RecommendedFps <= 10 ? 90 : 55);
                if (stageNeedsFast || !lastStagePoseValid || bo.RecommendedFps > 10 ||
                    Math.Abs(bo.PosX - lastStagePosX) > 0.4 || Math.Abs(bo.PosY - lastStagePosY) > 0.4 ||
                    !DesktopPet.IsPoseVisuallySame(bo.Pose, lastStagePose) || now - lastStagePose.FxTime >= 0.21)
                {
                    lastStagePose = bo.Pose;
                    lastStagePosX = bo.PosX;
                    lastStagePosY = bo.PosY;
                    // 同时滚动右侧和播放左侧时，分开提交两块重绘，避免连同中间的静态内容反复刷新。
                    if (anyScrollMoved && dressSubView != 2) Update();
                    lastStagePoseValid = true;
                    Invalidate(rStagePlay);
                }
            }
            else if (activeTab == 0)
            {
                if (chatStreamDirty)
                {
                    if ((nowMs - lastChatStreamFlushMs) >= 33)
                        FlushPendingChatStream(nowMs);
                }
                else if (IsChatStreamingOrBusy())
                {
                    // Throttle calm status-indicator pulse to ~120ms and only invalidate the tiny status strip!
                    if (!anyScrollMoved && (nowMs - lastChatStatusPulseMs) >= 120)
                    {
                        lastChatStatusPulseMs = nowMs;
                        InvalidateActiveChatStatusRegion();
                    }
                }
            }

            if (!ShouldKeepAnimTimerRunning())
            {
                animTimer.Stop();
                return;
            }

            int wantInterval = GetDesiredAnimInterval(anyScrollMoved, stageNeedsFast);
            if (animTimer.Interval != wantInterval) animTimer.Interval = wantInterval;
        }

        // ==================== LIFECYCLE, NATIVE RESIZE/MAXIMIZE, KEYS & DRAG-DROP ====================

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Win32Ui.WM_DPICHANGED && !IsDisposed)
            {
                int newDpiY = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
                if (newDpiY <= 0) newDpiY = (short)(m.WParam.ToInt64() & 0xFFFF);
                float nextScale = (float)MathUtil.Clamp(newDpiY / 96.0f, 1.0, 2.5);
                realDpi = nextScale;
                if (m.LParam != IntPtr.Zero)
                {
                    RECT suggested = (RECT)Marshal.PtrToStructure(m.LParam, typeof(RECT));
                    int sw = Math.Max((int)Math.Round(980 * nextScale), suggested.Right - suggested.Left);
                    int sh = Math.Max((int)Math.Round(640 * nextScale), suggested.Bottom - suggested.Top);
                    if (WindowState == FormWindowState.Normal)
                    {
                        Rectangle wa = Screen.FromPoint(new Point(suggested.Left + sw / 2, suggested.Top + sh / 2)).WorkingArea;
                        sw = Math.Min(sw, Math.Max(600, wa.Width - 24));
                        sh = Math.Min(sh, Math.Max(480, wa.Height - 24));
                        RebuildLayout(nextScale, sw, sh);
                        SetBounds(suggested.Left, suggested.Top, sw, sh);
                    }
                    else
                    {
                        RebuildLayout(nextScale, ClientSize.Width, ClientSize.Height);
                    }
                }
                else
                {
                    RebuildLayout(nextScale);
                }
                Invalidate(true);
                m.Result = IntPtr.Zero;
                return;
            }

            base.WndProc(ref m);
            if (m.Msg == WM_NCHITTEST &&
                WindowState == FormWindowState.Normal &&
                (int)m.Result == HTCLIENT &&
                activeDragScroll == null && !draggingWindow && !leaderDragActive)
            {
                long lp = m.LParam.ToInt64();
                int sx = (short)(lp & 0xFFFF);
                int sy = (short)((lp >> 16) & 0xFFFF);
                Point pt = PointToClient(new Point(sx, sy));
                int w = ClientSize.Width, h = ClientSize.Height;
                int grip = Math.Max(6, S(6));
                int corner = Math.Max(12, S(12));

                bool onL = pt.X < grip, onR = pt.X >= w - grip;
                bool onT = pt.Y < grip, onB = pt.Y >= h - grip;
                if (onL || onR || onT || onB)
                {
                    bool nearL = pt.X < corner, nearR = pt.X >= w - corner;
                    bool nearT = pt.Y < corner, nearB = pt.Y >= h - corner;
                    if ((onL && nearT) || (onT && nearL)) m.Result = new IntPtr(HTTOPLEFT);
                    else if ((onR && nearT) || (onT && nearR)) m.Result = new IntPtr(HTTOPRIGHT);
                    else if ((onL && nearB) || (onB && nearL)) m.Result = new IntPtr(HTBOTTOMLEFT);
                    else if ((onR && nearB) || (onB && nearR)) m.Result = new IntPtr(HTBOTTOMRIGHT);
                    else if (onL) m.Result = new IntPtr(HTLEFT);
                    else if (onR) m.Result = new IntPtr(HTRIGHT);
                    else if (onT) m.Result = new IntPtr(HTTOP);
                    else m.Result = new IntPtr(HTBOTTOM);
                }
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized)
            {
                if (drawerMoving) SettleDrawer();
                DismissChatSelectBox();
                WakeAnimTimer();
                return;
            }
            if (!inRebuildLayout && fPageTitle != null && ClientSize.Width >= 600 && ClientSize.Height >= 400)
            {
                if (WindowState == FormWindowState.Normal && Visible)
                    userResized = (ClientSize.Width != S(BaseWidth) || ClientSize.Height != S(BaseHeight));
                if (ClientSize.Width != winW || ClientSize.Height != winH)
                {
                    RebuildLayout(uiScale, ClientSize.Width, ClientSize.Height);
                    Invalidate(true);
                }
            }
            WakeAnimTimer();
        }

        void ToggleMaximizeRestore()
        {
            draggingWindow = false;
            CancelLeaderDrag();
            if (WindowState == FormWindowState.Maximized)
            {
                WindowState = FormWindowState.Normal;
                if (ClientSize.Width >= 600 && ClientSize.Height >= 400)
                    RebuildLayout(uiScale, ClientSize.Width, ClientSize.Height);
                if (IsWindowOnAnyScreen())
                    ClampNormalWindowToWorkingArea(new Point(Left + Width / 2, Top + Height / 2), false);
            }
            else
            {
                Screen scr = Screen.FromControl(this);
                Rectangle wa = scr.WorkingArea;
                MaximizedBounds = new Rectangle(
                    wa.Left - scr.Bounds.Left,
                    wa.Top - scr.Bounds.Top,
                    wa.Width,
                    wa.Height);
                WindowState = FormWindowState.Maximized;
                if (ClientSize.Width >= 600 && ClientSize.Height >= 400)
                    RebuildLayout(uiScale, ClientSize.Width, ClientSize.Height);
            }
            WakeAnimTimer();
            Invalidate(true);
        }

        void AttachWheelFilter()
        {
            if (!wheelFilterAdded) { Application.AddMessageFilter(wheelFilter); wheelFilterAdded = true; }
        }

        void DetachWheelFilter()
        {
            if (wheelFilterAdded) { Application.RemoveMessageFilter(wheelFilter); wheelFilterAdded = false; }
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) { AttachWheelFilter(); WakeAnimTimer(); }
            else
            {
                if (drawerMoving) SettleDrawer();
                petSizeSlider.ReleasePreview();
                MaskKey(); CancelLeaderDrag(); TactilePopupMenu.CloseActive(); DismissChatSelectBox();
                animTimer.Stop(); refreshTeamTimer.Stop(); recordingHotkey = -1; DetachWheelFilter();
                if (stageRenderer != null && !Disposing && !IsDisposed) releasePreviewTimer.Start();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            CancelLeaderDrag();
            if (!allowRealClose &&
                e.CloseReason != CloseReason.WindowsShutDown &&
                e.CloseReason != CloseReason.ApplicationExitCall)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (PictureInspector.RouteKey(this, e) || FileListPreview.RouteKey(this, e)) return;
            if (e.KeyCode == Keys.Escape && (!string.IsNullOrEmpty(leaderDragBotId) || leaderDragActive))
            {
                CancelLeaderDrag();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
            if (recordingHotkey >= 0)
            {
                RecordKey(e.KeyData);
                e.Handled = e.SuppressKeyPress = true;
                return;
            }
            if (HandleStudioShortcut(e.KeyData))
            {
                e.Handled = e.SuppressKeyPress = true;
                return;
            }
            if (e.KeyCode == Keys.Escape && chatSelectBox.Visible)
            {
                DismissChatSelectBox();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
            if (e.KeyCode == Keys.Escape) { Hide(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnDragEnter(DragEventArgs drgevent)
        {
            base.OnDragEnter(drgevent);
            UpdateStudioFileDragOver(drgevent);
        }

        protected override void OnDragOver(DragEventArgs drgevent)
        {
            base.OnDragOver(drgevent);
            UpdateStudioFileDragOver(drgevent);
        }

        void UpdateStudioFileDragOver(DragEventArgs drgevent)
        {
            bool hasFiles = drgevent != null && drgevent.Data != null && drgevent.Data.GetDataPresent(DataFormats.FileDrop);
            if (hasFiles && (activeTab == 0 || activeTab == 1))
            {
                drgevent.Effect = DragDropEffects.Copy;
                if (activeTab == 1)
                {
                    if (!marketDragFilesOver) { marketDragFilesOver = true; Invalidate(); }
                }
                else
                {
                    Point cpt = PointToClient(new Point(drgevent.X, drgevent.Y));
                    bool overRoster = rRosterPane.Contains(cpt);
                    if (overRoster != rosterDragRoleOver || !chatDragFilesOver)
                    {
                        rosterDragRoleOver = overRoster;
                        chatDragFilesOver = true;
                        Invalidate();
                    }
                }
            }
            else
            {
                if (drgevent != null) drgevent.Effect = DragDropEffects.None;
                ClearDragOverlays();
            }
        }

        void ClearDragOverlays()
        {
            if (chatDragFilesOver || rosterDragRoleOver || marketDragFilesOver)
            {
                chatDragFilesOver = rosterDragRoleOver = marketDragFilesOver = false;
                Invalidate();
            }
        }

        protected override void OnDragLeave(EventArgs e)
        {
            base.OnDragLeave(e);
            ClearDragOverlays();
        }

        protected override void OnDragDrop(DragEventArgs drgevent)
        {
            base.OnDragDrop(drgevent);
            Point dropClient = PointToClient(new Point(drgevent.X, drgevent.Y));
            bool droppedOnRoster = (activeTab == 0 && rRosterPane.Contains(dropClient));
            ClearDragOverlays();

            if (drgevent.Data == null || !drgevent.Data.GetDataPresent(DataFormats.FileDrop)) return;
            string[] files = drgevent.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0) return;

            if (activeTab == 1)
            {
                for (int i = 0; i < files.Length; i++)
                {
                    string p = (files[i] ?? "").Trim();
                    if (p.Length == 0) continue;
                    if (p.EndsWith(".petegg.json", StringComparison.OrdinalIgnoreCase))
                    {
                        if (RequestAdoptPetEggFile != null) RequestAdoptPetEggFile(p);
                        return;
                    }
                    if (IsMarkdownRoleExtension(p) || Directory.Exists(p))
                    {
                        ImportMarkdownRoleOrTeamInStudio(p);
                        return;
                    }
                }
                return;
            }

            if (activeTab == 0)
            {
                List<string> normalAttach = new List<string>();
                for (int i = 0; i < files.Length; i++)
                {
                    string p = (files[i] ?? "").Trim();
                    if (p.Length == 0) continue;
                    if (p.EndsWith(".petegg.json", StringComparison.OrdinalIgnoreCase))
                    {
                        if (RequestAdoptPetEggFile != null) RequestAdoptPetEggFile(p);
                    }
                    else if (droppedOnRoster && (IsMarkdownRoleExtension(p) || IsAgentTeamFolder(p)))
                    {
                        ImportMarkdownRoleOrTeamInStudio(p);
                        return;
                    }
                    else
                    {
                        normalAttach.Add(p);
                    }
                }
                if (normalAttach.Count > 0)
                    AddPendingAttachments(normalAttach.ToArray());
            }
        }

        // ==================== AVATARS & HELPERS ====================

        // 同一次重绘或菜单构建只读取一次助手列表，共用临时画布。完成后只留下头像成品。
        int paintDepth;
        List<LeaderBotView> paintLeaders;
        CapyRenderer thumbRenderer;

        struct PaintBatch : IDisposable
        {
            readonly StudioWindow window;
            public PaintBatch(StudioWindow owner)
            {
                window = owner;
                window.paintDepth++;
            }

            public void Dispose()
            {
                if (--window.paintDepth != 0) return;
                window.paintLeaders = null;
                if (window.thumbRenderer == null) return;
                window.thumbRenderer.Dispose();
                window.thumbRenderer = null;
            }
        }

        Bitmap GetPetThumb(PetSpec spec)
        {
            if (spec == null) spec = PetSpec.BuiltIn[0];
            Bitmap cached;
            if (petThumbs.TryGetValue(spec.Id, out cached)) return cached;
            using (new PaintBatch(this))
            {
                if (thumbRenderer == null) thumbRenderer = new CapyRenderer(192);
                CapyPose pose = CapyMoves.Idle(0.2);
                pose.Yaw = 0.44; pose.LookYaw = -0.16; pose.EyeOpen = 0.92; pose.Blush = 0.85;
                Bitmap rendered = thumbRenderer.Render(pose, spec);
                Bitmap cropped = new Bitmap(96, 96, PixelFormat.Format32bppPArgb);
                try
                {
                    using (Graphics g = Graphics.FromImage(cropped))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        Rectangle source = spec.IsSpritePet ? new Rectangle(24, 30, 144, 144) : new Rectangle(36, 66, 120, 120);
                        g.DrawImage(rendered, new Rectangle(0, 0, 96, 96), source, GraphicsUnit.Pixel);
                    }
                    petThumbs[spec.Id] = cropped;
                    return cropped;
                }
                catch { cropped.Dispose(); throw; }
            }
        }

        void EnsureDressTargetLeaderValid()
        {
            GetDressTargetLeader();
        }

        LeaderBotView GetDressTargetLeader()
        {
            int index;
            return ResolveDressTarget(out index);
        }

        // 同一次取造型只拿一份有序列表，防止前后两次刷新把助手和序号配错。
        LeaderBotView ResolveDressTarget(out int index)
        {
            List<LeaderBotView> list = GetDisplayLeaders();
            index = 0;
            if (list.Count == 0) { dressTargetLeaderId = ""; return null; }
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id == dressTargetLeaderId) { index = i; return list[i]; }
                if (list[i].Id == selectedLeaderId) index = i;
            }
            dressTargetLeaderId = list[index].Id;
            return list[index];
        }

        PetSpec GetDressTargetPet()
        {
            int index;
            LeaderBotView lb = ResolveDressTarget(out index);
            return lb != null ? petLibrary.FindById(settings.GetPetForLeader(lb.Id, index)) : ActivePet;
        }

        void ApplyPetLookToDressTarget(string petId)
        {
            if (string.IsNullOrEmpty(petId)) return;
            ApplyPetLookToLeader(petId, GetDressTargetLeader());
        }

        void ApplyPetLookToLeader(string petId, LeaderBotView lb)
        {
            if (lb != null)
            {
                settings.BindPetToLeader(lb.Id, petId);
                string active = hiveEngine != null && hiveEngine.IsReady ? hiveEngine.ActiveBotId : settings.ActiveLeaderId;
                if (string.IsNullOrEmpty(active) ? GetLeaderIndex(lb.Id) == 0 : active == lb.Id)
                    settings.ActivePetId = petId;
            }
            else
            {
                settings.ActivePetId = petId;
            }
        }

        void DrawPetAvatar(Graphics g, PetSpec spec, int x, int y, int size)
        {
            using (SolidBrush circle = new SolidBrush(pal.SurfaceLift))
                g.FillEllipse(circle, x, y, size, size);
            using (Pen rim = new Pen(Color.FromArgb(95, pal.Hairline), 0.95f))
                g.DrawEllipse(rim, x, y, size, size);
            Bitmap thumb = GetPetThumb(spec);
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.DrawImage(thumb, new Rectangle(x - S(2), y - S(2), size + S(4), size + S(4)));
        }

        IList<PetSpec> GetFilteredPets()
        {
            if (petFilter == 0) return petLibrary.All;
            List<PetSpec> list = new List<PetSpec>();
            for (int i = 0; i < petLibrary.All.Count; i++)
            {
                PetSpec p = petLibrary.All[i];
                if (petFilter == 1 && !p.IsBuiltIn) continue;
                if (petFilter == 2 && p.IsBuiltIn) continue;
                list.Add(p);
            }
            return list;
        }

        bool IsLeaderDocked(string botId)
        {
            if (string.IsNullOrEmpty(botId)) return false;
            if (settings.EdgeDockedLeaders != null && settings.EdgeDockedLeaders.Contains(botId)) return true;
            if (hiveEngine == null && ((previewLeaders.Count > 1 && botId == previewLeaders[1].Id) || (previewLeaders.Count > 2 && botId == previewLeaders[2].Id)))
                return true;
            return hiveEngine != null && hiveEngine.IsReady && botId == hiveEngine.ActiveBotId && settings.FollowMode == 2;
        }

        bool IsLeaderMainPet(string botId, int idx)
        {
            if (hiveEngine != null && hiveEngine.IsReady)
                return botId == hiveEngine.ActiveBotId && settings.FollowMode != 2;
            return idx == 0;
        }

        string GetLeaderStatusLine(LeaderBotView lb, int idx, out Color dotColor, out string shortTag)
        {
            bool isMain = IsLeaderMainPet(lb.Id, idx);
            bool isDocked = IsLeaderDocked(lb.Id);
            string sideWord = settings.DockOnLeft ? I18n.T("左边缘", "Left edge") : I18n.T("右边缘", "Right edge");

            if (hiveEngine != null && hiveEngine.IsReady)
            {
                PetWorkState ws = hiveEngine.GetBotWorkState(lb.Id);
                string liveText = hiveEngine.GetBotStatusText(lb.Id);
                shortTag = isMain ? I18n.T("主宠", "Main") : (isDocked ? I18n.T("边缘", "Edge") : I18n.T("后台", "Away"));
                if (ws == PetWorkState.Typing)
                {
                    dotColor = pal.Accent;
                    return string.IsNullOrEmpty(liveText) ? I18n.T("正在敲键盘...", "Typing…") : liveText;
                }
                if (ws == PetWorkState.Searching)
                {
                    dotColor = pal.Accent;
                    return string.IsNullOrEmpty(liveText) ? I18n.T("正在查资料...", "Looking up info…") : liveText;
                }
                if (ws == PetWorkState.Waiting)
                {
                    dotColor = pal.Danger;
                    return string.IsNullOrEmpty(liveText) ? I18n.T("等你点一下确认", "Needs review") : liveText;
                }
                if (ws == PetWorkState.Done)
                {
                    dotColor = pal.Success;
                    return string.IsNullOrEmpty(liveText) ? I18n.T("刚交差完成", "Just finished") : liveText;
                }
                if (lb.IsPaused) { dotColor = pal.Muted; return I18n.T("已暂停", "Paused"); }
                if (hiveEngine.IsDemoMode) { dotColor = pal.Accent; return I18n.T("演示模式", "Demo"); }
                dotColor = (isMain || isDocked) ? pal.Success : pal.Muted;
                if (isMain) return I18n.T("在线", "Online");
                if (isDocked) return sideWord + I18n.T("在线", "Online");
                return I18n.T("待命", "Ready");
            }

            // Offline preview lines
            if (idx == 0) { dotColor = pal.Success; shortTag = I18n.T("主宠", "Main"); return I18n.T("在线", "Online"); }
            if (idx == 1) { dotColor = pal.Success; shortTag = I18n.T("边缘", "Edge"); return sideWord + I18n.T("探头", " · Peek"); }
            if (idx == 2) { dotColor = pal.Accent; shortTag = I18n.T("边缘", "Edge"); return I18n.T("核对流水中", "Checking accounts"); }
            dotColor = pal.Muted; shortTag = I18n.T("后台", "Away"); return I18n.T("待命", "Ready");
        }

        static string TruncateInline(string raw, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string s = raw.Replace("\r", " ").Replace("\n", " ").Trim();
            return s.Length <= maxLen ? s : (s.Substring(0, maxLen) + "…");
        }

        static string SpeciesTagZh(PetSpecies sp)
        {
            switch (sp)
            {
                case PetSpecies.Cat: return I18n.T("猫咪", "Cat");
                case PetSpecies.Bunny: return I18n.T("垂耳兔", "Bunny");
                case PetSpecies.Panda: return I18n.T("大熊猫", "Panda");
                case PetSpecies.RedPanda: return I18n.T("小熊猫", "Red panda");
                case PetSpecies.Corgi: return I18n.T("柯基", "Corgi");
                case PetSpecies.Shiba: return I18n.T("柴犬", "Shiba");
                case PetSpecies.Penguin: return I18n.T("企鹅", "Penguin");
                case PetSpecies.Fox: return I18n.T("雪狐", "Arctic fox");
                case PetSpecies.Bear: return I18n.T("小熊", "Bear");
                case PetSpecies.Bee: return I18n.T("小蜜蜂", "Bee");
                default: return I18n.T("水豚", "Capybara");
            }
        }

        void TriggerActionDemo(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            activeActionKey = key;
            queuedDemo = key;
            if (dressSubView == 1) RevealAction(key);
            WakeAnimTimer();
            if (RequestPlayDemoAction != null) RequestPlayDemoAction(key);
            Invalidate();
        }

        void RevealAction(string key)
        {
            IList<PetActionItem> items = PetActionCatalog.Filter(actionFilter);
            int index = PetActionCatalog.IndexOf(items, key);
            if (index < 0) return;
            int pitch = actionCardHeight + S(10);
            int top = (index / 2) * pitch;
            int height = rActionGridViewport.Height;
            dressActionsScroll.SetRowMetrics(height, ((items.Count + 1) / 2) * pitch, rActionScrollTrack, pitch);
            if (top < dressActionsScroll.TargetOffset)
                dressActionsScroll.ScrollTo(top, true);
            else if (top + pitch > dressActionsScroll.TargetOffset + height)
                dressActionsScroll.ScrollTo(top + pitch - height, true);
        }

        void TriggerRandomActionDemo()
        {
            PetActionItem picked = dressSubView == 1
                ? PetActionCatalog.PickFrom(PetActionCatalog.Filter(actionFilter), actionRng, activeActionKey)
                : PetActionCatalog.PickRandom(actionRng, activeActionKey);
            if (picked != null) TriggerActionDemo(picked.Key);
        }

        // ==================== MAIN WINDOW PAINTING ====================

        protected override void OnPaintBackground(PaintEventArgs pevent) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle bounds = ClientRectangle;
            Rectangle clip = e.ClipRectangle.IsEmpty ? bounds : Rectangle.Intersect(bounds, e.ClipRectangle);
            if (clip.Width <= 0 || clip.Height <= 0) return;

            // 舞台和滚动列表每帧只占窗口的一小块，按本次重绘范围申请双缓冲。
            bool isStage = activeTab == 2 && rStagePlay == clip;
            BufferedGraphics buffer;
            try
            {
                if (isStage && stageBuffers == null) stageBuffers = new BufferedGraphicsContext();
                if (isStage && stageBuffers.MaximumBuffer != clip.Size) stageBuffers.MaximumBuffer = clip.Size;
                buffer = (isStage ? stageBuffers : BufferedGraphicsManager.Current).Allocate(e.Graphics, clip);
            }
            catch (OutOfMemoryException) { PaintWindow(e.Graphics, bounds, clip, false); return; }
            using (buffer)
            {
                buffer.Graphics.SetClip(clip);
                PaintWindow(buffer.Graphics, bounds, clip, false);
                buffer.Render(e.Graphics);
            }
        }

        void PaintOpaqueBase(Graphics g, Rectangle area)
        {
            g.SmoothingMode = SmoothingMode.None;
            using (SolidBrush bg = new SolidBrush(pal.WindowBg))
                g.FillRectangle(bg, area);
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        void PaintWindow(Graphics g, Rectangle bounds, Rectangle clip, bool snapshotMode)
        {
            using (new PaintBatch(this))
                PaintWindowContents(g, bounds, clip, snapshotMode);
        }

        void PaintWindowContents(Graphics g, Rectangle bounds, Rectangle clip, bool snapshotMode)
        {
            // 局部刷新也要完整覆盖边缘像素，避免抗锯齿把黑色缓冲底混入圆角。
            // 舞台底图已经包含不透明背景和圆角，局部动画不需要再铺一次底色。
            if (!snapshotMode && activeTab == 2 && clip == rStagePlay && pal.WindowBg.A == 255)
                g.SmoothingMode = SmoothingMode.AntiAlias;
            else
                PaintOpaqueBase(g, snapshotMode ? bounds : clip);
            g.TextRenderingHint = UiFonts.Rendering;
            int lang = settings.Language;

            if (snapshotMode || clip.IntersectsWith(rSidebar))
            {
                if (activeTab == 4 && a2aLayoutDirty) RebuildA2ALayout();
                PaintLeftRail(g, lang, clip, snapshotMode);
            }

            // 抽屉单独刷新时不重绘右侧，也不清空好友页的按钮位置。
            if (activeTab == 0) PaintChatWorkspace(g, lang, snapshotMode, clip);
            else if (snapshotMode || clip.Right > rSidebar.Right)
            {
                if (activeTab == 1) PaintMarketWorkspace(g, lang, clip);
                else if (activeTab == 2) PaintDressWorkspace(g, lang, clip);
                else if (activeTab == 4) PaintA2AWorkspace(g);
                else PaintPrefsHeaderAndScrollbar(g, lang);
            }

            // Top-right crisp Minimize & Close controls always sit cleanly above header
            if (snapshotMode || clip.IntersectsWith(rMinBtn) || clip.IntersectsWith(rMaxBtn) || clip.IntersectsWith(rCloseBtn))
                PaintWindowControlButtons(g);

            // Subtle 1px outer frame hairline (ensures crisp silhouette on both Win10 & Win11)
            if (snapshotMode || clip.Left <= 1 || clip.Top <= 1 || clip.Right >= bounds.Width - 1 || clip.Bottom >= bounds.Height - 1)
            {
                using (Pen border = new Pen(Color.FromArgb(145, pal.Hairline), 1.0f))
                    g.DrawRectangle(border, 0, 0, bounds.Width - 1, bounds.Height - 1);
            }
        }

        void PaintWindowControlButtons(Graphics g)
        {
            float strokeW = Math.Max(1.45f, 1.55f * uiScale);

            // Minimize (—)
            bool minHov = (hoveredId == -15);
            if (minHov)
            {
                using (SolidBrush br = new SolidBrush(Color.FromArgb(20, pal.Text)))
                    g.FillEllipse(br, rMinBtn);
            }
            float mcx = rMinBtn.Left + rMinBtn.Width * 0.5f;
            float mcy = rMinBtn.Top + rMinBtn.Height * 0.5f;
            float md = S(5);
            using (Pen mp = new Pen(minHov ? pal.Text : pal.SubText, strokeW))
            {
                mp.StartCap = LineCap.Round; mp.EndCap = LineCap.Round;
                g.DrawLine(mp, mcx - md, mcy + S(1), mcx + md, mcy + S(1));
            }

            // Maximize / Restore (□)
            bool maxHov = (hoveredId == -14);
            if (maxHov)
            {
                using (SolidBrush br = new SolidBrush(Color.FromArgb(20, pal.Text)))
                    g.FillEllipse(br, rMaxBtn);
            }
            float xcx = rMaxBtn.Left + rMaxBtn.Width * 0.5f;
            float xcy = rMaxBtn.Top + rMaxBtn.Height * 0.5f;
            using (Pen xp = new Pen(maxHov ? pal.Text : pal.SubText, strokeW))
            {
                xp.LineJoin = LineJoin.Round;
                if (WindowState == FormWindowState.Maximized)
                {
                    float fs = S(7), off = S(2);
                    RectangleF frontR = new RectangleF(xcx - fs * 0.5f - off * 0.5f, xcy - fs * 0.5f + off * 0.5f, fs, fs);
                    g.DrawRectangle(xp, frontR.X, frontR.Y, frontR.Width, frontR.Height);
                    float bx = frontR.X + off, by = frontR.Y - off;
                    g.DrawLines(xp, new[]
                    {
                        new PointF(bx, frontR.Y),
                        new PointF(bx, by),
                        new PointF(bx + fs, by),
                        new PointF(bx + fs, by + fs),
                        new PointF(frontR.Right, by + fs)
                    });
                }
                else
                {
                    float bs = S(9);
                    g.DrawRectangle(xp, xcx - bs * 0.5f, xcy - bs * 0.5f, bs, bs);
                }
            }

            // Close / Hide (×)
            bool clsHov = (hoveredId == -10);
            if (clsHov)
            {
                using (SolidBrush br = new SolidBrush(Color.FromArgb(24, pal.Danger)))
                    g.FillEllipse(br, rCloseBtn);
            }
            float cx = rCloseBtn.Left + rCloseBtn.Width * 0.5f;
            float cy = rCloseBtn.Top + rCloseBtn.Height * 0.5f;
            float d = S(4);
            using (Pen cp = new Pen(clsHov ? pal.Danger : pal.SubText, strokeW))
            {
                cp.StartCap = LineCap.Round; cp.EndCap = LineCap.Round;
                g.DrawLine(cp, cx - d, cy - d, cx + d, cy + d);
                g.DrawLine(cp, cx + d, cy - d, cx - d, cy + d);
            }
        }

        void PaintLeftRail(Graphics g, int lang, Rectangle clip, bool snapshotMode)
        {
            if (rSidebar.Width > 0 && rSidebar.Height > 0)
            {
                using (LinearGradientBrush sb = new LinearGradientBrush(
                    rSidebar,
                    UiPaint.Shift(pal.SidebarBg, 3),
                    UiPaint.Shift(pal.SidebarBg, -3),
                    LinearGradientMode.Vertical))
                {
                    sb.WrapMode = WrapMode.TileFlipXY;
                    g.FillRectangle(sb, rSidebar);
                }
            }
            using (Pen sep = new Pen(Color.FromArgb(165, pal.Hairline), 1f))
                g.DrawLine(sep, rSidebar.Right - 1, 0, rSidebar.Right - 1, rSidebar.Height);

            if (!snapshotMode && drawerBounds.Contains(clip))
            {
                DrawDrawer(g, lang);
                return;
            }

            // Brand mark
            int brandSz = S(38);
            int brandX = S(16);
            int brandY = S(18);
            Bitmap appBmp = GetBrandAppIcon();
            if (appBmp != null)
            {
                InterpolationMode prevInterp = g.InterpolationMode;
                PixelOffsetMode prevOffset = g.PixelOffsetMode;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(appBmp, new Rectangle(brandX, brandY, brandSz, brandSz));
                g.InterpolationMode = prevInterp;
                g.PixelOffsetMode = prevOffset;
            }
            else
            {
                CursorToys.DrawSvgCursor(g, CursorToys.Tangerine, S(20), S(22), S(32));
            }
            int brandTextX = brandX + brandSz + S(8);
            int brandTextW = Math.Max(S(60), languageButton.Left - brandTextX);
            DrawLanguageButton(g, lang);
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(lang == 1 ? "CapyCursor" : "豚豚", fBrand, tb, new RectangleF(brandTextX, S(16), brandTextW, S(26)), sfLeft);
            using (SolidBrush sub = new SolidBrush(pal.Muted))
                g.DrawString(lang == 1 ? "Desktop AI" : "轻量 AI 助手", fMicro, sub, new RectangleF(brandTextX, S(41), brandTextW, S(18)), sfLeft);

            if (activeTab != 0) DrawSections(g);
            DrawCommonActions(g);
            DrawDrawer(g, lang);

            int curMood = WarmPalette.NormalizeMode(settings.ThemeMode);
            Color[] swatchPaper =
            {
                Color.FromArgb(250, 247, 241), // 晨光奶白
                Color.FromArgb(236, 224, 206), // 暖茶米纸
                Color.FromArgb(224, 238, 229)  // 青瓷素纸
            };
            Color[] swatchDot =
            {
                Color.FromArgb(207, 105, 40),
                Color.FromArgb(191, 97, 36),
                Color.FromArgb(63, 132, 102)
            };

            for (int i = 0; i < 3; i++)
            {
                Rectangle sr = rMoodSwatches[i];
                bool sel = (curMood == i);
                bool hov = (hoveredId == -30 - i);
                // Soft shadow under swatch
                using (SolidBrush sh = new SolidBrush(Color.FromArgb(sel ? 26 : 14, pal.ShadowInk)))
                    g.FillEllipse(sh, sr.X, sr.Y + S(1), sr.Width, sr.Height);
                using (SolidBrush pb = new SolidBrush(swatchPaper[i]))
                    g.FillEllipse(pb, sr);

                // Inner accent dot
                int idot = S(7);
                using (SolidBrush db = new SolidBrush(swatchDot[i]))
                    g.FillEllipse(db, sr.Left + (sr.Width - idot) / 2f, sr.Top + (sr.Height - idot) / 2f, idot, idot);

                if (sel)
                {
                    using (Pen innerW = new Pen(pal.Surface, Math.Max(1.6f, 1.8f * uiScale)))
                        g.DrawEllipse(innerW, sr.X + 1.2f, sr.Y + 1.2f, sr.Width - 2.4f, sr.Height - 2.4f);
                    using (Pen outerA = new Pen(pal.Accent, Math.Max(1.6f, 1.8f * uiScale)))
                        g.DrawEllipse(outerA, sr.X - 1.5f, sr.Y - 1.5f, sr.Width + 3.0f, sr.Height + 3.0f);
                }
                else
                {
                    using (Pen rim = new Pen(hov ? pal.SubText : pal.Hairline, 1.0f))
                        g.DrawEllipse(rim, sr);
                }
            }

            // Quiet Pause / Quit row
            DrawGhostBtn(g, rPauseBtn, settings.Paused ? (lang == 1 ? "Resume" : "继续") : (lang == 1 ? "Pause" : "暂停"), settings.Paused, hoveredId == -12);
            DrawGhostBtn(g, rQuitBtn, lang == 1 ? "Quit" : "退出", false, hoveredId == -13);
        }

        // ==================== TAB 0 · 对话与班子 (WECHAT DESKTOP 2-PANE) ====================

        void PaintChatWorkspace(Graphics g, int lang, bool snapshotMode, Rectangle clip)
        {
            if (snapshotMode || clip.IntersectsWith(rRosterPane))
                PaintRosterPane(g, lang);
            if (snapshotMode || clip.IntersectsWith(rChatPane))
                PaintChatPane(g, lang, snapshotMode, clip);
        }

        void PaintRosterPane(Graphics g, int lang)
        {
            Color rosterBg = pal.SidebarBg;
            List<LeaderBotView> leaders = GetDisplayLeaders();
            string title = lang == 1 ? "Assistants" : "我的助手";
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(title, fSectionTitle, tb, new RectangleF(rRosterHeader.Left + S(18), rRosterHeader.Top, S(110), rRosterHeader.Height), sfLeft);

            // Quiet count badge
            string cntStr = leaders.Count.ToString();
            int titleW = (int)Math.Ceiling(g.MeasureString(title, fSectionTitle).Width);
            Rectangle cntPill = new Rectangle(rRosterHeader.Left + S(22) + titleW, rRosterHeader.Top + (rRosterHeader.Height - S(20)) / 2, S(24), S(20));
            using (GraphicsPath cp = UiPaint.MakeRoundRect(cntPill, S(10)))
            using (SolidBrush cb = new SolidBrush(pal.SurfaceWell))
                g.FillPath(cb, cp);
            using (SolidBrush ct = new SolidBrush(pal.SubText))
                g.DrawString(cntStr, fMicro, ct, cntPill, sfCenter);

            DrawCeramicBtn(g, rRosterAddBtn, lang == 1 ? "+ New" : "+ 添加", false, hoveredId == 1001, pressedId == 1001, true);

            // Smooth-scrolling leader rows
            int rowH = rosterRowH, rowGap = S(6), padTop = S(6);
            int totalH = padTop + leaders.Count * (rowH + rowGap);
            rosterScroll.SetRowMetrics(rRosterListViewport.Height, totalH, rRosterScrollTrack, rowH + rowGap);

            GraphicsState saved = g.Save();
            g.SetClip(rRosterListViewport, CombineMode.Intersect);

            int cardPadX = S(14);
            int cardW = rRosterListViewport.Width - cardPadX * 2 - (rosterScroll.CanScroll ? S(8) : 0);
            int scrollOff = rosterScroll.OffsetPx;
            LeaderBotView selected = GetSelectedLeader();

            for (int i = 0; i < leaders.Count; i++)
            {
                LeaderBotView lb = leaders[i];
                int ry = rRosterListViewport.Top + padTop + i * (rowH + rowGap) - scrollOff;
                if (ry + rowH < rRosterListViewport.Top - S(8) || ry > rRosterListViewport.Bottom + S(8)) continue;

                Rectangle cardR = new Rectangle(rRosterListViewport.Left + cardPadX, ry, cardW, rowH);
                bool isSel = (selected != null && lb.Id == selected.Id);
                bool isHov = (hoveredId == 1100 + i);
                bool isDrag = (leaderDragActive && leaderDragBotId == lb.Id);

                if (isSel || isDrag)
                {
                    FillRound(g, cardR, S(14), UiPaint.Blend(pal.Surface, PagePaper, isDrag ? 0.62f : 0.37f));
                    Rectangle bar = new Rectangle(cardR.Left + S(5), cardR.Top + S(18), S(3), cardR.Height - S(36));
                    using (GraphicsPath bp = UiPaint.MakeRoundRect(bar, S(2)))
                    using (SolidBrush ab = new SolidBrush(PageInk))
                        g.FillPath(ab, bp);
                }
                else if (isHov)
                {
                    using (GraphicsPath hp = UiPaint.MakeRoundRect(cardR, S(12)))
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(14, pal.Text)))
                        g.FillPath(hb, hp);
                }

                PetSpec spec = petLibrary.FindById(settings.GetPetForLeader(lb.Id, i));
                int avSz = S(42);
                int avX = cardR.Left + S(14);
                int avY = cardR.Top + (cardR.Height - avSz) / 2;
                DrawPetAvatar(g, spec, avX, avY, avSz);

                Color dotCol;
                string shortTag;
                string statusLine = GetLeaderStatusLine(lb, i, out dotCol, out shortTag);
                if (!isSel && HasStoredDraft(lb.Id)) { statusLine = I18n.T("有草稿", "Draft"); dotCol = pal.Accent; }

                // Live status dot on avatar corner
                int dotSz = S(10);
                Rectangle dotR = new Rectangle(avX + avSz - dotSz + S(1), avY + avSz - dotSz + S(1), dotSz, dotSz);
                using (SolidBrush ring = new SolidBrush(isSel ? pal.Surface : rosterBg))
                    g.FillEllipse(ring, dotR.X - S(2), dotR.Y - S(2), dotR.Width + S(4), dotR.Height + S(4));
                using (SolidBrush db = new SolidBrush(dotCol))
                    g.FillEllipse(db, dotR);

                int tx = avX + avSz + S(13);
                int tagW = S(38), midY = cardR.Top + rowH / 2;
                Rectangle tagR = new Rectangle(cardR.Right - S(10) - tagW, midY + S(3), tagW, S(21));
                bool highlightTag = (shortTag == I18n.T("主宠", "Main") || shortTag == I18n.T("边缘", "Edge"));
                using (GraphicsPath tp = UiPaint.MakeRoundRect(tagR, S(10)))
                using (SolidBrush tbg = new SolidBrush(shortTag == I18n.T("主宠", "Main") ? pal.AccentSoft : (shortTag == I18n.T("边缘", "Edge") ? Color.FromArgb(24, pal.Success) : pal.SurfaceWell)))
                    g.FillPath(tbg, tp);
                using (SolidBrush tfg = new SolidBrush(shortTag == I18n.T("主宠", "Main") ? pal.Accent : (shortTag == I18n.T("边缘", "Edge") ? pal.Success : pal.Muted)))
                    g.DrawString(shortTag, fMicro, tfg, tagR, sfCenter);

                int nameW = cardR.Right - tx - S(8);
                using (SolidBrush nb = new SolidBrush(pal.Text))
                    g.DrawString(lb.Name, fNav, nb, new RectangleF(tx, midY - S(25), nameW, S(24)), sfLeft);

                bool isBusyDot = (dotCol == pal.Accent || dotCol == pal.Danger);
                using (SolidBrush sb2 = new SolidBrush(isBusyDot ? dotCol : (highlightTag ? pal.SubText : pal.Muted)))
                    g.DrawString(statusLine, fMicro, sb2, new RectangleF(tx, midY + S(3), tagR.Left - tx - S(4), S(21)), sfLeft);
            }

            // Quiet drag-to-edge hint at bottom of roster
            string sideWord = settings.DockOnLeft ? I18n.T("左边缘", "left edge") : I18n.T("右边缘", "right edge");
            string sideLong = settings.DockOnLeft ? I18n.T("左侧边缘", "left edge") : I18n.T("右侧边缘", "right edge");
            string footNote = leaderDragActive
                ? (leaderDragOutside ? (I18n.T("松手派「", "Release to send ") + leaderDragName + I18n.T("」去", " to the ") + sideWord + " ✓") : (I18n.T("拖到窗口外或", "Drag outside or to the ") + sideLong))
                : (I18n.T("拖出头像，停靠到", "Drag to dock on the ") + sideWord);
            Rectangle footR = new Rectangle(rRosterListViewport.Left + S(10), rRosterListViewport.Bottom - S(28), rRosterListViewport.Width - S(20), S(22));
            if (leaderDragActive || totalH + S(30) <= rRosterListViewport.Height)
            {
                using (SolidBrush fbg = new SolidBrush(Color.FromArgb(230, rosterBg)))
                    g.FillRectangle(fbg, footR);
                using (SolidBrush ft = new SolidBrush(leaderDragActive ? PageInk : pal.Muted))
                    g.DrawString(footNote, fMicro, ft, footR, sfCenter);
            }

            g.Restore(saved);
            rosterScroll.Paint(g, rRosterScrollTrack, pal, uiScale);

            DrawCeramicBtn(g, rNewChat, I18n.T("＋ 新对话", "+ New chat"), true, hoveredId == 1002, pressedId == 1002, true);
            DrawCeramicBtn(g, rHistory, I18n.T("历史", "History"), false, hoveredId == 1003, pressedId == 1003, true);

        }

        Color GetUserBubbleFill()
        {
            return UiPaint.Blend(pal.Surface, Papers[0], pal.Mode == 1 ? 0.46f : 0.39f);
        }

        Graphics EnsureChatMeasureGraphics()
        {
            if (chatMeasureGfx == null)
            {
                chatMeasureBmp = new Bitmap(1, 1, PixelFormat.Format32bppArgb);
                chatMeasureGfx = Graphics.FromImage(chatMeasureBmp);
                chatMeasureGfx.TextRenderingHint = UiFonts.Rendering;
            }
            return chatMeasureGfx;
        }

        static string BuildArtifactsKey(AssistantMessageView m)
        {
            if (m == null || (m.ArtifactTitles.Count == 0 && m.ArtifactPaths.Count == 0)) return "";
            System.Text.StringBuilder sb = new System.Text.StringBuilder(64);
            for (int i = 0; i < m.ArtifactTitles.Count; i++) { sb.Append(m.ArtifactTitles[i] ?? ""); sb.Append('|'); }
            sb.Append('#');
            for (int i = 0; i < m.ArtifactPaths.Count; i++) { sb.Append(m.ArtifactPaths[i] ?? ""); sb.Append('|'); }
            return sb.ToString();
        }

        internal static string GetCopyableMessageText(AssistantMessageView m)
        {
            if (m == null) return "";
            string body = (m.Text ?? "").Trim();
            if (body.Length > 0) return body;
            if (m.Status == "error" && !string.IsNullOrWhiteSpace(m.ErrorText))
                return m.ErrorText.Trim();
            if (m.ArtifactTitles.Count > 0)
                return string.Join("\r\n", m.ArtifactTitles.ToArray());
            if (m.ArtifactPaths.Count > 0)
            {
                string[] names = new string[m.ArtifactPaths.Count];
                for (int i = 0; i < m.ArtifactPaths.Count; i++)
                    names[i] = Path.GetFileName(m.ArtifactPaths[i] ?? "");
                return string.Join("\r\n", names);
            }
            return "";
        }

        internal static bool TryCopyTextToClipboard(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string normalized = text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");
            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    Clipboard.SetText(normalized, TextDataFormat.UnicodeText);
                    return true;
                }
                catch
                {
                    try
                    {
                        Clipboard.SetDataObject(normalized, true);
                        return true;
                    }
                    catch
                    {
                        if (attempt < 4) System.Threading.Thread.Sleep(20);
                    }
                }
            }
            return false;
        }

        void OnCopyFeedbackTimerTick(object sender, EventArgs e)
        {
            copyFeedbackTimer.Stop();
            copiedMsgId = "";
            copiedUntilTicks = 0;
            if (activeTab == 0 && Visible)
                InvalidateChatStreamRegion();
        }

        internal bool CopyChatBubbleMessage(AssistantMessageView msg)
        {
            string txt = GetCopyableMessageText(msg);
            if (string.IsNullOrEmpty(txt)) return false;
            if (TryCopyTextToClipboard(txt))
            {
                copiedMsgId = msg.Id ?? "";
                copiedUntilTicks = DateTime.UtcNow.AddMilliseconds(1800).Ticks;
                copyFeedbackTimer.Stop();
                copyFeedbackTimer.Interval = 1850;
                copyFeedbackTimer.Start();
                if (activeTab == 0 && Visible)
                    InvalidateChatStreamRegion();
                return true;
            }
            SetComposerHint(I18n.T("剪贴板暂时被其他程序占用，请再点一次复制", "Clipboard busy. Try copying again."), true);
            return false;
        }

        void ToggleSpeakChatMessage(AssistantMessageView msg)
        {
            if (voiceEngine == null || msg == null || string.IsNullOrWhiteSpace(msg.Text)) return;
            LeaderBotView sel = GetSelectedLeader();
            if (speakingMsgId == msg.Id && voiceEngine.IsSpeaking)
            {
                speakingMsgId = "";
                voiceEngine.StopSpeaking();
            }
            else
            {
                speakingMsgId = msg.Id;
                string botId = sel != null ? sel.Id : "";
                voiceEngine.SpeakWithVoice(msg.Text, settings.GetVoiceForLeader(botId), settings.GetVoiceRateForLeader(botId));
            }
            InvalidateChatStreamRegion();
        }

        void ShowChatBubbleContextMenu(ChatBubbleLayout lay, Point clientPt, Point screenPt)
        {
            if (lay == null || lay.Msg == null) return;
            AssistantMessageView capMsg = lay.Msg;
            ChatBubbleLayout capLay = lay;
            Point capClientPt = clientPt;
            bool isUser = string.Equals(capMsg.Role, "user", StringComparison.OrdinalIgnoreCase);

            List<TactileMenuItem> items = new List<TactileMenuItem>();
            items.Add(TactileMenuItem.Action(
                I18n.T("复制整段对话", "Copy message"),
                delegate { CopyChatBubbleMessage(capMsg); },
                isEnabled: GetCopyableMessageText(capMsg).Length > 0,
                bold: true));
            items.Add(TactileMenuItem.Action(
                I18n.T("自由划选文字", "Select text"),
                delegate
                {
                    ActivateChatSelectBox(capLay, capClientPt, false);
                    RunOnUi(delegate { if (chatSelectBox.Visible) chatSelectBox.Focus(); });
                },
                isEnabled: !capLay.TextRect.IsEmpty && GetCopyableMessageText(capMsg).Length > 0));

            items.Add(CaptureMessage(GetCopyableMessageText(capMsg), capMsg.BotId));
            if (!isUser && !string.IsNullOrWhiteSpace(capMsg.Text))
            {
                items.Add(TactileMenuItem.Separator());
                bool isSpeakingThis = (!string.IsNullOrEmpty(speakingMsgId) && speakingMsgId == capMsg.Id && voiceEngine != null && voiceEngine.IsSpeaking);
                items.Add(TactileMenuItem.Action(
                    isSpeakingThis ? I18n.T("停止朗读", "Stop reading") : I18n.T("朗读这段话", "Read aloud"),
                    delegate { ToggleSpeakChatMessage(capMsg); },
                    isEnabled: voiceEngine != null));
            }

            TactilePopupMenu.ShowAt(this, screenPt, items, pal, uiScale, S(176));
        }

        void OnChatSelectBoxContextMenu(Point screenPt)
        {
            ChatBubbleLayout activeLay = FindChatLayoutByMsgId(chatSelectMsgId);
            AssistantMessageView activeMsg = activeLay != null ? activeLay.Msg : null;
            bool hasSel = chatSelectBox.SelectionLength > 0;
            string selectedSlice = hasSel ? chatSelectBox.SelectedText : "";

            List<TactileMenuItem> items = new List<TactileMenuItem>();
            if (hasSel)
            {
                items.Add(TactileMenuItem.Action(
                    I18n.T("复制选中文字", "Copy selection"),
                    delegate
                    {
                        if (TryCopyTextToClipboard(selectedSlice))
                            SetComposerHint(I18n.T("已复制选中的文字 ✓", "Copied ✓"), false);
                    },
                    bold: true));
            }
            if (hasSel) items.Add(CaptureMessage(selectedSlice, activeMsg == null ? selectedLeaderId : activeMsg.BotId));
            if (activeMsg != null)
            {
                items.Add(TactileMenuItem.Action(
                    I18n.T("复制整段对话", "Copy message"),
                    delegate { CopyChatBubbleMessage(activeMsg); },
                    bold: !hasSel));
            }
            items.Add(TactileMenuItem.Action(
                I18n.T("全选这段话", "Select all"),
                delegate
                {
                    if (chatSelectBox.Visible)
                    {
                        chatSelectBox.SelectAll();
                        chatSelectBox.Focus();
                    }
                }));

            if (activeMsg != null && !string.Equals(activeMsg.Role, "user", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(activeMsg.Text))
            {
                items.Add(TactileMenuItem.Separator());
                bool isSpeakingThis = (!string.IsNullOrEmpty(speakingMsgId) && speakingMsgId == activeMsg.Id && voiceEngine != null && voiceEngine.IsSpeaking);
                items.Add(TactileMenuItem.Action(
                    isSpeakingThis ? I18n.T("停止朗读", "Stop reading") : I18n.T("朗读这段话", "Read aloud"),
                    delegate { ToggleSpeakChatMessage(activeMsg); },
                    isEnabled: voiceEngine != null));
            }

            TactilePopupMenu.ShowAt(this, screenPt, items, pal, uiScale, S(176));
        }

        ChatBubbleLayout FindChatLayoutByMsgId(string msgId)
        {
            if (string.IsNullOrEmpty(msgId)) return null;
            for (int i = chatLayouts.Count - 1; i >= 0; i--)
            {
                if (chatLayouts[i].Msg != null && string.Equals(chatLayouts[i].Msg.Id, msgId, StringComparison.Ordinal))
                    return chatLayouts[i];
            }
            return null;
        }

        void OnChatSelectBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                DismissChatSelectBox();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
            if (e.Control && e.KeyCode == Keys.A)
            {
                chatSelectBox.SelectAll();
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
            if (e.Control && e.KeyCode == Keys.C && chatSelectBox.SelectionLength > 0)
            {
                if (TryCopyTextToClipboard(chatSelectBox.SelectedText))
                    SetComposerHint(I18n.T("已复制选中的文字 ✓", "Copied ✓"), false);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        void ActivateChatSelectBox(ChatBubbleLayout lay, Point clientPt, bool selectWord)
        {
            if (lay == null || lay.Msg == null || lay.TextRect.IsEmpty) return;
            string rawText = (lay.Msg.Text ?? "").Trim();
            if (rawText.Length == 0) rawText = GetCopyableMessageText(lay.Msg);
            if (rawText.Length == 0) return;

            int baseX = rChatStreamViewport.Left;
            int baseY = rChatStreamViewport.Top - chatScroll.OffsetPx;
            Rectangle screenTextR = new Rectangle(baseX + lay.TextRect.X, baseY + lay.TextRect.Y, lay.TextRect.Width, lay.TextRect.Height);

            int bubBotLimit = baseY + lay.BubbleRect.Bottom - S(6);
            if (!lay.StatusRect.IsEmpty) bubBotLimit = Math.Min(bubBotLimit, baseY + lay.StatusRect.Top - S(2));
            if (lay.ArtifactRects.Count > 0) bubBotLimit = Math.Min(bubBotLimit, baseY + lay.ArtifactRects[0].Top - S(2));

            int visTop = Math.Max(rChatStreamViewport.Top + S(2), screenTextR.Top);
            int visBot = Math.Min(rChatStreamViewport.Bottom - S(2), Math.Min(bubBotLimit, screenTextR.Bottom + S(4)));
            if (visBot <= visTop + S(12) || screenTextR.Width <= S(16)) return;

            bool isUser = string.Equals(lay.Msg.Role, "user", StringComparison.OrdinalIgnoreCase);
            chatSelectIsUser = isUser;
            chatSelectMsgId = lay.Msg.Id ?? "";

            string normText = rawText.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");
            chatSelectBox.Font = fChatBody;
            chatSelectBox.ForeColor = pal.Text;
            chatSelectBox.BackColor = isUser ? GetUserBubbleFill() : pal.Surface;
            chatSelectBox.Text = normText;
            chatSelectBox.SetBounds(screenTextR.Left, visTop, screenTextR.Width, visBot - visTop);
            chatSelectBox.Visible = true;
            chatSelectBox.BringToFront();
            chatSelectBox.Focus();

            int charIdx = GetTextBoxCharIndexForClientPoint(clientPt);
            if (selectWord)
            {
                SelectWordAt(chatSelectBox, charIdx);
            }
            else
            {
                chatSelectBox.SelectionStart = charIdx;
                chatSelectBox.SelectionLength = 0;
            }

            SetComposerHint(I18n.T("已进入划选模式：拖动选中任意文字，按 Ctrl+C 复制，按 Esc 退出", "Drag to select, Ctrl+C to copy, Esc to exit."), false);
            if (activeTab == 0 && Visible)
                InvalidateChatStreamRegion();
        }

        void DismissChatSelectBox()
        {
            bubbleDragPending = false;
            bubbleDragSelecting = false;
            bubbleDragLayoutIndex = -1;
            if (!chatSelectBox.Visible && string.IsNullOrEmpty(chatSelectMsgId)) return;

            chatSelectBox.Visible = false;
            chatSelectMsgId = "";
            if (composerStatusHint.StartsWith(I18n.T("已进入划选模式", "Select text"), StringComparison.Ordinal))
                composerStatusHint = "";
            if (activeTab == 0 && Visible)
            {
                InvalidateChatStreamRegion();
                Invalidate(rComposerCard);
            }
        }

        int GetTextBoxCharIndexForClientPoint(Point clientPt)
        {
            if (!chatSelectBox.Visible || chatSelectBox.TextLength == 0) return 0;
            int lx = (int)MathUtil.Clamp(clientPt.X - chatSelectBox.Left, 1, Math.Max(1, chatSelectBox.Width - 2));
            int ly = (int)MathUtil.Clamp(clientPt.Y - chatSelectBox.Top, 1, Math.Max(1, chatSelectBox.Height - 2));
            int idx = chatSelectBox.GetCharIndexFromPosition(new Point(lx, ly));
            if (idx < 0) idx = 0;
            if (idx == chatSelectBox.TextLength - 1 && chatSelectBox.TextLength > 0)
            {
                Point lastPos = chatSelectBox.GetPositionFromCharIndex(idx);
                if (lx > lastPos.X + (int)(fChatBody.Size * 0.45f) || ly > lastPos.Y + (int)(fChatBody.Size * 1.15f))
                    idx = chatSelectBox.TextLength;
            }
            return idx;
        }

        void ApplyChatSelectRange(int anchorIdx, int curIdx)
        {
            if (!chatSelectBox.Visible) return;
            int len = chatSelectBox.TextLength;
            int a = (int)MathUtil.Clamp(anchorIdx, 0, len);
            int b = (int)MathUtil.Clamp(curIdx, 0, len);
            int start = Math.Min(a, b);
            int selLen = Math.Abs(b - a);
            if (chatSelectBox.SelectionStart != start || chatSelectBox.SelectionLength != selLen)
            {
                chatSelectBox.SelectionStart = start;
                chatSelectBox.SelectionLength = selLen;
            }
        }

        static bool IsAsciiWordChar(char c)
        {
            return (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '_' || c == '-' || c == '.' || c == '%';
        }

        static bool IsClauseSeparator(char c)
        {
            return char.IsWhiteSpace(c)
                || c == '，' || c == '。' || c == '！' || c == '？' || c == '；' || c == '：' || c == '、'
                || c == '（' || c == '）' || c == '「' || c == '」' || c == '【' || c == '】'
                || c == ',' || c == ';' || c == ':' || c == '!' || c == '?' || c == '(' || c == ')' || c == '"' || c == '\'';
        }

        static void SelectWordAt(TextBox box, int idx)
        {
            string t = box.Text ?? "";
            if (t.Length == 0) return;
            if (idx >= t.Length) idx = t.Length - 1;
            if (idx < 0) idx = 0;

            char c = t[idx];
            if (char.IsWhiteSpace(c))
            {
                if (idx > 0 && !char.IsWhiteSpace(t[idx - 1])) { idx--; c = t[idx]; }
                else { box.SelectionStart = idx; box.SelectionLength = 1; return; }
            }

            int start = idx, end = idx + 1;
            if (IsAsciiWordChar(c))
            {
                while (start > 0 && IsAsciiWordChar(t[start - 1])) start--;
                while (end < t.Length && IsAsciiWordChar(t[end])) end++;
            }
            else if (!IsClauseSeparator(c))
            {
                int limitL = Math.Max(0, idx - 20);
                int limitR = Math.Min(t.Length, idx + 21);
                while (start > limitL && !IsClauseSeparator(t[start - 1]) && !IsAsciiWordChar(t[start - 1])) start--;
                while (end < limitR && !IsClauseSeparator(t[end]) && !IsAsciiWordChar(t[end])) end++;
            }
            box.SelectionStart = start;
            box.SelectionLength = Math.Max(1, end - start);
        }

        void DrawCopyMicroIcon(Graphics g, float x, float y, float sz, Color col)
        {
            using (Pen p = new Pen(col, Math.Max(1.05f, 1.12f * uiScale)))
            {
                p.LineJoin = LineJoin.Round;
                float w = sz * 0.68f, h = sz * 0.72f;
                g.DrawLine(p, x + sz * 0.30f, y, x + sz * 0.96f, y);
                g.DrawLine(p, x + sz * 0.96f, y, x + sz * 0.96f, y + h);
                using (GraphicsPath fp = UiPaint.MakeRoundRect(new RectangleF(x, y + sz * 0.26f, w, h), Math.Max(1.2f, 1.4f * uiScale)))
                    g.DrawPath(p, fp);
            }
        }

        void PaintChatPane(Graphics g, int lang, bool snapshotMode, Rectangle clip)
        {
            LeaderBotView lb = GetSelectedLeader();
            int leaderIdx = lb != null ? GetLeaderIndex(lb.Id) : 0;
            PetSpec leaderSpec = lb != null ? petLibrary.FindById(settings.GetPetForLeader(lb.Id, leaderIdx)) : ActivePet;

            // 1. Header bar (#FFFFFF porcelain sheet + bottom hairline)
            if (snapshotMode || clip.IntersectsWith(rChatHeader))
            {
                using (SolidBrush hbg = new SolidBrush(pal.Surface))
                    g.FillRectangle(hbg, rChatHeader);
                UiPaint.DrawInsetDivider(g, rChatHeader.Left, rChatHeader.Right, rChatHeader.Bottom - 1, pal.Hairline);

                if (lb != null)
                {
                    int avSz = S(40);
                    int avX = rChatHeader.Left + S(22);
                    int avY = rChatHeader.Top + (rChatHeader.Height - avSz) / 2;
                    DrawPetAvatar(g, leaderSpec, avX, avY, avSz);

                    int tx = avX + avSz + S(12);
                    int maxTw = Math.Max(S(60), rChatHdrDeployBtn.Left - tx - S(14));
                    int helperCnt = (hiveEngine != null && hiveEngine.IsReady) ? hiveEngine.GetBotHelperCount(lb.Id) : 0;
                    int nameMaxW = maxTw;
                    rChatHdrHelperBadge = Rectangle.Empty;
                    if (helperCnt > 0)
                    {
                        string helperText = "🐝 " + helperCnt + I18n.T("位帮手", " helpers");
                        int hPillW = Math.Max(S(76), (int)Math.Ceiling(g.MeasureString(helperText, fMicro).Width) + S(18));
                        int rawNameW = (int)Math.Ceiling(g.MeasureString(lb.Name, fSectionTitle).Width) + S(8);
                        int pillX = Math.Min(rChatHdrDeployBtn.Left - S(12) - hPillW, tx + Math.Min(rawNameW, Math.Max(S(48), maxTw - hPillW - S(8))));
                        if (pillX > tx + S(40))
                        {
                            rChatHdrHelperBadge = new Rectangle(pillX, rChatHeader.Top + S(11), hPillW, S(22));
                            nameMaxW = Math.Max(S(40), pillX - tx - S(6));
                            bool hHov = (hoveredId == 1014);
                            using (GraphicsPath hp = UiPaint.MakeRoundRect(rChatHdrHelperBadge, S(11)))
                            {
                                using (SolidBrush hb = new SolidBrush(hHov ? UiPaint.Blend(pal.AccentSoft, pal.Accent, 0.16f) : pal.AccentSoft))
                                    g.FillPath(hb, hp);
                                using (Pen hpen = new Pen(Color.FromArgb(hHov ? 190 : 120, pal.Accent), 0.9f))
                                    g.DrawPath(hpen, hp);
                            }
                            using (SolidBrush htb = new SolidBrush(pal.Accent))
                                g.DrawString(helperText, fMicro, htb, rChatHdrHelperBadge, sfCenter);
                        }
                    }

                    using (SolidBrush nb = new SolidBrush(pal.Text))
                        g.DrawString(lb.Name, fSectionTitle, nb, new RectangleF(tx, rChatHeader.Top + S(10), nameMaxW, S(24)), sfLeft);

                    string subLine = !string.IsNullOrWhiteSpace(lb.Role) ? lb.Role : I18n.T("私人助理总管", "Personal assistant");
                    if (hiveEngine != null && hiveEngine.IsReady)
                    {
                        string liveSt = hiveEngine.GetBotStatusText(lb.Id);
                        if (!string.IsNullOrWhiteSpace(liveSt)) subLine = liveSt + " · " + subLine;
                    }
                    using (SolidBrush sb = new SolidBrush(pal.SubText))
                        g.DrawString(subLine, fMicro, sb, new RectangleF(tx, rChatHeader.Top + S(36), maxTw, S(20)), sfLeft);

                    bool isDocked = IsLeaderDocked(lb.Id);
                    string depLabel = isDocked ? I18n.T("请回桌面", "Recall") : I18n.T("派去边缘", "Dock");
                    DrawCeramicBtn(g, rChatHdrDeployBtn, depLabel, isDocked, hoveredId == 1010, pressedId == 1010, true);
                    DrawCeramicDropdownBtn(g, rChatHdrPetBtn, I18n.T("外形", "Look"), hoveredId == 1011, pressedId == 1011);
                    DrawCeramicDropdownBtn(g, rChatHdrVoiceBtn, I18n.T("音色", "Voice"), hoveredId == 1012, pressedId == 1012);
                    UiPaint.FillTactileButton(g, rChatHdrMoreBtn, S(9), pal.Surface, pal.Hairline, false, hoveredId == 1013, pressedId == 1013);
                    // 直接画三个圆点，避免中文间隔号的全角字宽挤掉其它两个点。
                    float cxMore = rChatHdrMoreBtn.Left + rChatHdrMoreBtn.Width / 2f;
                    float cyMore = rChatHdrMoreBtn.Top + rChatHdrMoreBtn.Height / 2f + (pressedId == 1013 ? 1f : 0f);
                    float rad = 1.55f * uiScale;
                    using (SolidBrush dot = new SolidBrush(pal.Text))
                        for (int i = -1; i <= 1; i++) g.FillEllipse(dot, cxMore + i * S(6) - rad, cyMore - rad, 2 * rad, 2 * rad);
                }
            }

            // 1b. Calm Warm-Apricot Demo Mode Banner (when hiveEngine.IsDemoMode or PreviewDemoMode)
            if (!rDemoBanner.IsEmpty && (snapshotMode || clip.IntersectsWith(rDemoBanner)))
            {
                Color apFill = Color.FromArgb(254, 245, 234);
                Color apBorder = Color.FromArgb(236, 206, 174);
                Color apDot = Color.FromArgb(214, 118, 48);
                Color apInk = Color.FromArgb(118, 66, 28);
                using (GraphicsPath gp = UiPaint.MakeRoundRect(rDemoBanner, S(10)))
                {
                    using (SolidBrush fb = new SolidBrush(apFill)) g.FillPath(fb, gp);
                    using (Pen bp = new Pen(apBorder, 1.0f)) g.DrawPath(bp, gp);
                }
                float dSz = S(7);
                using (SolidBrush db = new SolidBrush(apDot))
                    g.FillEllipse(db, rDemoBanner.Left + S(12), rDemoBanner.Top + (rDemoBanner.Height - dSz) * 0.5f, dSz, dSz);
                int msgX = rDemoBanner.Left + S(26);
                int msgW = Math.Max(S(60), rDemoBannerBtn.Left - msgX - S(10));
                using (SolidBrush tb = new SolidBrush(apInk))
                    g.DrawString(I18n.T("演示模式 · 提醒和待办可直接使用，AI 对话需连接模型", "Demo · To-dos and timers work offline. Connect AI for chat."), fSmall, tb, new RectangleF(msgX, rDemoBanner.Top, msgW, rDemoBanner.Height), sfLeft);

                DrawCeramicBtn(g, rDemoBannerBtn, I18n.T("连接模型 →", "Connect →"), true, hoveredId == 1015, pressedId == 1015, true);
            }

            // 2. Live conversation stream
            if (snapshotMode || clip.IntersectsWith(rChatStreamViewport) || clip.IntersectsWith(rChatScrollTrack))
            {
                if (!snapshotMode && chatStreamDirty && ChatVisible) FlushPendingChatStream(clock.ElapsedMilliseconds);
                else if (chatLayoutDirty) RebuildChatLayouts();
                Rectangle streamClip = snapshotMode ? rChatStreamViewport : Rectangle.Intersect(clip, rChatStreamViewport);
                PaintChatStream(g, lb, leaderSpec, streamClip, snapshotMode || clip.IntersectsWith(rChatScrollTrack));
                if (!snapshotMode && latestOnToolbar != ShouldShowScrollToBottomPill() && !clip.Contains(rChatScrollBottomBtn))
                    Invalidate(rComposerCard);
            }

            // 3. Airy floating porcelain composer card
            if (snapshotMode || clip.IntersectsWith(rComposerCard))
                PaintComposerCard(g, lb, snapshotMode);

            // 4. Frosted drag-drop file/role overlay when dragging files over Tab 0
            if (chatDragFilesOver && lb != null)
            {
                if (rosterDragRoleOver)
                {
                    Rectangle rOv = new Rectangle(rRosterPane.Left + S(8), rRosterHeader.Bottom + S(8), rRosterPane.Width - S(16), rRosterPane.Bottom - rRosterHeader.Bottom - S(16));
                    PaintFrostedDropOverlay(g, rOv, I18n.T("松开导入助手或团队", "Drop to import an assistant or team"), I18n.T("支持角色守则文档、专家团文件夹与萌宠蛋", "Instructions, specialist folders and pet eggs"), true);
                }
                else
                {
                    Rectangle ovR = new Rectangle(rChatPane.Left + S(14), rChatHeader.Bottom + S(12), rChatPane.Width - S(28), winH - rChatHeader.Bottom - S(26));
                    PaintFrostedDropOverlay(g, ovR,
                        I18n.T("松开添加附件，发给「", "Drop to attach for “") + lb.Name + I18n.T("」", "”"),
                        I18n.T("确认后再发送   ·   文件夹只发顶层清单   ·   导入守则请拖到助手列表", "Review before sending · Folders list top-level names · Drop instructions on the assistant list"), false);
                }
            }
        }

        void PaintFrostedDropOverlay(Graphics g, Rectangle ovR, string title, string subtitle, bool compact)
        {
            using (GraphicsPath gp = UiPaint.MakeRoundRect(ovR, S(16)))
            {
                using (SolidBrush fb = new SolidBrush(Color.FromArgb(238, pal.Surface)))
                    g.FillPath(fb, gp);
                using (Pen dp = new Pen(pal.Accent, Math.Max(1.8f, 2.0f * uiScale)))
                {
                    dp.DashStyle = DashStyle.Dash;
                    g.DrawPath(dp, gp);
                }
            }
            Font tf = compact ? fSectionTitle : fPageTitle;
            Font sf = compact ? fSmall : fBody;
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(title, tf, tb, new RectangleF(ovR.X + S(14), ovR.Y + ovR.Height / 2 - S(28), ovR.Width - S(28), S(30)), sfCenterWrap);
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(subtitle, sf, sb, new RectangleF(ovR.X + S(14), ovR.Y + ovR.Height / 2 + S(8), ovR.Width - S(28), S(38)), sfCenterWrap);
        }

        static bool IsSafeHttpUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            string u = url.Trim();
            return u.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                || u.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
        }

        static void OpenSafeHttpUrl(string url)
        {
            if (!IsSafeHttpUrl(url)) return;
            try
            {
                Uri parsed;
                if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out parsed)) return;
                if (!string.Equals(parsed.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(parsed.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
                    return;
                Process.Start(new ProcessStartInfo(parsed.AbsoluteUri) { UseShellExecute = true });
            }
            catch { }
        }

        static string ExtractDateKeyAndLabel(string createdAt, out string displayLabel)
        {
            displayLabel = "";
            if (string.IsNullOrWhiteSpace(createdAt)) return "";
            string s = createdAt.Trim();
            // Bare "HH:mm" has no date part
            if (s.Length <= 8 && s.IndexOf('-') < 0 && s.IndexOf('/') < 0) return "";
            DateTime dt;
            if (!DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeLocal, out dt))
            {
                if (!DateTime.TryParse(s, out dt)) return "";
            }
            DateTime localDate = dt.Date;
            DateTime today = DateTime.Now.Date;
            if (localDate == today) displayLabel = I18n.T("今天", "Today");
            else if (localDate == today.AddDays(-1)) displayLabel = I18n.T("昨天", "Yesterday");
            else displayLabel = localDate.ToString(I18n.T("MM月dd日", "MMM d"), System.Globalization.CultureInfo.InvariantCulture);
            return localDate.ToString("yyyy-MM-dd");
        }

        static string FormatShortMessageTime(string createdAt)
        {
            if (string.IsNullOrWhiteSpace(createdAt)) return "";
            string s = createdAt.Trim();
            if (s.Length <= 8 && s.IndexOf('-') < 0 && s.IndexOf('/') < 0) return s;
            DateTime dt;
            if (DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeLocal, out dt) ||
                DateTime.TryParse(s, out dt))
                return dt.ToString("HH:mm");
            return s;
        }

        static bool ContainsInlineMarkdown(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            return text.IndexOf("**", StringComparison.Ordinal) >= 0
                || text.IndexOf('`') >= 0
                || text.IndexOf("](", StringComparison.Ordinal) >= 0
                || text.IndexOf("https://", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("http://", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static void AddPlainSpan(List<MdSpan> spans, string text, int start, int end)
        {
            if (end > start) spans.Add(new MdSpan { Kind = MdSpanKind.Plain, Text = text.Substring(start, end - start) });
        }

        static List<MdSpan> ParseInlineSpans(string text)
        {
            List<MdSpan> spans = new List<MdSpan>();
            if (string.IsNullOrEmpty(text)) return spans;
            int i = 0, len = text.Length;
            int plainStart = 0;
            var links = new InlineLinks();

            while (i < len)
            {
                // 1. Inline code: `code`
                if (text[i] == '`')
                {
                    int close = text.IndexOf('`', i + 1);
                    if (close > i + 1)
                    {
                        AddPlainSpan(spans, text, plainStart, i);
                        spans.Add(new MdSpan { Kind = MdSpanKind.InlineCode, Text = text.Substring(i + 1, close - i - 1) });
                        plainStart = i = close + 1;
                        continue;
                    }
                }

                // 2. Bold: **text**
                if (i + 3 < len && text[i] == '*' && text[i + 1] == '*')
                {
                    int close = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                    if (close > i + 2)
                    {
                        AddPlainSpan(spans, text, plainStart, i);
                        spans.Add(new MdSpan { Kind = MdSpanKind.Bold, Text = text.Substring(i + 2, close - i - 2) });
                        plainStart = i = close + 2;
                        continue;
                    }
                }

                // 3. Markdown link: [label](https://...)
                if (text[i] == '[')
                {
                    int mid, close;
                    if (links.TryRead(text, i, out mid, out close) && mid > i + 1)
                    {
                        string url = text.Substring(mid + 2, close - mid - 2).Trim();
                        if (IsSafeHttpUrl(url))
                        {
                            AddPlainSpan(spans, text, plainStart, i);
                            string label = text.Substring(i + 1, mid - i - 1);
                            spans.Add(new MdSpan { Kind = MdSpanKind.Link, Text = label, Url = url });
                            plainStart = i = close + 1;
                            continue;
                        }
                    }
                }

                // 4. Bare http:// or https:// URL
                if ((text[i] == 'h' || text[i] == 'H') &&
                    ((i + 8 <= len && string.Compare(text, i, "https://", 0, 8, StringComparison.OrdinalIgnoreCase) == 0) ||
                     (i + 7 <= len && string.Compare(text, i, "http://", 0, 7, StringComparison.OrdinalIgnoreCase) == 0)))
                {
                    int end = i;
                    while (end < len)
                    {
                        char ch = text[end];
                        if (char.IsWhiteSpace(ch) || ch == '）' || ch == ')' || ch == '，' || ch == '。' || ch == '；' || ch == '、' || ch == '」' || ch == '>' || ch == '"')
                            break;
                        end++;
                    }
                    while (end > i && (text[end - 1] == '.' || text[end - 1] == ',' || text[end - 1] == ';' || text[end - 1] == '!' || text[end - 1] == '?'))
                        end--;
                    if (end > i + 8)
                    {
                        string url = text.Substring(i, end - i);
                        AddPlainSpan(spans, text, plainStart, i);
                        spans.Add(new MdSpan { Kind = MdSpanKind.Link, Text = url, Url = url });
                        plainStart = i = end;
                        continue;
                    }
                }

                i++;
            }

            AddPlainSpan(spans, text, plainStart, len);
            return spans;
        }

        static readonly StringFormat SfInlineTypo = CreateInlineTypoFormat();
        static StringFormat CreateInlineTypoFormat()
        {
            StringFormat sf = new StringFormat(StringFormat.GenericTypographic);
            sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
            return sf;
        }

        Font FontForBlock(MdBlockKind kind, MdSpanKind spanKind)
        {
            if (spanKind == MdSpanKind.InlineCode) return fChatMono;
            if (spanKind == MdSpanKind.Link) return fChatLink;
            if (kind == MdBlockKind.Heading1) return fChatH1;
            if (kind == MdBlockKind.Heading2) return fChatH2;
            if (kind == MdBlockKind.Heading3) return fChatH3;
            return spanKind == MdSpanKind.Bold ? fChatBold : fChatBody;
        }

        float MeasureInlineWidth(Graphics g, string text, Font f)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            return g.MeasureString(text, f, 4000, SfInlineTypo).Width;
        }

        static int StableLineCount(string previous, string current)
        {
            if (string.IsNullOrWhiteSpace(previous)) return 0;
            previous = previous.Trim().Replace("\r\n", "\n").Replace("\r", "\n");
            int limit = Math.Min(previous.Length, current.Length);
            int lines = 0;
            for (int i = 0; i < limit; i++)
            {
                if (previous[i] != current[i]) return lines;
                if (current[i] == '\n') lines++;
            }
            return previous.Length == current.Length ? lines + 1 : lines;
        }

        // 长段落逐字增长时，重算尾部两行。换行前后的标点和单词仍可重新分配。
        static int ReuseWrappedLines(MdBlockLayout prior, MdSpan span, List<MdWrappedRun> runs,
            ref float x, ref float y, float lineHeight, ref float widest)
        {
            if (prior == null || prior.TailText == null || prior.Runs.Count - prior.TailStart < 3) return 0;
            List<MdWrappedRun> old = prior.Runs;
            MdWrappedRun first = old[prior.TailStart];
            if (span.Kind != first.Kind || span.Url != first.Url || first.X != x || first.Y != y || first.H != lineHeight) return 0;
            int common = prior.TailText.Length - old[old.Count - 1].Text.Length;
            if (span.Text.Length < common || string.CompareOrdinal(prior.TailText, 0, span.Text, 0, common) != 0) return 0;

            int offset = 0;
            for (int i = prior.TailStart; i < old.Count - 2; i++)
            {
                MdWrappedRun run = old[i];
                runs.Add(run);
                widest = Math.Max(widest, run.X + run.W);
                offset += run.Text.Length;
            }
            x = 0;
            y = old[old.Count - 2].Y;
            return offset;
        }

        int CodePadX { get { return S(14); } }
        int CodePadY { get { return S(12); } }

        int CodeLineHeight(Graphics g)
        {
            return Math.Max(S(22), (int)Math.Ceiling(fChatMono.GetHeight(g)) + S(5));
        }

        int BlockGap(MdBlockKind kind)
        {
            if (kind == MdBlockKind.Blank) return 0;
            if (kind == MdBlockKind.BulletItem || kind == MdBlockKind.OrderedItem) return S(5);
            return S(8);
        }

        void LayoutMarkdownBlocks(Graphics g, string text, int maxW, List<MdBlockLayout> outBlocks, out int outW, out int outH, ChatBubbleLayout previous = null)
        {
            outBlocks.Clear();
            outW = 0;
            outH = 0;
            if (string.IsNullOrEmpty(text)) return;

            string norm = text.Replace("\r\n", "\n").Replace("\r", "\n");
            string[] lines = norm.Split('\n');
            int paraGap = BlockGap(MdBlockKind.Paragraph);
            int baseLineH = Math.Max(S(28), (int)Math.Ceiling(fChatBody.GetHeight(g)) + S(5));
            int blankH = Math.Max(S(8), (int)Math.Ceiling(baseLineH * 0.34f));
            int cy = 0;

            int li = 0;
            // 只复用开头完全相同的整块。正在补全的末行和未结束的代码块从头排版。
            if (previous != null)
            {
                int stable = StableLineCount(previous.CachedText, norm);
                foreach (MdBlockLayout block in previous.MdBlocks)
                {
                    if (li + block.SourceLines > stable) break;
                    outBlocks.Add(block);
                    outW = Math.Max(outW, block.Width);
                    cy = block.Top + block.Height + BlockGap(block.Kind);
                    li += block.SourceLines;
                }
            }
            while (li < lines.Length)
            {
                string raw = lines[li];
                string trimmed = raw.Trim();

                // Fenced code block: ``` ... ```
                if (trimmed.StartsWith("```", StringComparison.Ordinal))
                {
                    int codeStart = li;
                    List<string> codeLines = new List<string>();
                    li++;
                    while (li < lines.Length && !lines[li].Trim().StartsWith("```", StringComparison.Ordinal))
                    {
                        codeLines.Add(lines[li]);
                        li++;
                    }
                    if (li < lines.Length) li++; // consume closing ```
                    if (codeLines.Count == 0) codeLines.Add(" ");

                    int codePadX = CodePadX, codePadY = CodePadY;
                    int codeLineH = CodeLineHeight(g);
                    int maxCodeInnerW = Math.Max(S(60), maxW - codePadX * 2);
                    List<string> wrappedCode = new List<string>(codeLines.Count);
                    int widestCode = S(80);

                    for (int c = 0; c < codeLines.Count; c++)
                    {
                        string cl = codeLines[c].Replace("\t", "    ");
                        if (cl.Length == 0) { wrappedCode.Add(""); continue; }
                        float width;
                        int firstTake = FitPrefixLength(g, cl, 0, maxCodeInnerW, fChatMono, out width);
                        if (firstTake == cl.Length)
                        {
                            wrappedCode.Add(cl);
                            widestCode = Math.Max(widestCode, (int)Math.Ceiling(width));
                        }
                        else
                        {
                            int pos = 0;
                            while (pos < cl.Length)
                            {
                                int take = pos == 0 ? firstTake : FitPrefixLength(g, cl, pos, maxCodeInnerW, fChatMono, out width);
                                if (take == 0) take = NextTextLength(cl, pos);
                                string piece = cl.Substring(pos, take);
                                wrappedCode.Add(piece);
                                widestCode = maxCodeInnerW;
                                pos += take;
                            }
                        }
                    }

                    if (cy > 0) cy += S(4);
                    int blkW = Math.Min(maxW, widestCode + codePadX * 2);
                    int blkH = codePadY * 2 + wrappedCode.Count * codeLineH;
                    outBlocks.Add(new MdBlockLayout
                    {
                        Kind = MdBlockKind.CodeBlock,
                        SourceLines = li - codeStart,
                        Top = cy,
                        Width = blkW,
                        Height = blkH,
                        CodeLines = wrappedCode
                    });
                    if (blkW > outW) outW = blkW;
                    cy += blkH + paraGap;
                    continue;
                }

                li++;

                if (trimmed.Length == 0)
                {
                    outBlocks.Add(new MdBlockLayout { Kind = MdBlockKind.Blank, Top = cy, Height = blankH, Width = 0 });
                    cy += blankH;
                    continue;
                }

                // Detect block kind: Headings / Unordered list / Ordered list / Paragraph
                MdBlockKind kind = MdBlockKind.Paragraph;
                string prefix = "";
                string content = raw;
                int prefixColW = 0;

                if (trimmed.StartsWith("### ", StringComparison.Ordinal))
                {
                    kind = MdBlockKind.Heading3;
                    content = trimmed.Substring(4).Trim();
                    if (cy > 0) cy += S(5);
                }
                else if (trimmed.StartsWith("## ", StringComparison.Ordinal))
                {
                    kind = MdBlockKind.Heading2;
                    content = trimmed.Substring(3).Trim();
                    if (cy > 0) cy += S(6);
                }
                else if (trimmed.StartsWith("# ", StringComparison.Ordinal))
                {
                    kind = MdBlockKind.Heading1;
                    content = trimmed.Substring(2).Trim();
                    if (cy > 0) cy += S(7);
                }
                else if ((trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal)) && trimmed.Length > 2)
                {
                    kind = MdBlockKind.BulletItem;
                    prefix = "•";
                    content = trimmed.Substring(2).Trim();
                    prefixColW = S(18);
                }
                else
                {
                    // Check ordered list "1. " .. "99. "
                    int dotIdx = -1;
                    int d = 0;
                    while (d < trimmed.Length && d < 3 && trimmed[d] >= '0' && trimmed[d] <= '9') d++;
                    if (d > 0 && d + 1 < trimmed.Length && trimmed[d] == '.' && trimmed[d + 1] == ' ')
                        dotIdx = d;
                    if (dotIdx > 0)
                    {
                        kind = MdBlockKind.OrderedItem;
                        prefix = trimmed.Substring(0, dotIdx + 1);
                        content = trimmed.Substring(dotIdx + 2).Trim();
                        prefixColW = Math.Max(S(22), (int)Math.Ceiling(MeasureInlineWidth(g, prefix + " ", fChatBody)) + S(4));
                    }
                }

                int availW = Math.Max(S(48), maxW - prefixColW);
                Font blockFont = FontForBlock(kind, MdSpanKind.Plain);
                int blkMinLineH = Math.Max(baseLineH, (int)Math.Ceiling(blockFont.GetHeight(g)) + S(5));

                // GDI+ 一次测量超长段落可能失败。长文与富文本共用逐行排版，只绘制可见行。
                bool hasMarkup = ContainsInlineMarkdown(content);
                // 一行文字保留快速绘制。换行后统一用下面的行距和中文标点规则。
                if (content.Length <= 768 && !hasMarkup && MeasureInlineWidth(g, content, blockFont) + S(8) <= availW)
                {
                    SizeF sz = g.MeasureString(content, blockFont, availW, sfChatWrap);
                    int pw = Math.Min(maxW, prefixColW + (int)Math.Ceiling(sz.Width) + S(8));
                    int ph = Math.Max(blkMinLineH, (int)Math.Ceiling(sz.Height) + S(3));
                    outBlocks.Add(new MdBlockLayout
                    {
                        Kind = kind,
                        Prefix = prefix,
                        PrefixColW = prefixColW,
                        FastPlainText = content,
                        Top = cy,
                        Width = pw,
                        Height = ph
                    });
                    if (pw > outW) outW = pw;
                    cy += ph + BlockGap(kind);
                    continue;
                }

                // Inline Markdown flow layout (**bold**, `code`, [link](url), bare https://...)
                List<MdSpan> spans = hasMarkup ? ParseInlineSpans(content)
                    : new List<MdSpan> { new MdSpan { Kind = MdSpanKind.Plain, Text = content } };
                List<MdWrappedRun> runs = new List<MdWrappedRun>();
                string tailText = null;
                int tailStart = 0;
                float rx = 0f;
                float ry = 0f;
                float lineH = blkMinLineH;
                float widestLine = 0f;
                int codePillPadX = S(5);

                for (int si = 0; si < spans.Count; si++)
                {
                    MdSpan sp = spans[si];
                    if (string.IsNullOrEmpty(sp.Text)) continue;
                    Font sf = FontForBlock(kind, sp.Kind);
                    float spLineH = Math.Max(blkMinLineH, (float)Math.Ceiling(sf.GetHeight(g)) + S(5));
                    if (spLineH > lineH) lineH = spLineH;

                    if (sp.Kind == MdSpanKind.InlineCode)
                    {
                        int inner = Math.Max(1, availW - codePillPadX * 2 - S(2));
                        int offset = 0;
                        while (offset < sp.Text.Length)
                        {
                            float width;
                            int take = FitPrefixLength(g, sp.Text, offset, inner, sf, out width);
                            if (take == 0) take = NextTextLength(sp.Text, offset);
                            string part = sp.Text.Substring(offset, take);
                            float cw = (width >= 0 ? width : MeasureInlineWidth(g, part, sf)) + codePillPadX * 2f;
                            if (rx > 0.5f && (offset > 0 || rx + cw > availW))
                            {
                                widestLine = Math.Max(widestLine, rx);
                                rx = 0f;
                                ry += lineH;
                            }
                            runs.Add(new MdWrappedRun { Kind = sp.Kind, Text = part, Url = sp.Url, X = rx, Y = ry, W = cw, H = lineH });
                            rx += cw + S(2);
                            widestLine = Math.Max(widestLine, rx);
                            offset += take;
                        }
                        continue;
                    }

                    int pos = 0;
                    string sText = sp.Text;
                    if (si == spans.Count - 1 && sText.Length > 256)
                    {
                        tailText = sText;
                        tailStart = runs.Count;
                        if (previous != null && outBlocks.Count < previous.MdBlocks.Count)
                        {
                            MdBlockLayout prior = previous.MdBlocks[outBlocks.Count];
                            if (prior.Kind == kind && prior.PrefixColW == prefixColW)
                                pos = ReuseWrappedLines(prior, sp, runs, ref rx, ref ry, lineH, ref widestLine);
                        }
                    }
                    while (pos < sText.Length)
                    {
                        float remain = availW - rx;
                        if (remain < S(18) && rx > 0.5f)
                        {
                            if (rx > widestLine) widestLine = rx;
                            rx = 0f;
                            ry += lineH;
                            remain = availW;
                        }

                        float pw;
                        int take = FitPrefixLength(g, sText, pos, remain, sf, out pw);
                        if (take <= 0)
                        {
                            if (rx > 0.5f)
                            {
                                if (rx > widestLine) widestLine = rx;
                                rx = 0f;
                                ry += lineH;
                                continue;
                            }
                            take = NextTextLength(sText, pos);
                        }
                        string piece = sText.Substring(pos, take);
                        if (pw < 0) pw = MeasureInlineWidth(g, piece, sf);
                        runs.Add(new MdWrappedRun { Kind = sp.Kind, Text = piece, Url = sp.Url, X = rx, Y = ry, W = pw, H = lineH });
                        rx += pw;
                        if (rx > widestLine) widestLine = rx;
                        pos += take;

                        if (pos < sText.Length)
                        {
                            rx = 0f;
                            ry += lineH;
                        }
                    }
                }

                int totalBlkH = Math.Max(blkMinLineH, (int)Math.Ceiling(ry + lineH));
                int totalBlkW = Math.Min(maxW, prefixColW + (int)Math.Ceiling(widestLine) + S(6));
                outBlocks.Add(new MdBlockLayout
                {
                    Kind = kind,
                    Prefix = prefix,
                    PrefixColW = prefixColW,
                    Top = cy,
                    Width = totalBlkW,
                    Height = totalBlkH,
                    TailStart = tailStart,
                    TailText = tailText,
                    Runs = runs
                });
                if (totalBlkW > outW) outW = totalBlkW;
                cy += totalBlkH + BlockGap(kind);
            }

            if (outBlocks.Count > 0)
                cy -= BlockGap(outBlocks[outBlocks.Count - 1].Kind);
            outH = Math.Max(baseLineH, cy + S(2));
        }

        static int NextTextLength(string text, int start)
        {
            return System.Globalization.StringInfo.GetNextTextElement(text, start).Length;
        }

        // 把试排时已测出的宽度交给调用方。为避让标点或完整单词而回退时才需要重测。
        int FitPrefixLength(Graphics g, string s, int start, float maxW, Font font, out float width)
        {
            width = -1;
            int remain = s.Length - start;
            if (remain <= 0) return 0;
            // 从一行够用的小段开始试宽。逐行测量整段剩余正文会让长回答越来越慢。
            int best = 0, hi = Math.Min(remain, Math.Max(8, (int)Math.Ceiling(maxW * 1.2f / font.Size)));
            float lowWidth = 0, highWidth;
            while (true)
            {
                highWidth = MeasureInlineWidth(g, s.Substring(start, hi), font);
                if (highWidth > maxW) break;
                if (hi == remain) { width = highWidth; return remain; }
                lowWidth = highWidth;
                best = hi;
                hi = Math.Min(remain, hi * 2);
            }
            // 先用实测字宽估算一行能放多少字，最多估算两次，再二分查找。最终以实测为准。
            int attempts = 0;
            while (best + 1 < hi)
            {
                int mid = (best + hi) >> 1;
                if (attempts++ < 2 && hi - best > 2)
                {
                    int estimate = (int)((maxW - lowWidth) * (hi - best) / (highWidth - lowWidth));
                    mid = Math.Max(best + 1, Math.Min(hi - 1, best + estimate));
                }
                float w = MeasureInlineWidth(g, s.Substring(start, mid), font);
                if (w <= maxW) { best = mid; lowWidth = w; }
                else { hi = mid; highWidth = w; }
            }
            int measured = best;
            if (best <= 0) return 0;
            if (char.IsLowSurrogate(s[start + best]) && char.IsHighSurrogate(s[start + best - 1])) best--;
            if (best <= 0) return 0;
            // 正文尽量不把句读符号推到下一行，也不让左括号单独留在上一行。
            if (font != fChatMono)
            {
                // “），”等连续句读应和前一个字一起换行。保留原文和链接偏移。
                int limit = Math.Max(0, best - 6);
                while (best > limit && ("，。、；：！？）》」』】”’".IndexOf(s[start + best]) >= 0 ||
                    "（《「『【“‘".IndexOf(s[start + best - 1]) >= 0))
                {
                    best--;
                    if (best > 0 && char.IsLowSurrogate(s[start + best]) && char.IsHighSurrogate(s[start + best - 1])) best--;
                }
                if (best == 0) return 0;
            }
            // Avoid splitting an ASCII word mid-word when a nearby space exists
            if (best < remain && IsAsciiWordChar(s[start + best - 1]) && IsAsciiWordChar(s[start + best]))
            {
                int sp = best - 1;
                while (sp > 0 && IsAsciiWordChar(s[start + sp])) sp--;
                if (sp > 0 && (char.IsWhiteSpace(s[start + sp]) ||
                    (sp >= best * 2 / 3 && (s[start + sp] == '/' || s[start + sp] == '\\'))))
                    best = sp + 1;
            }
            if (best == measured) width = lowWidth;
            return best;
        }

        void DrawMarkdownBlocks(Graphics g, List<MdBlockLayout> blocks, Rectangle rect)
        {
            if (blocks == null || blocks.Count == 0 || rect.Width <= 2 || rect.Height <= 2) return;
            RectangleF visible = g.VisibleClipBounds;
            float margin = S(6);
            Color inlineCodeBg = Color.FromArgb(243, 240, 233); // #F3F0E9
            Color codeCardBg = Color.FromArgb(246, 244, 239);   // #F6F4EF

            using (SolidBrush inkBr = new SolidBrush(pal.Text))
            using (SolidBrush subBr = new SolidBrush(pal.SubText))
            using (SolidBrush linkBr = new SolidBrush(pal.Accent))
            using (SolidBrush codePillBr = new SolidBrush(inlineCodeBg))
            using (SolidBrush codeCardBr = new SolidBrush(codeCardBg))
            using (Pen codeBorderPen = new Pen(Color.FromArgb(170, pal.Hairline), 0.9f))
            {
                for (int i = 0; i < blocks.Count; i++)
                {
                    MdBlockLayout b = blocks[i];
                    if (b.Kind == MdBlockKind.Blank) continue;
                    int by = rect.Top + b.Top;
                    if (by > visible.Bottom + margin) break;
                    if (by + b.Height < visible.Top - margin) continue;

                    if (b.Kind == MdBlockKind.CodeBlock)
                    {
                        Rectangle cardR = new Rectangle(rect.Left, by, Math.Min(rect.Width, Math.Max(b.Width, rect.Width)), b.Height);
                        using (GraphicsPath gp = UiPaint.MakeRoundRect(cardR, S(8)))
                        {
                            g.FillPath(codeCardBr, gp);
                            g.DrawPath(codeBorderPen, gp);
                        }
                        int padX = CodePadX, padY = CodePadY;
                        int lh = CodeLineHeight(g);
                        if (b.CodeLines != null)
                        {
                            int first = Math.Max(0, (int)((visible.Top - cardR.Top - padY) / lh) - 1);
                            for (int c = first; c < b.CodeLines.Count && cardR.Top + padY + c * lh < visible.Bottom + margin; c++)
                            {
                                RectangleF lr = new RectangleF(cardR.Left + padX, cardR.Top + padY + c * lh, Math.Max(4, cardR.Width - padX * 2), lh + S(2));
                                g.DrawString(b.CodeLines[c], fChatMono, inkBr, lr, SfInlineTypo);
                            }
                        }
                        continue;
                    }

                    // Bullet / Ordered list prefix
                    if (b.PrefixColW > 0 && !string.IsNullOrEmpty(b.Prefix))
                    {
                        Font pf = (b.Kind == MdBlockKind.BulletItem) ? fChatBold : fChatBody;
                        g.DrawString(b.Prefix, pf, b.Kind == MdBlockKind.BulletItem ? linkBr : subBr,
                            new RectangleF(rect.Left, by, b.PrefixColW, S(28)), sfLeft);
                    }

                    int textX = rect.Left + b.PrefixColW;

                    if (b.Runs == null || b.Runs.Count == 0)
                    {
                        if (!string.IsNullOrEmpty(b.FastPlainText))
                        {
                            Font bf = FontForBlock(b.Kind, MdSpanKind.Plain);
                            g.DrawString(b.FastPlainText, bf, inkBr, textX, by + S(1), SfInlineTypo);
                        }
                        continue;
                    }

                    int codePadX = S(5);
                    for (int r = 0; r < b.Runs.Count; r++)
                    {
                        MdWrappedRun run = b.Runs[r];
                        float rx = textX + run.X;
                        float ry = by + run.Y;
                        if (ry > visible.Bottom + margin) break;
                        if (ry + run.H < visible.Top - margin) continue;
                        Font rf = FontForBlock(b.Kind, run.Kind);

                        if (run.Kind == MdSpanKind.InlineCode)
                        {
                            float ph = Math.Max(S(18), rf.GetHeight(g) + S(4));
                            float py = ry + Math.Max(0f, (run.H - ph) * 0.42f);
                            RectangleF pillR = new RectangleF(rx, py, Math.Max(S(14), run.W), ph);
                            using (GraphicsPath pp = UiPaint.MakeRoundRect(pillR, S(5)))
                            {
                                g.FillPath(codePillBr, pp);
                                g.DrawPath(codeBorderPen, pp);
                            }
                            g.DrawString(run.Text, rf, inkBr, rx + codePadX, py + S(2), SfInlineTypo);
                        }
                        else if (run.Kind == MdSpanKind.Link)
                        {
                            g.DrawString(run.Text, rf, linkBr, rx, ry + S(1), SfInlineTypo);
                        }
                        else
                        {
                            g.DrawString(run.Text, rf, inkBr, rx, ry + S(1), SfInlineTypo);
                        }
                    }
                }
            }
        }

        internal Bitmap MarkdownPreviewRender(string markdownText, int widthPx, float scale)
        {
            float prevScale = uiScale;
            float prevReal = realDpi;
            float sc = (float)MathUtil.Clamp(scale, 1.0, 2.5);
            uiScale = sc;
            realDpi = sc;
            RebuildFonts(sc);
            try
            {
                int w = Math.Max(S(260), widthPx);
                int pad = S(18);
                int innerW = w - pad * 2;
                List<MdBlockLayout> blocks = new List<MdBlockLayout>();
                Graphics mg = EnsureChatMeasureGraphics();
                int outW, outH;
                LayoutMarkdownBlocks(mg, markdownText ?? "", innerW, blocks, out outW, out outH);
                int h = outH + pad * 2;
                Bitmap bmp = new Bitmap(w, Math.Max(S(48), h), PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = UiFonts.Rendering;
                    g.Clear(pal.WindowBg);
                    Rectangle bub = new Rectangle(S(4), S(4), w - S(8), bmp.Height - S(8));
                    UiPaint.FillSoftSurface(g, bub, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);
                    DrawMarkdownBlocks(g, blocks, new Rectangle(pad, pad, innerW, outH));
                }
                return bmp;
            }
            finally
            {
                uiScale = prevScale;
                realDpi = prevReal;
                RebuildFonts(Math.Min(Math.Max(uiScale, realDpi), uiScale * 1.10f));
            }
        }

        string BuildTeamPartKey(AssistantMessageView m)
        {
            if (m == null || string.IsNullOrEmpty(m.TeamPartType)) return "";
            if (m.TeamPartType != "team_handoff" && m.TeamPartType != "team_admit") return "";
            string id = m.TeamPartType == "team_handoff" ? (m.TeamHandoffId ?? m.TeamPartId ?? "") : (m.TeamMemberId ?? m.TeamPartId ?? "");
            bool done = resolvedTeamPartIds.Contains(m.TeamPartType + ":" + id);
            return m.TeamPartType + "|" + id + "|" + (m.TeamPeerName ?? "") + "|" + (m.TeamPartRisk ?? "") + "|" + (done ? "1" : "0");
        }

        // 布局与显示共用同一个状态，避免已完成的提醒被画成“正在思考”。
        static string MessageStatusLabel(AssistantMessageView message, string dots)
        {
            if (message.Role == "user") return "";
            switch (message.Status)
            {
                case "error": return string.IsNullOrWhiteSpace(message.ErrorText) ? I18n.T("回复未成功，请重试或检查模型设置", "No reply. Retry or check model settings.") : message.ErrorText;
                case "awaiting_approval": return I18n.T("等待你确认一项操作", "Waiting for your approval");
                case "tool_running": return (string.IsNullOrWhiteSpace(message.ActiveToolTitle) ? I18n.T("正在调用工具", "Using a tool") : I18n.T("正在使用：", "Using ") + message.ActiveToolTitle) + dots;
                case "thinking": case "queued": return I18n.T("正在思考整理", "Thinking…") + dots;
                default: return message.HasWarning ? I18n.T("请核对回复中的注意事项", "Check the notes in the reply.") : "";
            }
        }

        void RebuildChatLayouts()
        {
            chatLayoutDirty = false;
            LastChatLayoutMeasuredCount = 0;
            LastChatLayoutReusedCount = 0;

            List<AssistantMessageView> msgs = GetCurrentChatMessages();
            if (msgs == null || msgs.Count == 0)
            {
                chatLayouts.Clear();
                prevChatLayouts.Clear();
                chatScroll.SetMetrics(rChatStreamViewport.Height, 0, rChatScrollTrack);
                return;
            }

            // 切换语言或时区后重新排版，避免沿用旧的日期和状态文字。
            prevChatLayouts.Clear();
            TimeZoneInfo zone = TimeZoneInfo.Local;
            if (chatTimeZone == zone && chatLayoutEnglish == I18n.English)
                prevChatLayouts.AddRange(chatLayouts);
            chatTimeZone = zone;
            chatLayoutEnglish = I18n.English;
            chatLayouts.Clear();

            Dictionary<string, ChatBubbleLayout> prevById = null;

            int padX = S(22);
            int avSz = S(36), avGap = S(12);
            int vpW = rChatStreamViewport.Width;
            int maxBubW = Math.Max(S(200), (int)(vpW * 0.74f));
            int bubPadX = S(22), bubPadY = S(16);
            float fontPx = fChatBody != null ? fChatBody.Size : 17f;
            int y = S(18);
            int prevCount = prevChatLayouts.Count;
            Graphics measureG = null;
            string prevDateKey = "";

            for (int i = 0; i < msgs.Count; i++)
            {
                AssistantMessageView m = msgs[i];
                if (m == null) continue;

                // 同一天的历史消息沿用日期。每天首条重新判定“今天 / 昨天”，跨午夜也会更新。
                ChatBubbleLayout old = i < prevCount ? prevChatLayouts[i] : null;
                string dividerForThis = "";
                string dateKey;
                if (old != null && old.CachedCreatedAt == (m.CreatedAt ?? "") &&
                    (old.DateKey.Length == 0 || old.DateKey == prevDateKey))
                    dateKey = old.DateKey;
                else
                {
                    string dateLabel;
                    dateKey = ExtractDateKeyAndLabel(m.CreatedAt, out dateLabel);
                    if (dateKey.Length != 0 && dateKey != prevDateKey)
                    {
                        prevDateKey = dateKey;
                        dividerForThis = dateLabel;
                    }
                    else if (dateKey.Length != 0) dateKey = prevDateKey;
                }

                string artKey = BuildArtifactsKey(m);
                string teamKey = BuildTeamPartKey(m);
                ChatBubbleLayout reused = null;

                // Fast path O(1): exact same slot index
                if (i < prevCount && prevChatLayouts[i].MatchesInputs(m, maxBubW, vpW, fontPx, uiScale, artKey, dividerForThis, teamKey))
                {
                    reused = prevChatLayouts[i];
                }
                else if (prevCount > 0 && !string.IsNullOrEmpty(m.Id) && (i >= prevCount || prevChatLayouts[i].CachedMsgId != m.Id))
                {
                    if (prevById == null)
                    {
                        prevById = new Dictionary<string, ChatBubbleLayout>(prevCount, StringComparer.Ordinal);
                        for (int p = 0; p < prevCount; p++)
                        {
                            string pid = prevChatLayouts[p].CachedMsgId;
                            if (!string.IsNullOrEmpty(pid) && !prevById.ContainsKey(pid))
                                prevById[pid] = prevChatLayouts[p];
                        }
                    }
                    ChatBubbleLayout cand;
                    if (prevById.TryGetValue(m.Id, out cand) && cand.MatchesInputs(m, maxBubW, vpW, fontPx, uiScale, artKey, dividerForThis, teamKey))
                        reused = cand;
                }

                if (reused != null)
                {
                    reused.Msg = m;
                    reused.ShiftTopTo(y);
                    chatLayouts.Add(reused);
                    y += reused.Height + S(16);
                    LastChatLayoutReusedCount++;
                    continue;
                }

                if (measureG == null) measureG = EnsureChatMeasureGraphics();
                LastChatLayoutMeasuredCount++;

                bool isUser = string.Equals(m.Role, "user", StringComparison.OrdinalIgnoreCase);

                ChatBubbleLayout lay = new ChatBubbleLayout();
                lay.Msg = m;
                lay.Top = y;
                lay.DateDividerText = dividerForThis;

                int bubTopY = y;
                if (!string.IsNullOrEmpty(dividerForThis))
                {
                    int divW = Math.Max(S(68), (int)Math.Ceiling(measureG.MeasureString(dividerForThis, fMicro).Width) + S(24));
                    lay.DateDividerRect = new Rectangle((vpW - divW) / 2, y, divW, S(22));
                    bubTopY = y + S(32);
                }

                string bodyText = (m.Text ?? "").Trim();
                string liveStatus = isUser ? "" : MessageStatusLabel(m, "...");
                bool isErrMsg = !isUser && m.Status == "error";
                if (bodyText.Length == 0 && liveStatus.Length == 0 && m.ArtifactTitles.Count == 0 && string.IsNullOrEmpty(teamKey))
                    bodyText = isUser ? I18n.T("（附带文件）", " (Attachment)") : "…";

                int maxTextW = maxBubW - bubPadX * 2;
                int textW = 0, textH = 0;
                if (bodyText.Length > 0)
                {
                    ChatBubbleLayout prior = old;
                    if (prior != null && (string.IsNullOrEmpty(m.Id) || prior.CachedMsgId != m.Id ||
                        !prior.SameMetrics(maxBubW, vpW, fontPx, uiScale))) prior = null;
                    LayoutMarkdownBlocks(measureG, bodyText, maxTextW, lay.MdBlocks, out textW, out textH, prior);
                }

                int statusH = liveStatus.Length > 0 ? S(26) : 0;
                int statusW = liveStatus.Length > 0 ? Math.Min(maxTextW, (int)Math.Ceiling(measureG.MeasureString(liveStatus, fSmall).Width) + S(30)) : 0;
                int errActH = isErrMsg ? S(34) : 0;
                int errActW = isErrMsg ? S(186) : 0;

                // Inline team_handoff / team_admit interactive card inside chat bubble
                bool hasTeamCard = !isUser && !string.IsNullOrEmpty(teamKey);
                bool teamResolved = hasTeamCard && teamKey.EndsWith("|1", StringComparison.Ordinal);
                int teamCardH = hasTeamCard ? (teamResolved ? S(44) : S(76)) : 0;
                int teamCardNeedW = hasTeamCard ? Math.Min(maxTextW, S(280)) : 0;

                int artCount = Math.Max(m.ArtifactTitles.Count, m.ArtifactPaths.Count);
                int artChipH = S(32), artGap = S(6);
                int artTotalH = artCount > 0 ? (S(10) + artCount * artChipH + (artCount - 1) * artGap) : 0;
                int artNeedW = 0;
                for (int a = 0; a < artCount; a++)
                {
                    string titleA = a < m.ArtifactTitles.Count && !string.IsNullOrWhiteSpace(m.ArtifactTitles[a])
                        ? m.ArtifactTitles[a]
                        : (a < m.ArtifactPaths.Count ? Path.GetFileName(m.ArtifactPaths[a]) : I18n.T("交付文件", "Files"));
                    int cw = (int)Math.Ceiling(measureG.MeasureString(titleA + I18n.T("   打开", "   Open"), fSmall).Width) + S(42);
                    if (cw > artNeedW) artNeedW = Math.Min(maxTextW, cw);
                }

                int innerW = Math.Max(S(68), Math.Max(textW, Math.Max(statusW, Math.Max(errActW, Math.Max(teamCardNeedW, artNeedW)))));
                int bubW = innerW + bubPadX * 2;
                int bubH = bubPadY * 2
                    + textH
                    + (textH > 0 && statusH > 0 ? S(8) : 0) + statusH
                    + (errActH > 0 ? S(8) + errActH : 0)
                    + (teamCardH > 0 ? S(10) + teamCardH : 0)
                    + artTotalH;

                int bubX = isUser
                    ? (vpW - padX - S(10) - bubW)
                    : (padX + avSz + avGap);

                lay.BubbleRect = new Rectangle(bubX, bubTopY, bubW, bubH);
                int curY = bubTopY + bubPadY;
                if (textH > 0)
                {
                    lay.TextRect = new Rectangle(bubX + bubPadX, curY, innerW, textH);
                    // Register clickable Markdown link hit rectangles relative to rChatStreamViewport
                    for (int bi = 0; bi < lay.MdBlocks.Count; bi++)
                    {
                        MdBlockLayout blk = lay.MdBlocks[bi];
                        if (blk.Runs == null) continue;
                        for (int ri = 0; ri < blk.Runs.Count; ri++)
                        {
                            MdWrappedRun run = blk.Runs[ri];
                            if (run.Kind == MdSpanKind.Link && IsSafeHttpUrl(run.Url))
                            {
                                lay.LinkHits.Add(new MdLinkHit
                                {
                                    Rect = new Rectangle(
                                        lay.TextRect.Left + blk.PrefixColW + (int)Math.Floor(run.X),
                                        lay.TextRect.Top + blk.Top + (int)Math.Floor(run.Y),
                                        Math.Max(S(16), (int)Math.Ceiling(run.W)),
                                        Math.Max(S(18), (int)Math.Ceiling(run.H))),
                                    Url = run.Url
                                });
                            }
                        }
                    }
                    curY += textH;
                }
                if (statusH > 0)
                {
                    if (textH > 0) curY += S(8);
                    lay.StatusRect = new Rectangle(bubX + bubPadX, curY, innerW, statusH);
                    curY += statusH;
                }
                if (errActH > 0)
                {
                    curY += S(8);
                    int retryW = S(72), chkW = S(96), bH = S(28);
                    lay.ErrorRetryRect = new Rectangle(bubX + bubPadX, curY + S(2), retryW, bH);
                    lay.ErrorCheckModelRect = new Rectangle(lay.ErrorRetryRect.Right + S(8), curY + S(2), chkW, bH);
                    curY += errActH;
                }
                if (hasTeamCard)
                {
                    curY += S(10);
                    lay.TeamCardRect = new Rectangle(bubX + bubPadX, curY, innerW, teamCardH);
                    bool isHandoff = (m.TeamPartType == "team_handoff");
                    string peer = string.IsNullOrWhiteSpace(m.TeamPeerName) ? I18n.T("好友桌宠", "Friend") : m.TeamPeerName;
                    lay.TeamCardBadge = isHandoff ? I18n.T("跨机递活", "Request") : I18n.T("入队申请", "Join request");
                    lay.TeamCardTitle = isHandoff ? (I18n.T("来自「", "From ") + peer + I18n.T("」的协作递活", " · Work request")) : (I18n.T("「", "") + peer + I18n.T("」申请加入局域网团队", " wants to join your team"));
                    lay.TeamCardSub = teamResolved ? I18n.T("已处理 ✓", "Handled ✓") : (!string.IsNullOrWhiteSpace(m.TeamPartRisk) ? (I18n.T("提醒：", "Reminder · ") + m.TeamPartRisk) : I18n.T("点一下即可立刻回复对方桌宠", "Click to reply to the other pet."));
                    if (!teamResolved)
                    {
                        int btnY = lay.TeamCardRect.Bottom - S(34);
                        int accW = S(88), decW = S(68), btnH = S(26);
                        lay.TeamAcceptRect = new Rectangle(lay.TeamCardRect.Left + S(12), btnY, accW, btnH);
                        lay.TeamDeclineRect = new Rectangle(lay.TeamAcceptRect.Right + S(8), btnY, decW, btnH);
                    }
                    curY += teamCardH;
                }
                if (artCount > 0)
                {
                    curY += S(10);
                    for (int a = 0; a < artCount; a++)
                    {
                        string titleA = a < m.ArtifactTitles.Count && !string.IsNullOrWhiteSpace(m.ArtifactTitles[a])
                            ? m.ArtifactTitles[a]
                            : (a < m.ArtifactPaths.Count ? Path.GetFileName(m.ArtifactPaths[a]) : I18n.T("交付文件", "Files"));
                        string targetA = a < m.ArtifactPaths.Count ? m.ArtifactPaths[a] : "";
                        lay.ArtifactRects.Add(new Rectangle(bubX + bubPadX, curY, innerW, artChipH));
                        lay.ArtifactLabels.Add(titleA);
                        lay.ArtifactTargets.Add(targetA);
                        curY += artChipH + artGap;
                    }
                }

                int metaY = lay.BubbleRect.Bottom + S(6);
                string shortTime = old != null && old.CachedCreatedAt == (m.CreatedAt ?? "")
                    ? old.ShortTime : FormatShortMessageTime(m.CreatedAt);
                lay.ShortTime = shortTime;
                lay.DateKey = dateKey;
                int timeW = string.IsNullOrEmpty(shortTime)
                    ? 0
                    : (int)Math.Ceiling(measureG.MeasureString(shortTime, fMicro).Width) + S(8);
                bool canCopy = GetCopyableMessageText(m).Length > 0;
                int copyW = S(66);
                int speakW = S(48);

                if (isUser)
                {
                    if (timeW > 0)
                        lay.TimeRect = new Rectangle(lay.BubbleRect.Right - S(4) - timeW, metaY, timeW, S(20));
                    if (canCopy)
                    {
                        int copyRight = timeW > 0 ? (lay.TimeRect.Left - S(8)) : (lay.BubbleRect.Right - S(2));
                        lay.CopyBtnRect = new Rectangle(copyRight - copyW, metaY - S(1), copyW, S(22));
                    }
                }
                else
                {
                    lay.TimeRect = new Rectangle(lay.BubbleRect.Left + S(4), metaY, timeW, S(20));
                    int nextX = lay.TimeRect.Right + (timeW > 0 ? S(8) : 0);
                    if (!string.IsNullOrWhiteSpace(m.Text))
                    {
                        lay.SpeakBtnRect = new Rectangle(nextX, metaY - S(1), speakW, S(22));
                        nextX = lay.SpeakBtnRect.Right + S(6);
                    }
                    if (canCopy)
                        lay.CopyBtnRect = new Rectangle(nextX, metaY - S(1), copyW, S(22));
                }

                lay.Height = (metaY + S(22)) - y;
                lay.CachedMsgId = m.Id ?? "";
                lay.CachedRole = m.Role ?? "";
                lay.CachedText = m.Text ?? "";
                lay.CachedStatus = m.Status ?? "";
                lay.CachedHasWarning = m.HasWarning;
                lay.CachedActiveToolTitle = m.ActiveToolTitle ?? "";
                lay.CachedErrorText = m.ErrorText ?? "";
                lay.CachedCreatedAt = m.CreatedAt ?? "";
                lay.CachedDateDivider = dividerForThis;
                lay.CachedTeamKey = teamKey;
                lay.CachedArtifactCount = artCount;
                lay.CachedArtifactsKey = artKey;
                lay.CachedMaxW = maxBubW;
                lay.CachedViewportW = vpW;
                lay.CachedFontPx = fontPx;
                lay.CachedUiScale = uiScale;

                chatLayouts.Add(lay);
                y += lay.Height + S(16);
            }

            prevChatLayouts.Clear();
            chatScroll.SetMetrics(rChatStreamViewport.Height, y + S(10), rChatScrollTrack);
        }

        bool latestOnToolbar;

        bool ShouldShowScrollToBottomPill()
        {
            return activeTab == 0 && chatScroll.CanScroll && (chatScroll.MaxOffset - chatScroll.Offset) > S(150);
        }

        void PaintChatStream(Graphics g, LeaderBotView lb, PetSpec leaderSpec, Rectangle streamClip, bool paintScrollTrack)
        {
            GraphicsState saved = g.Save();
            g.SetClip(rChatStreamViewport, CombineMode.Intersect);

            List<AssistantMessageView> msgs = GetCurrentChatMessages();
            if (msgs == null || msgs.Count == 0)
            {
                PaintChatEmptyState(g, lb, leaderSpec);
                g.Restore(saved);
                return;
            }

            int baseX = rChatStreamViewport.Left;
            int scrollOff = chatScroll.OffsetPx;
            int baseY = rChatStreamViewport.Top - scrollOff;
            int vpH = rChatStreamViewport.Height;
            int cullPad = S(16);
            int padX = S(22), avSz = S(36);
            long nowUtcTicks = DateTime.UtcNow.Ticks;

            Color userFill = GetUserBubbleFill();
            Color userBorder = UiPaint.Blend(userFill, pal.Hairline, 0.58f);

            for (int i = 0; i < chatLayouts.Count; i++)
            {
                ChatBubbleLayout lay = chatLayouts[i];
                if (lay.Top + lay.Height < scrollOff - cullPad)
                    continue;
                if (lay.Top > scrollOff + vpH + cullPad)
                    break;

                int topScreen = baseY + lay.Top;
                if (!streamClip.IsEmpty)
                {
                    if (topScreen + lay.Height + S(4) < streamClip.Top) continue;
                    if (topScreen - S(4) > streamClip.Bottom) break;
                }

                // Optional Date Divider Pill (今天 / 昨天 / MM月dd日)
                if (!lay.DateDividerRect.IsEmpty && !string.IsNullOrEmpty(lay.DateDividerText))
                {
                    Rectangle dr = new Rectangle(baseX + lay.DateDividerRect.X, baseY + lay.DateDividerRect.Y, lay.DateDividerRect.Width, lay.DateDividerRect.Height);
                    int lineY = dr.Top + dr.Height / 2;
                    UiPaint.DrawInsetDivider(g, rChatStreamViewport.Left + S(32), dr.Left - S(12), lineY, pal.Hairline);
                    UiPaint.DrawInsetDivider(g, dr.Right + S(12), rChatStreamViewport.Right - S(32), lineY, pal.Hairline);
                    using (GraphicsPath dp = UiPaint.MakeRoundRect(dr, dr.Height * 0.5f))
                    using (SolidBrush db = new SolidBrush(pal.SurfaceWell))
                        g.FillPath(db, dp);
                    using (SolidBrush dtb = new SolidBrush(pal.Muted))
                        g.DrawString(lay.DateDividerText, fMicro, dtb, dr, sfCenter);
                }

                AssistantMessageView m = lay.Msg;
                bool isUser = string.Equals(m.Role, "user", StringComparison.OrdinalIgnoreCase);
                bool isSelectingThis = (chatSelectBox.Visible && !string.IsNullOrEmpty(chatSelectMsgId) && string.Equals(chatSelectMsgId, m.Id, StringComparison.Ordinal));

                Rectangle bubR = new Rectangle(baseX + lay.BubbleRect.X, baseY + lay.BubbleRect.Y, lay.BubbleRect.Width, lay.BubbleRect.Height);

                if (!isUser)
                {
                    DrawPetAvatar(g, leaderSpec, baseX + padX, bubR.Top + S(2), avSz);
                    UiPaint.FillSoftSurface(g, bubR, S(14), pal.Surface, pal.Hairline, pal.Accent, isSelectingThis, false);
                }
                else
                {
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(bubR, S(14)))
                    {
                        using (SolidBrush sh = new SolidBrush(Color.FromArgb(14, pal.ShadowInk)))
                        using (GraphicsPath shp = UiPaint.MakeRoundRect(new RectangleF(bubR.X, bubR.Y + 1.5f, bubR.Width, bubR.Height), S(14)))
                            g.FillPath(sh, shp);
                        using (SolidBrush fb = new SolidBrush(userFill))
                            g.FillPath(fb, gp);
                        using (Pen bp = new Pen(isSelectingThis ? pal.Accent : userBorder, isSelectingThis ? Math.Max(1.3f, 1.4f * uiScale) : 0.95f))
                            g.DrawPath(bp, gp);
                    }
                }

                // Message text (cached lightweight Markdown blocks!)
                if (!lay.TextRect.IsEmpty && lay.MdBlocks.Count > 0)
                {
                    Rectangle tr = new Rectangle(baseX + lay.TextRect.X, baseY + lay.TextRect.Y, lay.TextRect.Width, lay.TextRect.Height);
                    DrawMarkdownBlocks(g, lay.MdBlocks, tr);
                }

                // Live thinking / tool / error status strip
                if (!lay.StatusRect.IsEmpty)
                {
                    Rectangle sr = new Rectangle(baseX + lay.StatusRect.X, baseY + lay.StatusRect.Y, lay.StatusRect.Width, lay.StatusRect.Height);
                    bool isErr = (m.Status == "error");
                    Color stCol = isErr ? pal.Danger : pal.Accent;
                    using (GraphicsPath sp = UiPaint.MakeRoundRect(sr, S(8)))
                    using (SolidBrush sbg = new SolidBrush(isErr ? Color.FromArgb(20, pal.Danger) : pal.AccentSoft))
                        g.FillPath(sbg, sp);

                    int dots = 1 + ((int)(clock.Elapsed.TotalSeconds * 2.4) % 3);
                    string dotStr = isErr ? "" : new string('.', dots);
                    string stText = MessageStatusLabel(m, dotStr);
                    float dsz = S(6);
                    using (SolidBrush db = new SolidBrush(stCol))
                        g.FillEllipse(db, sr.Left + S(9), sr.Top + (sr.Height - dsz) * 0.5f, dsz, dsz);
                    using (SolidBrush st = new SolidBrush(stCol))
                        g.DrawString(stText, fMicro, st, new RectangleF(sr.Left + S(20), sr.Top, sr.Width - S(26), sr.Height), sfLeft);
                }

                // Inline Retry / Check Model pills on error bubbles
                if (!lay.ErrorRetryRect.IsEmpty)
                {
                    Rectangle rr = new Rectangle(baseX + lay.ErrorRetryRect.X, baseY + lay.ErrorRetryRect.Y, lay.ErrorRetryRect.Width, lay.ErrorRetryRect.Height);
                    Rectangle cmr = new Rectangle(baseX + lay.ErrorCheckModelRect.X, baseY + lay.ErrorCheckModelRect.Y, lay.ErrorCheckModelRect.Width, lay.ErrorCheckModelRect.Height);
                    DrawPrimaryBtn(g, rr, I18n.T("重试", "Retry"), hoveredId == 30000 + i * 2, pressedId == 30000 + i * 2, true);
                    DrawCeramicBtn(g, cmr, I18n.T("检查模型", "Models"), false, hoveredId == 30000 + i * 2 + 1, pressedId == 30000 + i * 2 + 1, true);
                }

                // Inline team_handoff / team_admit interactive card
                if (!lay.TeamCardRect.IsEmpty)
                {
                    Rectangle tc = new Rectangle(baseX + lay.TeamCardRect.X, baseY + lay.TeamCardRect.Y, lay.TeamCardRect.Width, lay.TeamCardRect.Height);
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(tc, S(10)))
                    {
                        using (SolidBrush bg = new SolidBrush(Color.FromArgb(254, 248, 241))) g.FillPath(bg, gp);
                        using (Pen bp = new Pen(Color.FromArgb(228, 198, 168), 1.0f)) g.DrawPath(bp, gp);
                    }
                    int bW = S(60);
                    Rectangle bPill = new Rectangle(tc.Left + S(12), tc.Top + S(10), bW, S(19));
                    using (GraphicsPath bp = UiPaint.MakeRoundRect(bPill, S(9)))
                    using (SolidBrush bb = new SolidBrush(Color.FromArgb(28, pal.Accent))) g.FillPath(bb, bp);
                    using (SolidBrush bt = new SolidBrush(pal.Accent)) g.DrawString(lay.TeamCardBadge, fMicro, bt, bPill, sfCenter);

                    using (SolidBrush tt = new SolidBrush(pal.Text))
                        g.DrawString(lay.TeamCardTitle, fSmall, tt, new RectangleF(bPill.Right + S(8), tc.Top + S(8), Math.Max(S(40), tc.Right - bPill.Right - S(16)), S(22)), sfLeft);

                    if (!lay.TeamAcceptRect.IsEmpty)
                    {
                        Rectangle ar = new Rectangle(baseX + lay.TeamAcceptRect.X, baseY + lay.TeamAcceptRect.Y, lay.TeamAcceptRect.Width, lay.TeamAcceptRect.Height);
                        Rectangle dr2 = new Rectangle(baseX + lay.TeamDeclineRect.X, baseY + lay.TeamDeclineRect.Y, lay.TeamDeclineRect.Width, lay.TeamDeclineRect.Height);
                        string accLbl = (m.TeamPartType == "team_handoff") ? I18n.T("接下这单", "Accept") : I18n.T("允许入队", "Allow");
                        DrawPrimaryBtn(g, ar, accLbl, hoveredId == 35000 + i * 2, pressedId == 35000 + i * 2, true);
                        DrawCeramicBtn(g, dr2, I18n.T("婉拒", "Decline"), false, hoveredId == 35000 + i * 2 + 1, pressedId == 35000 + i * 2 + 1, true);
                    }
                    else if (!string.IsNullOrEmpty(lay.TeamCardSub))
                    {
                        using (SolidBrush st = new SolidBrush(pal.Success))
                            g.DrawString(lay.TeamCardSub, fMicro, st, new RectangleF(tc.Right - S(80), tc.Top + S(10), S(70), S(20)), sfRight);
                    }
                }

                // Clickable delivered artifact / attachment chips
                for (int a = 0; a < lay.ArtifactRects.Count; a++)
                {
                    Rectangle ar = new Rectangle(baseX + lay.ArtifactRects[a].X, baseY + lay.ArtifactRects[a].Y, lay.ArtifactRects[a].Width, lay.ArtifactRects[a].Height);
                    bool aHov = (hoveredId == 20000 + i * 16 + a);
                    Color chipBg = isUser ? Color.FromArgb(145, pal.Surface) : (aHov ? pal.AccentSoft : pal.SurfaceLift);
                    using (GraphicsPath ap = UiPaint.MakeRoundRect(ar, S(8)))
                    {
                        using (SolidBrush ab = new SolidBrush(chipBg)) g.FillPath(ab, ap);
                        using (Pen apen = new Pen(aHov ? pal.Accent : pal.Hairline, 0.95f)) g.DrawPath(apen, ap);
                    }
                    int ix = ar.Left + S(9), iy = ar.Top + (ar.Height - S(14)) / 2;
                    using (Pen dp = new Pen(aHov ? pal.Accent : pal.SubText, 1.25f))
                    {
                        g.DrawRectangle(dp, ix, iy, S(11), S(14));
                        g.DrawLine(dp, ix + S(3), iy + S(5), ix + S(8), iy + S(5));
                        g.DrawLine(dp, ix + S(3), iy + S(9), ix + S(8), iy + S(9));
                    }
                    using (SolidBrush lb2 = new SolidBrush(pal.Text))
                        g.DrawString(lay.ArtifactLabels[a], fSmall, lb2, new RectangleF(ix + S(17), ar.Top, Math.Max(S(40), ar.Width - S(88)), ar.Height), sfLeft);
                    using (SolidBrush ob = new SolidBrush(aHov ? pal.Accent : pal.SubText))
                        g.DrawString(I18n.T("打开 ↗", "Open ↗"), fMicro, ob, new RectangleF(ar.Right - S(66), ar.Top, S(58), ar.Height), sfRight);
                }

                // Quiet timestamp + crisp 朗读 & 复制 pills
                string dispTime = lay.ShortTime;
                if (!lay.TimeRect.IsEmpty && !string.IsNullOrEmpty(dispTime))
                {
                    Rectangle tr = new Rectangle(baseX + lay.TimeRect.X, baseY + lay.TimeRect.Y, lay.TimeRect.Width, lay.TimeRect.Height);
                    using (SolidBrush mb = new SolidBrush(pal.Muted))
                        g.DrawString(dispTime, fMicro, mb, tr, isUser ? sfRight : sfLeft);
                }
                if (!isUser && !lay.SpeakBtnRect.IsEmpty)
                {
                    Rectangle sr = new Rectangle(baseX + lay.SpeakBtnRect.X, baseY + lay.SpeakBtnRect.Y, lay.SpeakBtnRect.Width, lay.SpeakBtnRect.Height);
                    bool sHov = (hoveredId == 15000 + i);
                    bool isSpeakingThis = (!string.IsNullOrEmpty(speakingMsgId) && speakingMsgId == m.Id);
                    using (GraphicsPath sp = UiPaint.MakeRoundRect(sr, S(9)))
                    {
                        Color pillBg = isSpeakingThis ? pal.AccentSoft : (sHov ? Color.FromArgb(22, pal.Text) : Color.FromArgb(170, pal.Surface));
                        Color pillBd = isSpeakingThis ? Color.FromArgb(135, pal.Accent) : Color.FromArgb(sHov ? 145 : 95, pal.Hairline);
                        using (SolidBrush sbg = new SolidBrush(pillBg)) g.FillPath(sbg, sp);
                        using (Pen sbd = new Pen(pillBd, 0.85f)) g.DrawPath(sbd, sp);
                    }
                    using (SolidBrush stb = new SolidBrush(isSpeakingThis ? pal.Accent : (sHov ? pal.Text : pal.SubText)))
                        g.DrawString(isSpeakingThis ? I18n.T("停读", "Stop") : I18n.T("朗读", "Listen"), fMicro, stb, sr, sfCenter);
                }
                if (!lay.CopyBtnRect.IsEmpty)
                {
                    Rectangle cr = new Rectangle(baseX + lay.CopyBtnRect.X, baseY + lay.CopyBtnRect.Y, lay.CopyBtnRect.Width, lay.CopyBtnRect.Height);
                    bool cHov = (hoveredId == 17000 + i);
                    bool isCopiedThis = (!string.IsNullOrEmpty(copiedMsgId) && string.Equals(copiedMsgId, m.Id, StringComparison.Ordinal) && nowUtcTicks < copiedUntilTicks);
                    Rectangle drawCopyR = cr;
                    if (isCopiedThis)
                    {
                        int expW = Math.Max(cr.Width, S(70));
                        drawCopyR = isUser
                            ? new Rectangle(cr.Right - expW, cr.Top, expW, cr.Height)
                            : new Rectangle(cr.Left, cr.Top, expW, cr.Height);
                    }
                    using (GraphicsPath cp = UiPaint.MakeRoundRect(drawCopyR, S(9)))
                    {
                        Color cBg = isCopiedThis ? Color.FromArgb(28, pal.Success) : (cHov ? pal.AccentSoft : Color.FromArgb(175, pal.Surface));
                        Color cBd = isCopiedThis ? Color.FromArgb(145, pal.Success) : (cHov ? Color.FromArgb(135, pal.Accent) : Color.FromArgb(100, pal.Hairline));
                        using (SolidBrush cbr = new SolidBrush(cBg)) g.FillPath(cbr, cp);
                        using (Pen cpen = new Pen(cBd, 0.85f)) g.DrawPath(cpen, cp);
                    }
                    if (isCopiedThis)
                    {
                        using (SolidBrush ctb = new SolidBrush(pal.Success))
                            g.DrawString(I18n.T("已复制 ✓", "Copied ✓"), fMicro, ctb, drawCopyR, sfCenter);
                    }
                    else
                    {
                        Color ink = cHov ? pal.Accent : pal.SubText;
                        float icoSz = S(9);
                        DrawCopyMicroIcon(g, drawCopyR.Left + S(8), drawCopyR.Top + (drawCopyR.Height - icoSz) * 0.5f, icoSz, ink);
                        using (SolidBrush ctb = new SolidBrush(ink))
                            g.DrawString(I18n.T("复制", "Copy"), fMicro, ctb, new RectangleF(drawCopyR.Left + S(19), drawCopyR.Top, drawCopyR.Width - S(23), drawCopyR.Height), sfCenter);
                    }
                }
            }

            g.Restore(saved);
            if (paintScrollTrack)
                chatScroll.Paint(g, rChatScrollTrack, pal, uiScale);
        }

        void DecideInlineTeamPart(AssistantMessageView msg, bool accept)
        {
            if (msg == null || string.IsNullOrEmpty(msg.TeamPartType)) return;
            bool isHandoff = (msg.TeamPartType == "team_handoff");
            string id = isHandoff ? (msg.TeamHandoffId ?? msg.TeamPartId ?? "") : (msg.TeamMemberId ?? msg.TeamPartId ?? "");
            if (string.IsNullOrEmpty(id)) return;
            string partKey = msg.TeamPartType + ":" + id;

            if (hiveEngine == null || !hiveEngine.IsReady)
            {
                resolvedTeamPartIds.Add(partKey);
                chatLayoutDirty = true;
                SetComposerHint(accept ? I18n.T("已在预览中同意该请求 ✓", "Accepted in preview ✓") : I18n.T("已在预览中婉拒该请求", "Declined in preview"), false);
                if (RequestClearPeerAlert != null) RequestClearPeerAlert(partKey);
                Invalidate();
                return;
            }

            if (isHandoff)
            {
                hiveEngine.DecideTeamHandoffAsync(id, accept, accept ? "" : I18n.T("暂不接单", "Not available"), delegate(bool ok, string err, TeamStateDto ts)
                {
                    RunOnUi(delegate
                    {
                        if (ok)
                        {
                            resolvedTeamPartIds.Add(partKey);
                            if (ts != null) a2aTeam = ts;
                            if (RequestClearPeerAlert != null) RequestClearPeerAlert(partKey);
                            SetComposerHint(accept ? I18n.T("已接下好友宠的递活 ✓", "Request accepted ✓") : I18n.T("已婉拒该递活", "Request declined."), false);
                            chatLayoutDirty = true;
                            a2aLayoutDirty = true;
                            Invalidate();
                        }
                        else
                        {
                            SetComposerHint(I18n.T("处理递活未成功：", "Request failed · ") + (err ?? I18n.T("请重试", "Try again.")), true);
                        }
                    });
                });
            }
            else
            {
                hiveEngine.AdmitTeamMemberAsync(id, accept, delegate(bool ok, string err, TeamStateDto ts)
                {
                    RunOnUi(delegate
                    {
                        if (ok)
                        {
                            resolvedTeamPartIds.Add(partKey);
                            if (ts != null) a2aTeam = ts;
                            if (RequestClearPeerAlert != null) RequestClearPeerAlert(partKey);
                            SetComposerHint(accept ? I18n.T("已允许好友加入团队 ✓", "Added to the team ✓") : I18n.T("已婉拒入队申请", "Join request declined."), false);
                            chatLayoutDirty = true;
                            a2aLayoutDirty = true;
                            Invalidate();
                        }
                        else
                        {
                            SetComposerHint(I18n.T("审批入队未成功：", "Approval failed · ") + (err ?? I18n.T("请重试", "Try again.")), true);
                        }
                    });
                });
            }
        }

        void RetryErrorBubble(int layoutIdx)
        {
            List<AssistantMessageView> msgs = GetCurrentChatMessages();
            if (msgs == null || layoutIdx < 0 || layoutIdx >= chatLayouts.Count) return;
            AssistantMessageView errMsg = chatLayouts[layoutIdx].Msg;
            if (errMsg == null) return;
            string retryText = "";
            for (int i = layoutIdx - 1; i >= 0; i--)
            {
                AssistantMessageView prev = chatLayouts[i].Msg;
                if (prev != null && string.Equals(prev.Role, "user", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(prev.Text))
                {
                    retryText = prev.Text.Trim();
                    break;
                }
            }
            if (string.IsNullOrEmpty(retryText))
            {
                SetComposerHint(I18n.T("未找到可重试的上一条提问", "No recent question to retry."), true);
                return;
            }
            if (CaptureDraft() != null)
            {
                SetComposerHint(I18n.T("输入框已有草稿，未重新发送", "Draft present. Nothing was resent."), true);
                return;
            }
            chatInput.Text = retryText;
            SyncChatInputScrollBars();
            SendCurrentChatMessage();
        }

        void PaintComposerCard(Graphics g, LeaderBotView lb, bool snapshotMode)
        {
            UpdateChatInputPlaceholder();
            bool inputFocused = chatInput.Focused;
            bool wellHover = (hoveredId == 1025);
            UiPaint.FillSoftSurface(g, rComposerCard, S(17), pal.Surface, pal.Hairline, PageInk, false, false);
            if (inputFocused || wellHover)
            {
                using (GraphicsPath border = UiPaint.MakeRoundRect(rComposerCard, S(17)))
                using (Pen pen = new Pen(Color.FromArgb(inputFocused ? 177 : 84, PageInk), Math.Max(1f, uiScale * 1.25f)))
                    g.DrawPath(pen, border);
            }

            // Optional pending attachment chip strip
            rAttachmentChips.Clear();
            rAttachmentChipDel.Clear();
            rManageAttachments = Rectangle.Empty;
            if (AttachmentCount > 0)
            {
                int chipX = rComposerCard.Left + S(14);
                int chipY = rComposerCard.Top + S(10);
                int chipH = S(24);
                rManageAttachments = new Rectangle(rComposerCard.Right - S(122), chipY - S(2), S(108), chipH + S(4));
                DrawCeramicBtn(g, rManageAttachments, AttachmentCount + I18n.T(" 项 · 管理", AttachmentCount == 1 ? " item · Manage" : " items · Manage"),
                    false, hoveredId == ManageAttachmentsHit, pressedId == ManageAttachmentsHit, true);
                int maxRight = rManageAttachments.Left - S(6);
                for (int i = 0; i < AttachmentCount; i++)
                {
                    string path = AttachmentPath(i);
                    string fname = path == null ? I18n.T("查看图片  ", "View image  ") + pendingPicture.ImageSize.Width + "×" + pendingPicture.ImageSize.Height : Path.GetFileName(path);
                    if (string.IsNullOrEmpty(fname)) fname = path;
                    if (fname.Length > 18) fname = fname.Substring(0, 15) + "…";
                    int cw = Math.Min(S(172), (int)Math.Ceiling(g.MeasureString(fname, fMicro).Width) + S(32));
                    if (chipX + cw > maxRight)
                    {
                        if (maxRight - chipX < S(84)) break;
                        cw = maxRight - chipX;
                    }

                    Rectangle cr = new Rectangle(chipX, chipY, cw, chipH);
                    Rectangle delR = new Rectangle(cr.Right - S(24), cr.Top, S(24), chipH);
                    rAttachmentChips.Add(cr);
                    rAttachmentChipDel.Add(delR);

                    using (GraphicsPath gp = UiPaint.MakeRoundRect(cr, S(8)))
                    {
                        using (SolidBrush bg = new SolidBrush(pal.SurfaceLift)) g.FillPath(bg, gp);
                        using (Pen bp = new Pen(pal.Hairline, 0.9f)) g.DrawPath(bp, gp);
                    }
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString(fname, fMicro, tb, new RectangleF(cr.Left + S(8), cr.Top, cr.Width - S(26), cr.Height), sfLeft);
                    using (SolidBrush xb = new SolidBrush(hoveredId == 1060 + i ? pal.Danger : pal.Muted))
                        g.DrawString("×", fSmall, xb, delR, sfCenter);

                    chipX += cw + S(6);
                }
            }

            // In snapshot mode, CueTextBox is not painted by WinForms, so render its live text or crisp placeholder directly!
            if (snapshotMode)
            {
                string ph = chatInput.PlaceholderText;
                if (!string.IsNullOrEmpty(chatInput.Text))
                {
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString(chatInput.Text, fChatBody, tb, chatInput.Bounds, sfChatWrap);
                }
                else
                {
                    using (SolidBrush pb = new SolidBrush(pal.Muted))
                        g.DrawString(ph, fChatBody, pb, chatInput.Bounds, sfChatWrap);
                }
            }

            // Left toolbar keycaps: + 发文件, 语音
            DrawCeramicBtn(g, rComposerAttachBtn, I18n.T("+ 发文件", "+ Attach"), false, hoveredId == 1020, pressedId == 1020, true);
            string voiceLbl = studioVoiceListening ? I18n.T("正在听...", "Listening…") : I18n.T("语音", "Voice");
            DrawCeramicBtn(g, rComposerVoiceBtn, voiceLbl, studioVoiceListening, hoveredId == 1021, pressedId == 1021, true);

            // Optional quiet status hint
            string composerLabel = composerStatusHint;
            if (string.IsNullOrWhiteSpace(composerLabel))
                composerLabel = lb == null ? I18n.T("正在连接助理…", "Connecting…") : I18n.T("发给 ", "For ") + TruncateInline(lb.Name, 9) + I18n.T("   ·   Shift + Enter 换行", "   ·   Shift+Enter for a new line");
            {
                latestOnToolbar = ShouldShowScrollToBottomPill();
                if (latestOnToolbar)
                    DrawCeramicBtn(g, rChatScrollBottomBtn, I18n.T("↓ 最新消息", "↓ Latest"), true, hoveredId == 1026, pressedId == 1026, true);
                int hintEnd = latestOnToolbar ? rChatScrollBottomBtn.Left : rComposerSendBtn.Left;
                Rectangle hR = new Rectangle(rComposerVoiceBtn.Right + S(12), rComposerAttachBtn.Top, Math.Max(S(20), hintEnd - rComposerVoiceBtn.Right - S(24)), rComposerAttachBtn.Height);
                using (SolidBrush hb = new SolidBrush(composerStatusError ? pal.Danger : pal.SubText))
                    g.DrawString(composerLabel, fMicro, hb, hR, sfLeft);
            }

            // 停止操作始终使用警示色。
            bool busy = IsSelectedLeaderBusy();
            Color ctaFill = busy ? pal.Danger : Inks[0];
            Color ctaFg = Color.FromArgb(255, 253, 249);
            UiPaint.FillTactileButton(g, rComposerSendBtn, S(9), ctaFill, Color.Transparent, true, hoveredId == 1022, pressedId == 1022);
            using (SolidBrush sb = new SolidBrush(ctaFg))
                g.DrawString(busy ? I18n.T("停止", "Stop") : AttachmentCount == 0 ? submitLabel : I18n.T("发送", "Send"), fNav, sb, rComposerSendBtn, sfCenter);
        }

        // ==================== TAB 1 · 萌宠市场 (WIDE EDITORIAL GALLERY) ====================

        internal static string FriendlyMarketPitch(string rawPitch, string itemName)
        {
            string raw = (rawPitch ?? "").Trim();
            string name = (itemName ?? "").Trim();
            if (raw.Length == 0)
                return I18n.T("添加后可在「助手对话」中安排任务", "Find your new assistant in Chat.");

            if (raw.IndexOf("远程服务", StringComparison.Ordinal) >= 0 ||
                raw.IndexOf("事件源", StringComparison.Ordinal) >= 0 ||
                raw.IndexOf("拉事件免卡", StringComparison.Ordinal) >= 0)
                return I18n.T("定时帮你盯紧重要动态与提醒，有新消息自动整理汇总给你", "Track important updates and get automatic summaries.");

            if (raw.IndexOf("只读巡检", StringComparison.Ordinal) >= 0 ||
                raw.IndexOf("外发仍必卡", StringComparison.Ordinal) >= 0)
                return I18n.T("自动帮你巡查异常并列出清单，真正发消息或改动前一定会先问过你", "Checks for problems and asks before sending messages or making changes.");

            if (raw.IndexOf("探路→清单→开工", StringComparison.Ordinal) >= 0 ||
                raw.IndexOf("探路", StringComparison.Ordinal) >= 0)
                return I18n.T("先理清整体情况再列好步骤清单，一步步稳妥帮你落地交付", "Review the context, outline the steps and work through them.");

            string clean = raw;
            string[,] swaps =
            {
                { "拉事件免卡", "自动汇总新动态" },
                { "外发仍必卡", "发消息前会先请你确认" },
                { "只读巡检", "安全巡查不擅自改动" },
                { "分钟事件源", "按时关注最新动态" },
                { "事件源", "动态提醒" },
                { "远程服务", "线上服务" },
                { "只读", "安全查看" },
                { "Webhook", I18n.T("自动通知", "Notifications") },
                { "webhook", I18n.T("自动通知", "Notifications") },
                { "Cron", I18n.T("定时任务", "Schedules") },
                { "cron", I18n.T("定时任务", "Schedules") },
                { "API", I18n.T("线上接口", "Online API") },
                { "MCP", I18n.T("扩展工具", "Extra tools") },
                { "SSE", I18n.T("实时推送", "Live updates") },
                { "sse", I18n.T("实时推送", "Live updates") },
                { "RPC", I18n.T("协作通道", "Shared channel") },
                { "Token", I18n.T("额度", "Credits") },
                { "token", I18n.T("额度", "Credits") },
                { "CLI", I18n.T("命令行", "Command line") },
                { "JSON", I18n.T("数据表", "Table") },
                { "PR", I18n.T("改动审核", "Review changes") },
                { "CI/CD", I18n.T("自动检查", "Auto-check") },
                { "SLA", I18n.T("服务时效", "Response time") },
                { "SLO", I18n.T("稳定指标", "Reliability") }
            };
            for (int i = 0; i < swaps.GetLength(0); i++)
                clean = clean.Replace(swaps[i, 0], swaps[i, 1]);

            if (clean.Length < 8 && name.Length > 0)
                return I18n.T("专属「", "Add ") + name + I18n.T("」，领养后即可在桌面上帮你处理同类工作", " to help with similar tasks on your desktop.");
            return clean;
        }

        static int ClassifyMarketItem(OfficialMarketItem item)
        {
            if (item == null) return 1;
            string hay = ((item.OriginalName ?? "") + " " + (item.OriginalPitch ?? "") + " " + (item.ProfileId ?? "")).ToLowerInvariant();
            if (hay.Contains("财务") || hay.Contains("对账") || hay.Contains("账单") || hay.Contains("发票") || hay.Contains("流水") || hay.Contains("数据") || hay.Contains("表格") || hay.Contains("finance") || hay.Contains("reconcile"))
                return 3; // 财务数据
            if (hay.Contains("自媒体") || hay.Contains("小红书") || hay.Contains("抖音") || hay.Contains("爆款") || hay.Contains("爆文") || hay.Contains("选题") || hay.Contains("文案") || hay.Contains("种草") || hay.Contains("创作") || hay.Contains("content") || hay.Contains("publish") || hay.Contains("radar"))
                return 2; // 内容创作
            if (hay.Contains("巡检") || hay.Contains("研发") || hay.Contains("代码") || hay.Contains("运维") || hay.Contains("监控") || hay.Contains("日志") || hay.Contains("异常") || hay.Contains("ops") || hay.Contains("dev") || hay.Contains("remote") || hay.Contains("远程服务"))
                return 4; // 研发巡检
            return 1; // 办公效率
        }

        List<OfficialMarketItem> GetFilteredOfficialMarketItems()
        {
            List<OfficialMarketItem> result = new List<OfficialMarketItem>();
            string q = (tbMarketSearch.RealText ?? "").Trim();
            for (int i = 0; i < officialMarketItems.Count; i++)
            {
                OfficialMarketItem it = officialMarketItems[i];
                if (it == null) continue;
                if (marketCategoryFilter > 0 && ClassifyMarketItem(it) != marketCategoryFilter)
                    continue;
                if (q.Length > 0)
                {
                    string pitchFriendly = FriendlyMarketPitch(it.Pitch, it.Name);
                    bool match = (it.Name ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                              || pitchFriendly.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                              || (it.Pitch ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!match) continue;
                }
                result.Add(it);
            }
            return result;
        }

        LeaderBotView FindMarketLeader(string key, string displayName)
        {
            List<LeaderBotView> leaders = GetDisplayLeaders();
            string mapped;
            if (settings.MarketLeaders.TryGetValue(key, out mapped))
            {
                LeaderBotView known = leaders.Find(delegate(LeaderBotView b) { return b.Id == mapped; });
                if (known != null) return known;
            }
            if (key.StartsWith("pack:", StringComparison.Ordinal))
            {
                // 兼容旧版已加入的团队。班子成员显示名可能和市场标题完全不同。
                string seat = "engine-squad-" + key.Substring(5).Replace('_', '-') + "#0";
                LeaderBotView existing = leaders.Find(delegate(LeaderBotView b) { return b.SquadSeat == seat; });
                if (existing != null || hiveEngine != null) return existing;
            }
            if (string.IsNullOrWhiteSpace(displayName)) return null;
            return leaders.Find(delegate(LeaderBotView b) {
                return string.Equals(b.Name.Trim(), displayName.Trim(), StringComparison.OrdinalIgnoreCase);
            });
        }

        bool IsNameInRoster(string candidateName)
        {
            for (int i = 0; i < ExpertPacks.Length; i++)
                if (ExpertPacks[i].Name == candidateName)
                    return FindMarketLeader("pack:" + ExpertPacks[i].PackId, candidateName) != null;
            return FindMarketLeader("", candidateName) != null;
        }

        void PaintSurfaceScrollBar(Graphics g, Rectangle trackRect, TactileScrollState scroll, int restAlpha)
        {
            if (scroll == null || !scroll.CanScroll) return;
            scroll.SetMetrics(scroll.ViewportHeight, scroll.ContentHeight, trackRect);
            RectangleF thumb = scroll.ThumbRect;
            if (thumb.IsEmpty)
            {
                scroll.Paint(g, trackRect, pal, uiScale);
                return;
            }
            Color restCol = Color.FromArgb(restAlpha, UiPaint.Blend(pal.Muted, pal.SubText, 0.52f));
            Color actCol = scroll.IsDragging ? Color.FromArgb(228, pal.Text) : (scroll.IsHovered ? Color.FromArgb(196, pal.SubText) : restCol);
            if (scroll.IsHovered || scroll.IsDragging)
            {
                float gw = Math.Min(trackRect.Width, Math.Max(thumb.Width + 2f * uiScale, 7f * uiScale));
                float gx = thumb.X + (thumb.Width - gw) * 0.5f;
                RectangleF gr = new RectangleF(gx, trackRect.Top + 2f * uiScale, gw, Math.Max(6f, trackRect.Height - 4f * uiScale));
                using (GraphicsPath gp = UiPaint.MakeRoundRect(gr, gw * 0.5f))
                using (SolidBrush gb = new SolidBrush(Color.FromArgb(26, pal.ShadowInk)))
                    g.FillPath(gb, gp);
            }
            using (GraphicsPath tp = UiPaint.MakeRoundRect(thumb, thumb.Width * 0.5f))
            using (SolidBrush tb = new SolidBrush(actCol))
                g.FillPath(tb, tp);
        }

        void DrawInRosterBadge(Graphics g, int x, int y)
        {
            int bw = S(62), bh = S(20);
            Rectangle r = new Rectangle(x, y, bw, bh);
            using (GraphicsPath gp = UiPaint.MakeRoundRect(r, S(10)))
            {
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(28, pal.Success))) g.FillPath(bg, gp);
                using (Pen bp = new Pen(Color.FromArgb(120, pal.Success), 0.9f)) g.DrawPath(bp, gp);
            }
            using (SolidBrush tb = new SolidBrush(pal.Success))
                g.DrawString(I18n.T("已添加", "Added"), fMicro, tb, r, sfCenter);
        }

        void PaintMarketWorkspace(Graphics g, int lang, Rectangle clip)
        {
            // 滚动下方的列表时，跳过顶部四张团队卡和搜索栏。
            if (!rMarketOfficialCard.Contains(clip))
                PaintMarketHeader(g, lang);
            PaintMarketList(g);
        }

        void PaintMarketHeader(Graphics g, int lang)
        {
            int padX = S(28);
            int x = rSidebar.Right + padX;
            DrawPageMark(g, x);
            int hdrW = rMarketImportEggBtn.Left - x - S(76);

            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(I18n.T("萌宠市场", "Pet market"), fPageTitle, tb, new RectangleF(x + S(60), S(16), hdrW, S(32)), sfLeft);
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(I18n.T("按任务选择助手，添加后即可对话。", "Choose an assistant to start chatting."),
                    fSmall, sb, new RectangleF(x + S(60), S(50), hdrW, S(22)), sfLeft);

            DrawCeramicDropdownBtn(g, rMarketImportEggBtn, I18n.T("导入萌宠蛋 / 守则", "Import egg or rules"), hoveredId == 2001, pressedId == 2001);
            DrawCeramicBtn(g, rMarketRefreshBtn, officialMarketLoading ? I18n.T("刷新中", "Loading") : I18n.T("刷新", "Refresh"), false, hoveredId == 2002, pressedId == 2002, true);

            // Section 1: 四大专家班子 (Airy 2x2 Grid)
            using (SolidBrush lb = new SolidBrush(pal.SubText))
                g.DrawString(I18n.T("常用专家团队", "Specialist teams"), fNav, lb, new RectangleF(x + S(2), S(84), S(320), S(22)), sfLeft);

            for (int i = 0; i < ExpertPacks.Length; i++)
            {
                ExpertPackDef pack = ExpertPacks[i];
                Rectangle r = rPackCards[i];
                UiPaint.FillSoftSurface(g, r, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);

                int avSz = S(r.Width < S(372) ? 48 : 60), avX = r.Left + S(14), avY = r.Top + (r.Height - avSz) / 2;
                DrawPetAvatar(g, petLibrary.FindById(pack.PetId), avX, avY, avSz);

                int tx = avX + avSz + S(12), tw = r.Right - tx - S(12);
                bool inRoster = IsNameInRoster(pack.Name);
                int nameReserve = inRoster ? S(68) : 0;
                using (SolidBrush nb = new SolidBrush(pal.Text))
                    g.DrawString(pack.Name, fSectionTitle, nb, new RectangleF(tx, r.Top + S(15), Math.Max(S(60), tw - nameReserve), S(24)), sfLeft);
                if (inRoster)
                    DrawInRosterBadge(g, r.Right - S(16) - S(62), r.Top + S(15));
                using (SolidBrush db = new SolidBrush(pal.SubText))
                    g.DrawString(pack.Desc, fSmall, db, new RectangleF(tx, r.Top + S(44), tw, rPackListenBtns[i].Top - r.Top - S(44)), sfWrap);

                DrawCeramicBtn(g, rPackListenBtns[i], I18n.T("试听", "Listen"), false, hoveredId == 2100 + i, pressedId == 2100 + i, true);
                DrawPrimaryBtn(g, rPackLaunchBtns[i], inRoster ? I18n.T("去对话", "Chat") : I18n.T("添加团队", "Add team"), hoveredId == 2200 + i, pressedId == 2200 + i, true);
            }

            // Section 2: Search + Category Filter Pills + Official Assistants
            List<OfficialMarketItem> filtered = GetFilteredOfficialMarketItems();
            int sec2Y = tbMarketSearch.Top + S(5);
            string sec2Title = officialMarketItems.Count > 0
                ? string.Format(I18n.T("官方精选助手（显示 {0} / {1} 位）", "Featured assistants ({0} of {1})"), filtered.Count, officialMarketItems.Count)
                : I18n.T("官方精选助手", "Featured assistants");
            using (SolidBrush lb = new SolidBrush(pal.SubText))
                g.DrawString(sec2Title, fNav, lb, new RectangleF(x + S(2), sec2Y, S(340), S(22)), sfLeft);

        }

        void PaintMarketList(Graphics g)
        {
            List<OfficialMarketItem> filtered = GetFilteredOfficialMarketItems();
            UiPaint.FillSoftSurface(g, rMarketOfficialCard, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);

            if (filtered.Count == 0)
            {
                string msg = officialMarketItems.Count > 0
                    ? I18n.T("没有找到符合条件的助手，换个关键词或点「全部」看看吧", "No matches. Try another term or select All.")
                    : (!string.IsNullOrEmpty(officialMarketStatus)
                        ? officialMarketStatus
                        : I18n.T("后台助理就绪后会展示官方精选助手，也可点右上角「导入萌宠蛋 / 守则」或直接把角色守则与专家团文件夹拖进来。", "Featured assistants will appear once connected. You can also import a pet egg or drop a role file or team folder here."));
                Rectangle padR = new Rectangle(rMarketOfficialCard.Left + S(32), rMarketOfficialCard.Top + S(20), rMarketOfficialCard.Width - S(64), rMarketOfficialCard.Height - S(40));
                using (SolidBrush mb = new SolidBrush(pal.Muted))
                    g.DrawString(msg, fBody, mb, padR, sfCenterWrap);
                marketOfficialScroll.SetMetrics(rMarketOfficialViewport.Height, 0, rMarketOfficialTrack);
                if (marketDragFilesOver)
                {
                    Rectangle mOv = new Rectangle(rSidebar.Right + S(18), S(78), winW - rSidebar.Right - S(36), winH - S(96));
                    PaintFrostedDropOverlay(g, mOv, I18n.T("松手领养萌宠蛋、角色守则或专家团文件夹", "Drop a pet egg, instructions or a team folder"), I18n.T("导入后可在「助手对话」中使用", "Available in Chat after import"), false);
                }
                return;
            }

            int rowH = officialRowHeight;
            int totalH = filtered.Count * rowH;
            marketOfficialScroll.SetRowMetrics(rMarketOfficialViewport.Height, totalH, rMarketOfficialTrack, rowH);

            GraphicsState saved = g.Save();
            g.SetClip(rMarketOfficialViewport, CombineMode.Intersect);
            int scrollOff = marketOfficialScroll.OffsetPx;

            for (int i = 0; i < filtered.Count; i++)
            {
                int ry = rMarketOfficialViewport.Top + i * rowH - scrollOff;
                if (ry + rowH < rMarketOfficialViewport.Top - S(6) || ry > rMarketOfficialViewport.Bottom + S(6)) continue;

                OfficialMarketItem item = filtered[i];
                Rectangle row = new Rectangle(rMarketOfficialViewport.Left, ry, rMarketOfficialViewport.Width, rowH);
                if (ry > rMarketOfficialViewport.Top && ry < rMarketOfficialViewport.Bottom)
                    UiPaint.DrawInsetDivider(g, row.Left + S(18), row.Right - S(18), row.Top, pal.Hairline);

                int avSz = S(42), avX = row.Left + S(18), avY = row.Top + (row.Height - avSz) / 2;
                DrawPetAvatar(g, PetSpec.BuiltIn[(i + 3) % PetSpec.BuiltIn.Length], avX, avY, avSz);

                Rectangle hireR = new Rectangle(row.Right - S(16) - S(OfficialHireBtnW), row.Top + (row.Height - S(OfficialHireBtnH)) / 2, S(OfficialHireBtnW), S(OfficialHireBtnH));
                bool inRoster = FindMarketLeader("official:" + item.Id, item.Name) != null;
                int tx = avX + avSz + S(14), tw = hireR.Left - tx - S(14);
                int nameW = (int)Math.Ceiling(g.MeasureString(item.Name, fCardTitle).Width) + S(8);
                int maxNameW = inRoster ? Math.Max(S(60), tw - S(70)) : tw;
                int textTop = row.Top + (rowH - S(52)) / 2;
                using (SolidBrush nb = new SolidBrush(pal.Text))
                    g.DrawString(item.Name, fCardTitle, nb, new RectangleF(tx, textTop, maxNameW, S(24)), sfLeft);
                if (inRoster)
                    DrawInRosterBadge(g, tx + Math.Min(nameW, maxNameW) + S(4), textTop + S(1));
                string friendlyPitch = FriendlyMarketPitch(item.Pitch, item.Name);
                using (SolidBrush sb2 = new SolidBrush(pal.SubText))
                    g.DrawString(friendlyPitch, fSmall, sb2, new RectangleF(tx, textTop + S(30), tw, S(22)), sfLeft);

                DrawCeramicBtn(g, hireR, inRoster ? I18n.T("再领一只", "Add one") : I18n.T("领养", "Adopt"), false, hoveredId == 2300 + i, pressedId == 2300 + i, true);
            }

            g.Restore(saved);
            DrawViewportEdgeFeather(g, rMarketOfficialViewport, marketOfficialScroll, pal.Surface);
            PaintSurfaceScrollBar(g, rMarketOfficialTrack, marketOfficialScroll, 165);

            if (marketDragFilesOver)
            {
                Rectangle mOv = new Rectangle(rSidebar.Right + S(18), S(78), winW - rSidebar.Right - S(36), winH - S(96));
                PaintFrostedDropOverlay(g, mOv, I18n.T("松手领养萌宠蛋、角色守则或专家团文件夹", "Drop a pet egg, instructions or a team folder"), I18n.T("导入后可在「助手对话」中使用", "Available in Chat after import"), false);
            }
        }

        // ==================== TAB 2 · 桌宠装扮 (SUNLIT OAK STAGE + 3-WAY SWITCHER) ====================

        void PaintDressWorkspace(Graphics g, int lang, Rectangle clip)
        {
            if (clip.IntersectsWith(Rectangle.Inflate(rStageShell, 4, 10)))
                PaintSunlitOakStage(g, lang, clip);
            if (clip.Right <= rStageShell.Right) return;

            int rx = rStageShell.Right + S(26);
            int rw = rMinBtn.Left - rx - S(16);
            string titleStr = I18n.T("桌宠装扮", "Pet studio");
            int titleW = (int)Math.Ceiling(g.MeasureString(titleStr, fPageTitle).Width) + S(12);
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(titleStr, fPageTitle, tb, new RectangleF(rx, S(18), titleW, S(32)), sfLeft);

            // Clear "当前正在装扮：<LeaderName>" pill in Tab 2 header
            LeaderBotView dressTarget = GetDressTargetLeader();
            string dressName = dressTarget != null ? dressTarget.Name : I18n.T("小蜜", "Honey");
            string pillText = I18n.T("当前正在装扮：", "Styling · ") + dressName + " ▾";
            if (rw - titleW < S(178)) pillText = I18n.T("装扮 ", "Style ") + dressName + " ▾";
            int pillW = Math.Min(Math.Max(S(86), rw - titleW - S(8)), (int)Math.Ceiling(g.MeasureString(pillText, fSmall).Width) + S(24));
            rDressLeaderPill = new Rectangle(rx + titleW, S(21), pillW, S(28));
            bool lpHov = (hoveredId == 3008);
            using (GraphicsPath gp = UiPaint.MakeRoundRect(rDressLeaderPill, S(14)))
            {
                using (SolidBrush bg = new SolidBrush(UiPaint.Blend(pal.Surface, PagePaper, lpHov ? 0.58f : 0.36f))) g.FillPath(bg, gp);
                using (Pen bp = new Pen(Color.FromArgb(lpHov ? 136 : 76, PageInk), 0.95f)) g.DrawPath(bp, gp);
            }
            using (SolidBrush ltb = new SolidBrush(PageInk))
                g.DrawString(pillText, fSmall, ltb, rDressLeaderPill, sfCenter);

            string subZh = dressSubView == 0
                ? string.Format(I18n.T("内置 {0} 款造型，点击即可换装。", "Choose from {0} built-in looks."), PetSpec.BuiltIn.Length)
                : (dressSubView == 1
                    ? I18n.T("选择动作，在左侧预览桌宠的反应。", "Pick an action to preview on the left.")
                    : I18n.T("用描述或图片制作桌宠，也可以更换指针。", "Design a pet or change your cursor."));
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(subZh, fSmall, sb, new RectangleF(rx, S(53), rw, S(22)), sfLeft);

            if (dressSubView == 0) PaintDressLooksSubView(g, lang, clip);
            else if (dressSubView == 1) PaintDressActionsSubView(g, lang, clip);
            else dressWorkshopScroll.Paint(g, rWorkshopScrollTrack, pal, uiScale);
        }

        void ReleaseStageResources()
        {
            if (stageBuffers != null) { stageBuffers.Dispose(); stageBuffers = null; }
            stageFramePet = null;
            if (stageRenderer != null) { stageRenderer.Dispose(); stageRenderer = null; }
            if (stageSurface != null) { stageSurface.Dispose(); stageSurface = null; }
            ReleaseStageBackdrop();
            if (dressCardBackground != null) { dressCardBackground.Dispose(); dressCardBackground = null; }
        }

        void ReleaseStageBackdrop()
        {
            if (stageBackdrop != null) stageBackdrop.Dispose();
            stageBackdrop = null;
        }

        void PaintStageBackdrop(Graphics g, Rectangle clipArea)
        {
            // 缓存静止的台面、阴影和圆角，动画只更新宠物和前景控件。
            Rectangle shell = rStageShell;
            shell.Offset(-rStagePlay.Left, -rStagePlay.Top);
            if (stageBackdrop == null || stageBackdrop.Size != rStagePlay.Size ||
                backdropPalette != pal || backdropScale != uiScale || backdropShell != shell)
            {
                ReleaseStageBackdrop();
                stageBackdrop = new Bitmap(rStagePlay.Width, rStagePlay.Height, PixelFormat.Format32bppPArgb);
                using (Graphics bg = Graphics.FromImage(stageBackdrop))
                {
                    bg.Clear(pal.WindowBg);
                    bg.SmoothingMode = SmoothingMode.AntiAlias;
                    UiPaint.FillSoftSurface(bg, shell, S(16), pal.Surface, pal.Hairline, pal.Accent, false, false);
                    UiPaint.FillSunlitDeskStage(bg, new Rectangle(Point.Empty, rStagePlay.Size), pal, S(12));
                }
                backdropPalette = pal;
                backdropScale = uiScale;
                backdropShell = shell;
            }
            if (!rStagePlay.Contains(clipArea))
                UiPaint.FillSoftSurface(g, rStageShell, S(16), pal.Surface, pal.Hairline, pal.Accent, false, false);
            // 舞台底图有完整底色，直接复制，省去每帧的透明度混合。
            CompositingMode previous = g.CompositingMode;
            if (pal.WindowBg.A == 255) g.CompositingMode = CompositingMode.SourceCopy;
            try { g.DrawImageUnscaled(stageBackdrop, rStagePlay.Location); }
            finally { g.CompositingMode = previous; }
        }

        void PaintSunlitOakStage(Graphics g, int lang, Rectangle clipArea)
        {
            PetSpec curPet = GetDressTargetPet();
            PaintStageBackdrop(g, clipArea);

            // Clip live 3D pet cleanly inside sunlit oak alcove
            using (GraphicsPath clip = UiPaint.MakeRoundRect(rStagePlay, S(12)))
            {
                GraphicsState saved = g.Save();
                g.SetClip(clip, CombineMode.Intersect);

            CapyPose pose;
                double drawCenterX = rStagePlay.Width * 0.5;
                double drawGroundY = rStagePlay.Height - S(38);
                if (Visible && lastStagePoseValid)
                {
                    pose = lastStagePose;
                    drawCenterX = MathUtil.Clamp(lastStagePosX, S(54), rStagePlay.Width - S(54));
                    drawGroundY = MathUtil.Clamp(lastStagePosY, S(124), rStagePlay.Height - S(26));
                }
                else
                {
                pose = CapyMoves.Idle(clock.Elapsed.TotalSeconds);
                pose.Yaw = 0.42; pose.LookYaw = -0.16; pose.Blush = 0.85;
                }

                Bitmap petBmp = RenderStagePet(pose, curPet);
                int drawSize = StageDrawSize;
                int originX = (int)Math.Round(drawSize * (CapyRenderer.OriginXUnits / CapyRenderer.CanvasWidthUnits));
                int originY = (int)Math.Round(drawSize * (CapyRenderer.OriginYUnits / CapyRenderer.CanvasHeightUnits));
                int px = rStagePlay.Left + (int)Math.Round(drawCenterX) - originX;
                int py = rStagePlay.Top + (int)Math.Round(drawGroundY) - originY;
                if (petBmp.Width == drawSize)
                    g.DrawImageUnscaled(petBmp, px, py);
                else
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(petBmp, new Rectangle(px, py, drawSize, drawSize));
                }

                string spTag = curPet.IsSpritePet ? I18n.T("2.5D 贴图", "2.5D image") : SpeciesTagZh(curPet.Species);
                using (SolidBrush tagTxt = new SolidBrush(pal.SubText))
                    g.DrawString(spTag, fSmall, tagTxt, new RectangleF(rStagePlay.Left + S(14), rStagePlay.Top + S(10), S(96), S(26)), sfLeft);

                DrawFrostedStagePill(g, rSoundBtn, Strings.SoundTestBtn(lang), hoveredId == -11);
                g.Restore(saved);
            }

            if (clipArea.Bottom <= rStagePlay.Bottom) return;

            // Editorial figurine nameplate
            int footTop = rStagePlay.Bottom + S(18);
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(curPet.GetName(lang), fStageName, tb, new RectangleF(rStageShell.Left + S(16), footTop, rStageShell.Width - S(32), S(26)), sfCenter);
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(curPet.GetSubtitle(lang), fSmall, sb, new RectangleF(rStageShell.Left + S(16), footTop + S(27), rStageShell.Width - S(32), S(20)), sfCenter);

            string specBadge = curPet.IsSpritePet
                ? (lang == 1 ? "2.5D Sprite Pet" : "2.5D 活体贴图")
                : (lang == 1 ? (curPet.Species.ToString() + " · 3D") : (SpeciesTagZh(curPet.Species) + " · 3D 活体"));
            int badgeW = Math.Max(S(100), (int)Math.Ceiling(g.MeasureString(specBadge, fMicro).Width) + S(24));
            Rectangle specPill = new Rectangle(rStageShell.Left + (rStageShell.Width - badgeW) / 2, footTop + S(51), badgeW, S(24));
            using (GraphicsPath spPath = UiPaint.MakeRoundRect(specPill, S(11)))
            using (SolidBrush spBg = new SolidBrush(pal.SurfaceLift))
                g.FillPath(spBg, spPath);
            using (SolidBrush spFg = new SolidBrush(pal.SubText))
                g.DrawString(specBadge, fMicro, spFg, specPill, sfCenter);

            UiPaint.DrawInsetDivider(g, rStageShell.Left + S(22), rStageShell.Right - S(22), rStageQuickBtns[0].Top - S(14), pal.Hairline);

            string[] qLabels1 = lang == 1 ? new[] { "Pet", "Stretch", "Dance", "Tilt" } : new[] { I18n.T("摸头", "Pet"), I18n.T("伸懒腰", "Stretch"), I18n.T("摇摆舞", "Dance"), I18n.T("歪头杀", "Head tilt") };
            for (int i = 0; i < 4; i++)
                DrawStageAction(g, rStageQuickBtns[i], qLabels1[i], -40 - i, qDemos1[i]);

            string[] qLabels2 = lang == 1 ? new[] { "Belly", "Snack", "Wave" } : new[] { I18n.T("翻肚", "Belly"), I18n.T("点心", "Snack"), I18n.T("招手", "Wave") };
            for (int i = 0; i < 3; i++)
                DrawStageAction(g, rStageQuickBtns2[i], qLabels2[i], -44 - i, qDemos2[i]);
            DrawCeramicBtn(g, rStageRandomBtn, lang == 1 ? "Random" : "随机卖萌", false, hoveredId == -47, pressedId == -47, true);

            using (SolidBrush hb = new SolidBrush(pal.Muted))
                g.DrawString(lang == 1 ? "Click, pet or drag to see it look up" : "轻点、摸头，或拖动鼠标试试追视",
                    fMicro, hb, new RectangleF(rStageShell.Left + S(10), rStageShell.Bottom - S(28), rStageShell.Width - S(20), S(18)), sfCenter);
        }

        void DrawStageAction(Graphics g, Rectangle r, string label, int id, string key)
        {
            bool selected = activeActionKey == key;
            UiPaint.FillTactileButton(g, r, S(9), selected ? pal.AccentSoft : pal.Surface,
                selected ? pal.Accent : pal.Hairline, selected, hoveredId == id, pressedId == id);
            using (SolidBrush b = new SolidBrush(selected ? pal.Accent : pal.Text))
                g.DrawString(label, r.Width < S(58) ? fMicro : fSmall, b, r, sfCenter);
        }

        void DrawFrostedStagePill(Graphics g, Rectangle r, string text, bool hover)
        {
            RectangleF rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1.0f, r.Height - 1.0f);
            float rad = Math.Min(rf.Height * 0.48f, S(13));
            using (GraphicsPath shPath = UiPaint.MakeRoundRect(new RectangleF(rf.X, rf.Y + 1.2f, rf.Width, rf.Height), rad))
            using (SolidBrush shBr = new SolidBrush(Color.FromArgb(hover ? 20 : 12, pal.ShadowInk)))
                g.FillPath(shBr, shPath);

            using (GraphicsPath gp = UiPaint.MakeRoundRect(rf, rad))
            {
                using (SolidBrush bg = new SolidBrush(Color.FromArgb(hover ? 248 : 218, pal.Surface)))
                    g.FillPath(bg, gp);
                using (Pen bp = new Pen(Color.FromArgb(hover ? 215 : 160, pal.Hairline), 1.0f))
                    g.DrawPath(bp, gp);
            }
            using (SolidBrush tb = new SolidBrush(hover ? pal.Text : pal.SubText))
                g.DrawString(text, fMicro, tb, r, sfCenter);
        }

        // 列表共用一张普通卡片底图。图像、文字、悬停和选中状态仍按当前内容绘制。
        void PaintDressCard(Graphics g, Rectangle rect, bool selected, bool hover)
        {
            int radius = S(12);
            const int pad = 3; // 纸张投影向两侧各延伸 2px，向下延伸 8px。
            Size size = new Size(rect.Width + 2 * pad, rect.Height + 12);
            if (selected || hover || rect.Width < 4 || rect.Height < 4 || (long)size.Width * size.Height > 262144)
            {
                UiPaint.FillSoftSurface(g, rect, radius, pal.Surface, pal.Hairline, pal.Accent, selected, hover);
                return;
            }
            if (dressCardBackground == null || dressCardBackground.Size != size ||
                dressCardPalette != pal || dressCardRadius != radius)
            {
                if (dressCardBackground != null) dressCardBackground.Dispose();
                dressCardBackground = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
                using (var layer = Graphics.FromImage(dressCardBackground))
                {
                    layer.SmoothingMode = SmoothingMode.AntiAlias;
                    UiPaint.FillSoftSurface(layer, new Rectangle(pad, 2, rect.Width, rect.Height), radius,
                        pal.Surface, pal.Hairline, pal.Accent, false, false);
                }
                dressCardPalette = pal;
                dressCardRadius = radius;
            }
            g.DrawImageUnscaled(dressCardBackground, rect.X - pad, rect.Y - 2);
        }

        void PaintDressLooksSubView(Graphics g, int lang, Rectangle clip)
        {
            string[] fLbls = lang == 1 ? new[] { "All", "Built-in", "Mine" } : new[] { I18n.T("全部", "All"), I18n.T("内置", "Built-in"), I18n.T("自制", "Custom") };
            int fHov = (hoveredId >= 3010 && hoveredId <= 3012) ? (hoveredId - 3010) : -1;
            UiPaint.DrawSegmentedTrack(g, rPetFilterTrack, S(9), fLbls, petFilter, fHov, fSmall, fNav, pal, sfCenter);

            IList<PetSpec> list = GetFilteredPets();
            string activeTargetPetId = GetDressTargetPet().Id;
            using (SolidBrush cb = new SolidBrush(pal.Muted))
                g.DrawString(string.Format(I18n.T("共 {0} 只造型", "{0} looks"), list.Count), fMicro, cb,
                    new RectangleF(rPetFilterTrack.Right + S(12), rPetFilterTrack.Top, rPetGridViewport.Right - rPetFilterTrack.Right - S(12), rPetFilterTrack.Height), sfRight);

            int gap = S(12);
            int cardW = (rPetGridViewport.Width - gap - S(4)) / 2;
            int cardH = petCardHeight;
            int rows = (list.Count + 1) / 2;
            int totalH = rows * (cardH + gap);
            dressPetsScroll.SetRowMetrics(rPetGridViewport.Height, totalH, rPetScrollTrack, cardH + gap);

            GraphicsState saved = g.Save();
            g.SetClip(rPetGridViewport, CombineMode.Intersect);

            if (list.Count == 0)
            {
                Rectangle emptyR = new Rectangle(rPetGridViewport.Left + S(2), rPetGridViewport.Top + S(4), rPetGridViewport.Width - S(4), rPetGridViewport.Height - S(8));
                UiPaint.FillSoftSurface(g, emptyR, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);
                using (SolidBrush mb = new SolidBrush(pal.Muted))
                    g.DrawString(lang == 1 ? "No custom pets yet.\nChoose “Create a pet” below." : "还没有自制萌宠\n点下方「去造宠」捏一只吧", fBody, mb, emptyR, sfCenter);
            }
            else
            {
                int scrollOff = dressPetsScroll.OffsetPx;
                for (int i = 0; i < list.Count; i++)
                {
                    int col = i % 2, row = i / 2;
                    int cy = rPetGridViewport.Top + S(4) + row * (cardH + gap) - scrollOff;
                    if (cy + cardH < Math.Max(clip.Top, rPetGridViewport.Top) - S(10) || cy > Math.Min(clip.Bottom, rPetGridViewport.Bottom) + S(8)) continue;

                    PetSpec p = list[i];
                    Rectangle r = new Rectangle(rPetGridViewport.Left + S(2) + col * (cardW + gap), cy, cardW, cardH);
                    bool isSel = (activeTargetPetId == p.Id);
                    PaintDressCard(g, r, isSel, hoveredId == 3100 + i);

                    bool narrow = r.Width < S(221);
                    int avSz = S(narrow ? 46 : 58), avX = r.Left + S(narrow ? 9 : 13), avY = r.Top + (r.Height - avSz) / 2;
                    DrawPetAvatar(g, p, avX, avY, avSz);

                    int tx = avX + avSz + S(narrow ? 8 : 12), tw = r.Right - tx - S(p.IsBuiltIn ? 10 : 24), midY = r.Top + r.Height / 2;
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString(p.GetName(lang), narrow ? fNav : fCardTitle, tb, new RectangleF(tx, midY - S(26), tw, S(25)), sfLeft);
                    using (SolidBrush sb2 = new SolidBrush(pal.SubText))
                        g.DrawString(p.GetSubtitle(lang), fSmall, sb2, new RectangleF(tx, midY + S(6), tw, S(21)), sfLeft);

                    if (isSel)
                    {
                        int ckSz = S(18);
                        Rectangle ckR = new Rectangle(avX + avSz - S(14), avY + avSz - S(14), ckSz, ckSz);
                        using (SolidBrush ab = new SolidBrush(pal.Accent)) g.FillEllipse(ab, ckR);
                        using (Pen pen = new Pen(Color.White, Math.Max(1.6f, 1.8f * uiScale)))
                        {
                            pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                            g.DrawLine(pen, ckR.Left + ckSz * 0.26f, ckR.Top + ckSz * 0.52f, ckR.Left + ckSz * 0.44f, ckR.Top + ckSz * 0.70f);
                            g.DrawLine(pen, ckR.Left + ckSz * 0.44f, ckR.Top + ckSz * 0.70f, ckR.Left + ckSz * 0.76f, ckR.Top + ckSz * 0.32f);
                        }
                    }
                    if (!p.IsBuiltIn)
                    {
                        Rectangle delR = new Rectangle(r.Right - S(26), r.Bottom - S(26), S(20), S(20));
                        using (SolidBrush db = new SolidBrush(hoveredId == 3300 + i ? pal.Danger : pal.Muted))
                            g.DrawString("×", fCardTitle, db, delR, sfCenter);
                    }
                }
            }

            g.Restore(saved);
            DrawViewportEdgeFeather(g, rPetGridViewport, dressPetsScroll);
            dressPetsScroll.Paint(g, rPetScrollTrack, pal, uiScale);

            DrawCeramicBtn(g, rRandomPetBtn, string.Format("{0} ({1})", Strings.RandomSkin(lang), petLibrary.All.Count), false, hoveredId == 3020, pressedId == 3020, false);
            DrawPrimaryBtn(g, rGoWorkshopBtn, lang == 1 ? "Create a pet" : "去造宠", hoveredId == 3021, pressedId == 3021, false);
        }

        void PaintDressActionsSubView(Graphics g, int lang, Rectangle clip)
        {
            string[] filterLbls = PetActionCatalog.FilterLabels(lang);
            int fHov = (hoveredId >= 3030 && hoveredId <= 3032) ? (hoveredId - 3030) : -1;
            UiPaint.DrawSegmentedTrack(g, rActionFilterTrack, S(9), filterLbls, actionFilter, fHov, fSmall, fNav, pal, sfCenter);
            DrawCeramicBtn(g, rActionRandomBtn, lang == 1 ? "Random" : "随机卖萌", false, hoveredId == 3035, pressedId == 3035, true);

            IList<PetActionItem> list = PetActionCatalog.Filter(actionFilter);
            int gapX = S(12), gapY = S(10);
            int cardW = (rActionGridViewport.Width - gapX - S(4)) / 2;
            int cardH = actionCardHeight;
            int rows = (list.Count + 1) / 2;
            int totalH = rows * (cardH + gapY);
            dressActionsScroll.SetRowMetrics(rActionGridViewport.Height, totalH, rActionScrollTrack, cardH + gapY);

            GraphicsState saved = g.Save();
            g.SetClip(rActionGridViewport, CombineMode.Intersect);
            int scrollOff = dressActionsScroll.OffsetPx;

            for (int i = 0; i < list.Count; i++)
            {
                int col = i % 2, row = i / 2;
                int cy = rActionGridViewport.Top + S(4) + row * (cardH + gapY) - scrollOff;
                if (cy + cardH < Math.Max(clip.Top, rActionGridViewport.Top) - S(10) || cy > Math.Min(clip.Bottom, rActionGridViewport.Bottom) + S(8)) continue;

                PetActionItem item = list[i];
                Rectangle r = new Rectangle(rActionGridViewport.Left + S(2) + col * (cardW + gapX), cy, cardW, cardH);
                bool isAct = string.Equals(activeActionKey, item.Key, StringComparison.Ordinal);
                bool isHov = (hoveredId == 3500 + i);

                PaintDressCard(g, r, isAct, isHov);

                int padSz = S(40), padX = r.Left + S(12), padY = r.Top + (r.Height - padSz) / 2;
                using (SolidBrush circle = new SolidBrush(isAct ? pal.AccentSoft : pal.SurfaceLift))
                    g.FillEllipse(circle, padX, padY, padSz, padSz);

                int icoSz = S(20);
                DrawActionIcon(g, item.IconId, padX + (padSz - icoSz) / 2, padY + (padSz - icoSz) / 2, icoSz, isAct || isHov ? pal.Accent : pal.SubText);

                int tx = padX + padSz + S(12);
                int playReserve = S(22);
                int textW = Math.Max(S(48), r.Right - tx - playReserve);
                int titleY = r.Top + (r.Height - S(44)) / 2;

                string titleText = item.GetName(lang);
                int badgeReserve = 0;
                if (item.IsNew)
                {
                    string badgeStr = lang == 1 ? "NEW" : "新";
                    int bW = lang == 1 ? S(36) : S(26);
                    int bH = S(19);
                    float measuredW = g.MeasureString(titleText, fNav).Width;
                    int bx = Math.Min(r.Right - playReserve - bW, tx + (int)Math.Ceiling(measuredW) + S(6));
                    if (bx >= tx + S(32) && measuredW + bW + S(10) <= textW)
                    {
                        Rectangle br = new Rectangle(bx, titleY + S(2), bW, bH);
                        using (GraphicsPath bp = UiPaint.MakeRoundRect(br, S(9)))
                        using (SolidBrush bbg = new SolidBrush(pal.AccentSoft))
                            g.FillPath(bbg, bp);
                        using (SolidBrush bfg = new SolidBrush(pal.Accent))
                            g.DrawString(badgeStr, fMicro, bfg, br, sfCenter);
                        badgeReserve = bW + S(8);
                    }
                }

                using (SolidBrush tb = new SolidBrush(isAct ? pal.Accent : pal.Text))
                    g.DrawString(titleText, fNav, tb, new RectangleF(tx, titleY, Math.Max(S(36), textW - badgeReserve), S(23)), sfLeft);
                using (SolidBrush sb2 = new SolidBrush(pal.Muted))
                    g.DrawString(item.GetHint(lang), fMicro, sb2, new RectangleF(tx, titleY + S(24), textW, S(20)), sfLeft);

                if (isAct || isHov)
                {
                    float px = r.Right - S(14), py = r.Top + r.Height * 0.5f, ps = S(4);
                    using (SolidBrush pb = new SolidBrush(pal.Accent))
                        g.FillPolygon(pb, new[] { new PointF(px - ps, py - ps), new PointF(px + ps, py), new PointF(px - ps, py + ps) });
                }
            }

            g.Restore(saved);
            DrawViewportEdgeFeather(g, rActionGridViewport, dressActionsScroll);
            dressActionsScroll.Paint(g, rActionScrollTrack, pal, uiScale);
        }

        void DrawViewportEdgeFeather(Graphics g, Rectangle vp, TactileScrollState scroll)
        {
            DrawViewportEdgeFeather(g, vp, scroll, pal.WindowBg);
        }

        void DrawViewportEdgeFeather(Graphics g, Rectangle vp, TactileScrollState scroll, Color fadeBg)
        {
            if (scroll == null || !scroll.CanScroll || scroll.IsRowAligned || vp.Width <= 4 || vp.Height <= 20) return;
            int fh = Math.Max(8, Math.Min(S(14), vp.Height / 4));

            if (scroll.Offset > 2f)
            {
                Rectangle topR = new Rectangle(vp.Left, vp.Top, vp.Width, fh);
                using (LinearGradientBrush lgb = new LinearGradientBrush(
                    new RectangleF(topR.X, topR.Y - 0.5f, topR.Width, topR.Height + 1f),
                    Color.FromArgb(245, fadeBg),
                    Color.FromArgb(0, fadeBg),
                    LinearGradientMode.Vertical))
                {
                    lgb.WrapMode = WrapMode.TileFlipXY;
                    g.FillRectangle(lgb, topR);
                }
            }

            if (scroll.Offset < scroll.MaxOffset - 2f)
            {
                Rectangle botR = new Rectangle(vp.Left, vp.Bottom - fh, vp.Width, fh);
                using (LinearGradientBrush lgb = new LinearGradientBrush(
                    new RectangleF(botR.X, botR.Y - 0.5f, botR.Width, botR.Height + 1f),
                    Color.FromArgb(0, fadeBg),
                    Color.FromArgb(245, fadeBg),
                    LinearGradientMode.Vertical))
                {
                    lgb.WrapMode = WrapMode.TileFlipXY;
                    g.FillRectangle(lgb, botR);
                }
            }
        }

        // ==================== TAB 2 SUB-VIEW 2 CANVAS (造宠与指针) ====================

        void OnWorkshopCanvasPaint(object sender, PaintEventArgs e)
        {
            PaintWorkshopCanvasCore(e.Graphics);
        }

        void PaintWorkshopCanvasCore(Graphics g)
        {
            PaintOpaqueBase(g, workshopCanvas.ClientRectangle);
            g.TextRenderingHint = UiFonts.Rendering;
            int lang = settings.Language;

            // Card A: 造宠工坊
            UiPaint.FillSoftSurface(g, rWsCardA, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);
            UiPaint.DrawInsetDivider(g, rWsCardA.Left + S(20), rWsCardA.Right - S(20), rWsCardA.Top + S(74), pal.Hairline);

            // Card B: 逗宠指针
            UiPaint.FillSoftSurface(g, rWsCardB, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(lang == 1 ? "Cursor styles" : "逗宠指针（6 款 4K 矢量指针）", fCardTitle, tb,
                    new RectangleF(rWsCardB.Left + S(20), rWsCardB.Top + S(16), rWsCardB.Width - S(40), S(24)), sfLeft);

            for (int i = 0; i < 6; i++)
            {
                Rectangle r = rToyCards[i];
                bool sel = (settings.CursorToy == i);
                bool hov = (wsHoveredId == i);
                UiPaint.FillSoftSurface(g, r, S(10), sel ? pal.AccentSoft : pal.SurfaceLift, pal.Hairline, pal.Accent, sel, hov);

                int padSz = S(34), px = r.Left + S(10), py = r.Top + (r.Height - padSz) / 2, svgSz = S(24);
                using (SolidBrush circle = new SolidBrush(pal.Surface)) g.FillEllipse(circle, px, py, padSz, padSz);
                CursorToys.DrawSvgCursor(g, i, px + (padSz - svgSz) * 0.5f, py + (padSz - svgSz) * 0.5f, svgSz);

                using (SolidBrush txt = new SolidBrush(sel ? pal.Accent : pal.Text))
                    g.DrawString(Strings.ToyLabel(lang, i), sel ? fNav : fSmall, txt, new RectangleF(px + padSz + S(8), r.Top, r.Width - padSz - S(24), r.Height), sfLeft);
            }

            // Custom cursor row
            bool customSel = (settings.CursorToy == CursorToys.Custom);
            UiPaint.FillSoftSurface(g, rToyCustomCard, S(10), customSel ? pal.AccentSoft : pal.SurfaceLift, pal.Hairline, pal.Accent, customSel, wsHoveredId == 6);
            int cPad = S(30), cpx = rToyCustomCard.Left + S(12), cpy = rToyCustomCard.Top + (rToyCustomCard.Height - cPad) / 2;
            using (SolidBrush cc = new SolidBrush(pal.Surface)) g.FillEllipse(cc, cpx, cpy, cPad, cPad);
            using (SolidBrush cb = new SolidBrush(pal.SubText)) g.DrawString("+", fCardTitle, cb, new RectangleF(cpx, cpy - S(1), cPad, cPad), sfCenter);
            string custLabel = string.IsNullOrEmpty(settings.CustomCursorPath) ? Strings.ToyLabel(lang, CursorToys.Custom) : Path.GetFileName(settings.CustomCursorPath);
            using (SolidBrush ct = new SolidBrush(pal.Text))
                g.DrawString(custLabel, fSmall, ct, new RectangleF(cpx + cPad + S(10), rToyCustomCard.Top, rToyCustomPickBtn.Left - (cpx + cPad + S(18)), rToyCustomCard.Height), sfLeft);
            DrawCeramicBtn(g, rToyCustomPickBtn, Strings.ChooseCustomCursor(lang), false, wsHoveredId == 101, false, true);

            // 2 clean toggle switches
            UiPaint.DrawInsetDivider(g, rWsCardB.Left + S(20), rWsCardB.Right - S(20), rLaserChk.Top - S(2), pal.Hairline);
            DrawGroupedSwitchRow(g, rLaserChk, Strings.LaserTrailToggle(lang), null, settings.LaserTrail, wsHoveredId == 102, false);
            UiPaint.DrawInsetDivider(g, rWsCardB.Left + S(20), rWsCardB.Right - S(20), rToyReactChk.Top, pal.Hairline);
            DrawGroupedSwitchRow(g, rToyReactChk, Strings.ToyReactionToggle(lang), null, settings.ToyReaction, wsHoveredId == 103, false);

            using (SolidBrush sb = new SolidBrush(pal.Muted))
                g.DrawString(Strings.CustomCursorHint(lang), fMicro, sb,
                    new RectangleF(rWsCardB.Left + S(20), rToyReactChk.Bottom + S(6), rWsCardB.Width - S(40), S(18)), sfLeft);
        }

        void OnWorkshopCanvasMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Point pt = e.Location;
            for (int i = 0; i < 6; i++)
                if (rToyCards[i].Contains(pt)) { settings.CursorToy = i; NotifyChanged(); workshopCanvas.Invalidate(); return; }
            if (rToyCustomPickBtn.Contains(pt)) { if (RequestCustomCursor != null) RequestCustomCursor(); return; }
            if (rToyCustomCard.Contains(pt))
            {
                if (string.IsNullOrEmpty(settings.CustomCursorPath)) { if (RequestCustomCursor != null) RequestCustomCursor(); }
                else { settings.CursorToy = CursorToys.Custom; NotifyChanged(); workshopCanvas.Invalidate(); }
                return;
            }
            if (rLaserChk.Contains(pt)) { settings.LaserTrail = !settings.LaserTrail; NotifyChanged(); workshopCanvas.Invalidate(); return; }
            if (rToyReactChk.Contains(pt)) { settings.ToyReaction = !settings.ToyReaction; NotifyChanged(); workshopCanvas.Invalidate(); }
        }

        void OnWorkshopCanvasMouseMove(object sender, MouseEventArgs e)
        {
            Point pt = e.Location;
            int hit = -1;
            for (int i = 0; i < 6; i++) if (rToyCards[i].Contains(pt)) { hit = i; break; }
            if (hit == -1 && rToyCustomPickBtn.Contains(pt)) hit = 101;
            else if (hit == -1 && rToyCustomCard.Contains(pt)) hit = 6;
            else if (hit == -1 && rLaserChk.Contains(pt)) hit = 102;
            else if (hit == -1 && rToyReactChk.Contains(pt)) hit = 103;
            if (hit != wsHoveredId) { wsHoveredId = hit; workshopCanvas.Cursor = hit != -1 ? Cursors.Hand : Cursors.Default; workshopCanvas.Invalidate(); }
        }

        // ==================== TAB 3 · 偏好设置 (APPLE SYSTEM SETTINGS) ====================

        void PaintPrefsHeaderAndScrollbar(Graphics g, int lang)
        {
            DrawPageMark(g, prefsViewport.Left);
            int colX = prefsViewport.Left + S(60);
            int hdrW = Math.Max(S(240), rMinBtn.Left - colX - S(16));

            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(lang == 1 ? "Preferences" : "偏好设置", fPageTitle, tb, new RectangleF(colX, S(18), hdrW, S(32)), sfLeft);
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(lang == 1
                    ? "Set up AI, speech, reminders, pets and shortcuts."
                    : I18n.T("连接模型，管理语音、提醒和快捷键。", "Connect AI and manage speech, reminders and shortcuts."),
                    fSmall, sb, new RectangleF(colX, S(52), hdrW, S(22)), sfLeft);

            prefsScroll.Paint(g, rPrefsScrollTrack, pal, uiScale);
        }

        void OnPrefsCanvasPaint(object sender, PaintEventArgs e)
        {
            PaintPrefsCanvasCore(e.Graphics);
        }

        void PaintPrefsCanvasCore(Graphics g)
        {
            PaintOpaqueBase(g, prefsCanvas.ClientRectangle);
            g.TextRenderingHint = UiFonts.Rendering;
            int lang = settings.Language;
            int px = S(24);

            // 只绘制可见的设置区。为卡片下沿投影额外留出 10 像素。
            RectangleF view = g.VisibleClipBounds;
            view.Inflate(4, 10);
            if (view.IntersectsWith(rPrefsCardModel)) PaintModelPreferences(g, px);
            if (view.IntersectsWith(rPrefsCardVoice)) PaintVoicePreferences(g, px);
            if (view.IntersectsWith(rPrefsCardDaily)) PaintDailyPreferences(g, px, lang);
            if (view.IntersectsWith(rPrefsCardHotkeys)) PaintHotkeyPreferences(g, px, lang);
        }

        void PaintModelPreferences(Graphics g, int px)
        {
            UiPaint.FillSoftSurface(g, rPrefsCardModel, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(I18n.T("大模型连接", "AI model"), fSectionTitle, tb,
                    new RectangleF(rPrefsCardModel.Left + px, rPrefsCardModel.Top + S(18), rPrefsCardModel.Width - px * 2, S(24)), sfLeft);
            float sDot = S(7);
            using (SolidBrush db = new SolidBrush(pal.Success))
                g.FillEllipse(db, rPrefsCardModel.Left + px, lblAssistSafe.Top + (lblAssistSafe.Height - sDot) * 0.5f, sDot, sDot);
            UiPaint.DrawInsetDivider(g, rPrefsCardModel.Left + px, rPrefsCardModel.Right - px, lblProv.Top - S(14), pal.Hairline);

            // Expandable "高级配置（选填）" toggle row (controls Card 1 & Card 2 advanced fields!)
            bool advHov = (prefsHoveredId == 270);
            using (GraphicsPath advP = UiPaint.MakeRoundRect(rPrefsAdvToggle, S(10)))
            {
                using (SolidBrush ab = new SolidBrush(advHov ? pal.AccentSoft : pal.SurfaceLift)) g.FillPath(ab, advP);
                using (Pen ap = new Pen(advHov ? pal.Accent : pal.Hairline, 0.95f)) g.DrawPath(ap, advP);
            }
            string advLbl = prefsAdvancedExpanded
                ? I18n.T("收起高级配置（接口地址、模型名、画图与云端语音） ▴", "Hide advanced options ▴")
                : I18n.T("高级配置（选填：自定义地址、模型名、画图与云端语音） ▾", "Advanced · Endpoints, models, images & cloud speech ▾");
            using (SolidBrush atb = new SolidBrush(advHov ? pal.Accent : pal.SubText))
                g.DrawString(advLbl, fSmall, atb, new RectangleF(rPrefsAdvToggle.Left + S(12), rPrefsAdvToggle.Top, rPrefsAdvToggle.Width - S(24), rPrefsAdvToggle.Height), sfLeft);

            if (prefsAdvancedExpanded)
                UiPaint.DrawInsetDivider(g, rPrefsCardModel.Left + px, rPrefsCardModel.Right - px, lblImgSection.Top - S(12), pal.Hairline);
        }

        void PaintVoicePreferences(Graphics g, int px)
        {
            UiPaint.FillSoftSurface(g, rPrefsCardVoice, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(I18n.T("语音播报与听写", "Speech & dictation"), fSectionTitle, tb,
                    new RectangleF(rPrefsCardVoice.Left + px, rPrefsCardVoice.Top + S(18), rPrefsCardVoice.Width - px * 2, S(24)), sfLeft);
            if (prefsAdvancedExpanded)
                UiPaint.DrawInsetDivider(g, rPrefsCardVoice.Left + px, rPrefsCardVoice.Right - px, lblVoiceCloudTitle.Top - S(14), pal.Hairline);
        }

        void PaintDailyPreferences(Graphics g, int px, int lang)
        {
            UiPaint.FillSoftSurface(g, rPrefsCardDaily, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(rPrefsCardDaily.Width < S(525) ? I18n.T("日常与陪伴", "Daily tools") : I18n.T("提醒、待办与陪伴偏好", "Agenda & pet"), fSectionTitle, tb,
                    new RectangleF(rPrefsCardDaily.Left + px, rPrefsCardDaily.Top + S(18), rPrefsCardDaily.Width - px * 2 - S(246), S(24)), sfLeft);
            UiPaint.DrawInsetDivider(g, rPrefsCardDaily.Left + px, rPrefsCardDaily.Right - px, lblTodosTitle.Top - S(14), pal.Hairline);

            // Custom-painted porcelain scrollable todo list (zero ugly native Win32 ListBox scrollbar!)
            PaintCustomTodoList(g);

            UiPaint.DrawInsetDivider(g, rPrefsCardDaily.Left + px, rPrefsCardDaily.Right - px, petSizeSlider.Top - S(10), pal.Hairline);
            UiPaint.DrawInsetDivider(g, petSizeSlider.Left, petSizeSlider.Right, petSizeSlider.Bottom + S(2), pal.Hairline);

            using (SolidBrush lb = new SolidBrush(pal.SubText))
            {
                g.DrawString(settings.PlacedSize100 > 0 ? I18n.T("趴窝大小 · 与拖动前一致", "Stay size · Matches drop") : I18n.T("原地趴窝大小", "Size when staying"), fSmall, lb, rSizeTrack.Left + S(2), rSizeTrack.Top - S(22));
                g.DrawString(I18n.T("提示音量", "Sound volume"), fSmall, lb, rVolTrack.Left + S(2), rVolTrack.Top - S(22));
                g.DrawString(I18n.T("陪伴方式 · 跟随时与边缘大小一致", "Pet behavior · Same size at the edge"), fSmall, lb, rFollowModeTrack.Left + S(2), rFollowModeTrack.Top - S(22));
                g.DrawString(I18n.T("探头停靠边", "Dock side"), fSmall, lb, rDockSideTrack.Left + S(2), rDockSideTrack.Top - S(22));
                g.DrawString(I18n.T("纸张色调", "Theme"), fSmall, lb, rThemeTrack.Left + S(2), rThemeTrack.Top - S(22));
                g.DrawString(I18n.T("右边缘停靠屏幕", "Dock display"), fSmall, lb, rDockScreenTrack.Left + S(2), rDockScreenTrack.Top - S(22));
            }

            int szHov = (prefsHoveredId >= 200 && prefsHoveredId <= 202) ? (prefsHoveredId - 200) : -1;
            UiPaint.DrawSegmentedTrack(g, rSizeTrack, S(9), Strings.SizeNames(0), settings.PlacedSize100 > 0 ? -1 : settings.SizeIndex, szHov, fSmall, fNav, pal, sfCenter);

            string[] volLabels = { I18n.T("静音", "Mute"), "15%", "35%", "65%", "100%" };
            int vHov = (prefsHoveredId >= 210 && prefsHoveredId <= 214) ? (prefsHoveredId - 210) : -1;
            UiPaint.DrawSegmentedTrack(g, rVolTrack, S(9), volLabels, settings.VolumeIndex, vHov, fSmall, fNav, pal, sfCenter);

            string[] fmLabels = new[] { I18n.T("跟着鼠标", "Follow"), I18n.T("原地趴窝", "Stay"), I18n.T("缩回边缘", "Dock") };
            int fmHov = (prefsHoveredId >= 250 && prefsHoveredId <= 252) ? (prefsHoveredId - 250) : -1;
            UiPaint.DrawSegmentedTrack(g, rFollowModeTrack, S(9), fmLabels, (int)MathUtil.Clamp(settings.FollowMode, 0, 2), fmHov, fSmall, fNav, pal, sfCenter);

            string[] dsLabels = new[] { I18n.T("右侧", "Right"), I18n.T("左侧", "Left") };
            int dsHov = (prefsHoveredId >= 260 && prefsHoveredId <= 261) ? (prefsHoveredId - 260) : -1;
            UiPaint.DrawSegmentedTrack(g, rDockSideTrack, S(9), dsLabels, settings.DockOnLeft ? 1 : 0, dsHov, fSmall, fNav, pal, sfCenter);

            int thHov = (prefsHoveredId >= 240 && prefsHoveredId <= 242) ? (prefsHoveredId - 240) : -1;
            UiPaint.DrawSegmentedTrack(g, rThemeTrack, S(9), WarmPalette.MoodNames(0), WarmPalette.NormalizeMode(settings.ThemeMode), thHov, fSmall, fNav, pal, sfCenter);

            int dscrHov = (prefsHoveredId == 265) ? 0 : (prefsHoveredId == 266 ? 1 : -1);
            UiPaint.DrawSegmentedTrack(g, rDockScreenTrack, S(9), new[] { I18n.T("自动最外侧屏", "Outer display"), I18n.T("固定主屏幕", "Primary display") }, settings.EdgeDockOnPrimary ? 1 : 0, dscrHov, fSmall, fNav, pal, sfCenter);

            UiPaint.DrawInsetDivider(g, rPrefsCardDaily.Left + px, rPrefsCardDaily.Right - px, rMelonChk.Top - S(2), pal.Hairline);
            DrawGroupedSwitchRow(g, rMelonChk, Strings.MelonToggle(lang), null, settings.AllowMelon, prefsHoveredId == 220, false);
            UiPaint.DrawInsetDivider(g, rPrefsCardDaily.Left + px, rPrefsCardDaily.Right - px, rWheelChk.Top, pal.Hairline);
            DrawGroupedSwitchRow(g, rWheelChk, Strings.WheelToggle(lang), null, settings.AllowWheelRoll, prefsHoveredId == 222, false);
            UiPaint.DrawInsetDivider(g, rPrefsCardDaily.Left + px, rPrefsCardDaily.Right - px, rTurboChk.Top, pal.Hairline);
            DrawGroupedSwitchRow(g, rTurboChk, Strings.TurboToggle(lang), null, settings.AllowTurboClick, prefsHoveredId == 223, false);
            UiPaint.DrawInsetDivider(g, rPrefsCardDaily.Left + px, rPrefsCardDaily.Right - px, rAutoStartChk.Top, pal.Hairline);
            DrawGroupedSwitchRow(g, rAutoStartChk, Strings.AutoStartToggle(lang), null, settings.AutoStart, prefsHoveredId == 224, false);
            UiPaint.DrawInsetDivider(g, rPrefsCardDaily.Left + px, rPrefsCardDaily.Right - px, rStealthChk.Top, pal.Hairline);
            string stealthTag = !settings.StealthCapture ? null : (stealthReady ?
                (lang == 1 ? "Requested" : "系统已接受") : (lang == 1 ? "Check support" : "部分窗口未生效"));
            DrawGroupedSwitchRow(g, rStealthChk, Strings.StealthToggle(lang), stealthTag, settings.StealthCapture, prefsHoveredId == 221, stealthReady);
        }

        void PaintHotkeyPreferences(Graphics g, int px, int lang)
        {
            UiPaint.FillSoftSurface(g, rPrefsCardHotkeys, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(lang == 1 ? "Global Hotkeys" : "全局快捷键", fSectionTitle, tb,
                    new RectangleF(rPrefsCardHotkeys.Left + px, rPrefsCardHotkeys.Top + S(16), rPrefsCardHotkeys.Width - S(210), S(24)), sfLeft);
            if (previousHotkeys != null)
                DrawGhostBtn(g, rHotkeyUndoBtn, lang == 1 ? "Undo" : "撤销", false, prefsHoveredId == 321);
            string hint = hotkeyNotice;
            if (hint.Length == 0)
                hint = recordingHotkey >= 0 ? I18n.T("按下新组合键，按 Backspace 停用，Esc 取消", "Press a shortcut · Backspace to disable · Esc to cancel") : I18n.T("点击一行改键，按 Backspace 停用，Esc 取消", "Click a row to edit · Backspace to disable · Esc to cancel");
            using (SolidBrush tx = new SolidBrush(hotkeyError ? pal.Danger : pal.SubText))
                g.DrawString(hint, fSmall, tx, new RectangleF(rPrefsCardHotkeys.Left + px, rPrefsCardHotkeys.Top + S(47), rPrefsCardHotkeys.Width - 2 * px, S(23)), sfLeft);
            DrawGhostBtn(g, rHotkeyResetBtn, lang == 1 ? "Reset" : "恢复默认", false, prefsHoveredId == 320);

            for (int i = 0; i < HotkeySet.Count; i++)
            {
                Rectangle row = rHotkeyRows[i];
                bool isRec = (recordingHotkey == i), hov = (prefsHoveredId == 300 + i);
                if (i != HotkeyOrder[0]) UiPaint.DrawInsetDivider(g, rPrefsCardHotkeys.Left + px, rPrefsCardHotkeys.Right - px, row.Top, pal.Hairline);
                if (hov && !isRec)
                {
                    Rectangle hiR = new Rectangle(row.Left - S(6), row.Top + S(3), row.Width + S(12), row.Height - S(6));
                    using (GraphicsPath hp = UiPaint.MakeRoundRect(hiR, S(8)))
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(14, pal.Text)))
                        g.FillPath(hb, hp);
                }
                using (SolidBrush tb = new SolidBrush(pal.Text))
                    g.DrawString(HotkeySet.ActionName(i, lang), fBody, tb, new RectangleF(row.Left + S(2), row.Top, Math.Max(S(64), rHotkeyBtns[i].Left - S(70) - row.Left), row.Height), sfLeft);

                HotkeyBinding binding = settings.Hotkeys.Bindings[i];
                if (!hotkeyOk[i] && binding.IsValid)
                {
                    using (SolidBrush cb = new SolidBrush(pal.Danger))
                        g.DrawString(lang == 1 ? "Conflict" : "被占用", fMicro, cb, new RectangleF(rHotkeyBtns[i].Left - S(62), row.Top, S(52), row.Height), sfRight);
                }
                else
                {
                    float dSz = S(6);
                    using (SolidBrush dot = new SolidBrush(binding.IsValid ? pal.Success : pal.Muted))
                        g.FillEllipse(dot, rHotkeyBtns[i].Left - S(20), row.Top + (row.Height - dSz) * 0.5f, dSz, dSz);
                }

                string keyText = isRec ? (lang == 1 ? "Press keys…" : "请按组合键…") : binding.IsValid ? binding.ToDisplayString() : "已停用";
                Font keyFont = isRec || !binding.IsValid ? fSmall : fShortcut;
                if (keyText.Length > 16 && g.MeasureString(keyText, keyFont).Width > rHotkeyBtns[i].Width - S(10))
                    keyText = keyText.Replace(" + ", "+");
                UiPaint.DrawKeycap(g, rHotkeyBtns[i], keyText, keyFont, pal, isRec);
            }
            UiPaint.DrawInsetDivider(g, rAltMiddle.Left, rAltMiddle.Right, rAltMiddle.Top, pal.Hairline);
            DrawGroupedSwitchRow(g, rAltMiddle, lang == 1 ? "Alt + Middle click to send to edge or recall" :
                I18n.T("Alt + 按下滚轮，跑回边缘或叫回", "Alt + middle click to dock or recall"), null, settings.AltMiddle, prefsHoveredId == 322, false);
            UiPaint.DrawInsetDivider(g, rHideFullscreen.Left, rHideFullscreen.Right, rHideFullscreen.Top, pal.Hairline);
            DrawGroupedSwitchRow(g, rHideFullscreen, lang == 1 ? "Hide pets in fullscreen apps" :
                I18n.T("全屏时自动隐藏该屏幕上的宠物", "Hide pets on full-screen displays"), null, settings.HideFullscreen, prefsHoveredId == 323, false);
            using (SolidBrush hintBrush = new SolidBrush(pal.SubText))
                g.DrawString(lang == 1 ? "Hold Alt and drag a pet to place it or send it to the edge." :
                    I18n.T("按住 Alt，用左键拖动宠物，松手停在原地，拖到屏幕两侧可送回边缘。", "Hold Alt and drag a pet. Drop to stay, or move it to a screen edge to dock."),
                    fSmall, hintBrush, new RectangleF(rAltMiddle.Left + S(2), rHideFullscreen.Bottom, rAltMiddle.Width - S(4), S(25)), sfLeft);
        }

        void PaintCustomTodoList(Graphics g)
        {
            if (rTodoListCard.Width <= 8 || rTodoListCard.Height <= 8) return;
            using (GraphicsPath gp = UiPaint.MakeRoundRect(rTodoListCard, S(10)))
            {
                using (SolidBrush bg = new SolidBrush(pal.SurfaceLift)) g.FillPath(bg, gp);
                using (Pen bp = new Pen(Color.FromArgb(145, pal.Hairline), 1.0f)) g.DrawPath(bp, gp);
            }

            if (displayedTodos.Count == 0)
            {
                using (SolidBrush eb = new SolidBrush(pal.Muted))
                    g.DrawString(I18n.T("在上方输入待办，或对助手说「待办，下午交稿」", "Add a to-do above or say “To-do: check the brief”."), fSmall, eb, rTodoListCard, sfCenterWrap);
                todoScroll.SetMetrics(Math.Max(1, rTodoListCard.Height - S(8)), 0, rTodoScrollTrack);
                return;
            }

            int rowH = TodoRowHeight;
            Rectangle innerVp = new Rectangle(rTodoListCard.Left + S(8), rTodoListCard.Top + S(4), rTodoListCard.Width - S(22), rTodoListCard.Height - S(8));
            todoScroll.SetRowMetrics(innerVp.Height, displayedTodos.Count * rowH, rTodoScrollTrack, rowH);

            GraphicsState saved = g.Save();
            g.SetClip(innerVp, CombineMode.Intersect);
            int off = todoScroll.OffsetPx;
            for (int idx = 0; idx < displayedTodos.Count; idx++)
            {
                int ry = innerVp.Top + idx * rowH - off;
                if (ry + rowH < innerVp.Top - S(4) || ry > innerVp.Bottom + S(4)) continue;
                DrawTodoRowCore(g, displayedTodos[idx], new Rectangle(innerVp.Left, ry, innerVp.Width, rowH), idx);
            }
            g.Restore(saved);
            DrawViewportEdgeFeather(g, innerVp, todoScroll, pal.SurfaceLift);
            PaintSurfaceScrollBar(g, rTodoScrollTrack, todoScroll, 155);
        }

        internal bool RouteTodoWheel(int delta)
        {
            if (!todoScroll.CanScroll) return false;
            if (todoScroll.OnWheel(delta))
            {
                WakeAnimTimer();
                prefsCanvas.Invalidate(rTodoListCard);
                return true;
            }
            return false;
        }

        void OnPrefsCanvasMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Point pt = e.Location;
            if (HandleHotkeyClick(pt)) return;
            if (e.Button == MouseButtons.Left && todoScroll.OnMouseDown(pt))
            {
                prefsCanvas.Capture = true;
                WakeAnimTimer();
                prefsCanvas.Invalidate(rTodoListCard);
                return;
            }
            if (rPrefsAdvToggle.Contains(pt))
            {
                SetPrefsAdvancedExpanded(!prefsAdvancedExpanded);
                return;
            }
            if (rTodoListCard.Contains(pt) && displayedTodos.Count > 0 && reminders != null)
            {
                int rowH = TodoRowHeight;
                int relY = pt.Y - (rTodoListCard.Top + S(4)) + todoScroll.OffsetPx;
                int idx = relY >= 0 ? (relY / rowH) : -1;
                if (idx >= 0 && idx < displayedTodos.Count)
                {
                    TodoItem item = displayedTodos[idx];
                    if (pt.X >= rTodoListCard.Right - S(42))
                    {
                        if (pt.X >= rTodoListCard.Right - S(14)) return;
                        if (TactileDialog.ShowConfirm(this, pal, uiScale, I18n.T("删除这条待办？", "Delete this to-do?"),
                            TruncateInline(item.Text, 100) + I18n.T("\n\n只移除本机待办，助手记忆里的记录会保留。", "\n\nThis removes only the local item. Your assistant's memory stays."),
                            I18n.T("删除待办", "Delete"), I18n.T("取消", "Cancel"), true)) reminders.RemoveTodo(item.Id);
                    }
                    else if (reminders.ToggleTodo(item.Id))
                    {
                        queuedDemo = "spin";
                        WakeAnimTimer();
                    }
                    prefsCanvas.Invalidate(rTodoListCard);
                    return;
                }
            }
            if (rSize0.Contains(pt) || rSize1.Contains(pt) || rSize2.Contains(pt))
            {
                settings.PlacedSize100 = 0;
                settings.SizeIndex = rSize0.Contains(pt) ? 0 : rSize1.Contains(pt) ? 1 : 2;
                NotifyChanged();
                prefsCanvas.Invalidate();
                return;
            }
            for (int i = 0; i < 5; i++)
            {
                if (rVolBtns[i].Contains(pt))
                {
                    settings.VolumeIndex = i;
                    NotifyChanged();
                    prefsCanvas.Invalidate();
                    if (i > 0) audio.Play("squeak");
                    return;
                }
            }
            for (int i = 0; i < 3; i++)
                if (rFollowModeBtns[i].Contains(pt))
                {
                    if (i == (int)PetFollowMode.EdgeOnly && RequestDockMainPet != null) RequestDockMainPet();
                    else if (i != settings.FollowMode)
                    {
                        settings.PlacedSize100 = 0;
                        settings.FollowMode = i;
                        NotifyChanged();
                    }
                    prefsCanvas.Invalidate();
                    return;
                }
            if (rDockSideBtns[0].Contains(pt)) { settings.DockOnLeft = false; NotifyChanged(); prefsCanvas.Invalidate(); return; }
            if (rDockSideBtns[1].Contains(pt)) { settings.DockOnLeft = true; NotifyChanged(); prefsCanvas.Invalidate(); return; }
            if (rDockScreenBtns[0].Contains(pt)) { settings.EdgeDockOnPrimary = false; NotifyChanged(); prefsCanvas.Invalidate(); return; }
            if (rDockScreenBtns[1].Contains(pt)) { settings.EdgeDockOnPrimary = true; NotifyChanged(); prefsCanvas.Invalidate(); return; }
            if (rMelonChk.Contains(pt)) { settings.AllowMelon = !settings.AllowMelon; NotifyChanged(); prefsCanvas.Invalidate(); return; }
            if (rWheelChk.Contains(pt)) { settings.AllowWheelRoll = !settings.AllowWheelRoll; NotifyChanged(); prefsCanvas.Invalidate(); return; }
            if (rTurboChk.Contains(pt)) { settings.AllowTurboClick = !settings.AllowTurboClick; NotifyChanged(); prefsCanvas.Invalidate(); return; }
            if (rAutoStartChk.Contains(pt)) { settings.AutoStart = !settings.AutoStart; NotifyChanged(); prefsCanvas.Invalidate(); return; }
            if (rStealthChk.Contains(pt))
            {
                settings.StealthCapture = !settings.StealthCapture;
                if (StealthCaptureChanged != null) StealthCaptureChanged();
                else NotifyChanged();
                prefsCanvas.Invalidate();
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                if (rThemeBtns[i].Contains(pt))
                {
                    settings.ThemeMode = i;
                    ApplyPaletteForMode(i);
                    NotifyChanged();
                    return;
                }
            }
        }

        void OnPrefsCanvasMouseUp(object sender, MouseEventArgs e)
        {
            if (todoScroll.IsDragging)
            {
                todoScroll.OnMouseUp(e.Location);
                prefsCanvas.Capture = false;
                WakeAnimTimer();
                prefsCanvas.Invalidate(rTodoListCard);
            }
        }

        void OnPrefsCanvasMouseMove(object sender, MouseEventArgs e)
        {
            Point pt = e.Location;
            if (todoScroll.IsDragging)
            {
                if (todoScroll.OnMouseMove(pt)) prefsCanvas.Invalidate(rTodoListCard);
                return;
            }
            if (todoScroll.OnMouseMove(pt))
            {
                WakeAnimTimer();
                prefsCanvas.Invalidate(rTodoListCard);
            }
            if (todoScroll.HitTestTrack(pt))
            {
                prefsCanvas.Cursor = Cursors.Hand;
                return;
            }
            int hit = -1;
            int newTodoIdx = -1;
            bool newTodoDel = false;
            if (rPrefsAdvToggle.Contains(pt)) hit = 270;
            else if (rTodoListCard.Contains(pt) && displayedTodos.Count > 0)
            {
                int rowH = TodoRowHeight;
                int relY = pt.Y - (rTodoListCard.Top + S(4)) + todoScroll.OffsetPx;
                int idx = relY >= 0 ? (relY / rowH) : -1;
                if (idx >= 0 && idx < displayedTodos.Count)
                {
                    newTodoIdx = idx;
                    newTodoDel = (pt.X >= rTodoListCard.Right - S(42));
                    hit = 280;
                }
            }
            else if (rSize0.Contains(pt)) hit = 200;
            else if (rSize1.Contains(pt)) hit = 201;
            else if (rSize2.Contains(pt)) hit = 202;
            else
            {
                for (int i = 0; i < 5; i++) if (rVolBtns[i].Contains(pt)) { hit = 210 + i; break; }
                if (hit == -1) for (int i = 0; i < 3; i++) if (rFollowModeBtns[i].Contains(pt)) { hit = 250 + i; break; }
                if (hit == -1 && rDockSideBtns[0].Contains(pt)) hit = 260;
                else if (hit == -1 && rDockSideBtns[1].Contains(pt)) hit = 261;
                else if (hit == -1 && rDockScreenBtns[0].Contains(pt)) hit = 265;
                else if (hit == -1 && rDockScreenBtns[1].Contains(pt)) hit = 266;
                else if (hit == -1 && rMelonChk.Contains(pt)) hit = 220;
                else if (hit == -1 && rStealthChk.Contains(pt)) hit = 221;
                else if (hit == -1 && rWheelChk.Contains(pt)) hit = 222;
                else if (hit == -1 && rTurboChk.Contains(pt)) hit = 223;
                else if (hit == -1 && rAutoStartChk.Contains(pt)) hit = 224;
                if (hit == -1) for (int i = 0; i < 3; i++) if (rThemeBtns[i].Contains(pt)) { hit = 240 + i; break; }
                if (hit == -1) for (int i = 0; i < HotkeySet.Count; i++) if (rHotkeyRows[i].Contains(pt)) { hit = 300 + i; break; }
                if (hit == -1 && rHotkeyResetBtn.Contains(pt)) hit = 320;
                if (hit == -1 && previousHotkeys != null && rHotkeyUndoBtn.Contains(pt)) hit = 321;
                if (hit == -1 && rAltMiddle.Contains(pt)) hit = 322;
                if (hit == -1 && rHideFullscreen.Contains(pt)) hit = 323;
            }
            if (hit != prefsHoveredId || newTodoIdx != todoHoveredIdx || newTodoDel != todoHoveredDel)
            {
                prefsHoveredId = hit;
                todoHoveredIdx = newTodoIdx;
                todoHoveredDel = newTodoDel;
                prefsCanvas.Cursor = hit != -1 ? Cursors.Hand : Cursors.Default;
                prefsCanvas.Invalidate();
            }
        }

        void DrawTodoRowCore(Graphics g, TodoItem t, Rectangle bounds, int index)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = UiFonts.Rendering;

            bool rowHov = (todoHoveredIdx == index);
            if (rowHov)
            {
                using (GraphicsPath hp = UiPaint.MakeRoundRect(new Rectangle(bounds.X + S(2), bounds.Y + S(2), bounds.Width - S(4), bounds.Height - S(4)), S(7)))
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(14, pal.Text)))
                    g.FillPath(hb, hp);
            }
            if (index > 0)
                UiPaint.DrawInsetDivider(g, bounds.Left + S(4), bounds.Right - S(4), bounds.Top, pal.Hairline);

            int boxSz = S(18);
            Rectangle box = new Rectangle(bounds.Left + S(6), bounds.Top + (bounds.Height - boxSz) / 2, boxSz, boxSz);
            using (GraphicsPath bp = UiPaint.MakeRoundRect(box, S(6)))
            {
                if (t.Done)
                {
                    using (SolidBrush ab = new SolidBrush(pal.Accent)) g.FillPath(ab, bp);
                    using (Pen chk = new Pen(Color.White, Math.Max(1.8f, 2.0f * uiScale)))
                    {
                        chk.StartCap = LineCap.Round; chk.EndCap = LineCap.Round;
                        g.DrawLine(chk, box.Left + boxSz * 0.24f, box.Top + boxSz * 0.52f, box.Left + boxSz * 0.44f, box.Top + boxSz * 0.74f);
                        g.DrawLine(chk, box.Left + boxSz * 0.44f, box.Top + boxSz * 0.74f, box.Left + boxSz * 0.78f, box.Top + boxSz * 0.28f);
                    }
                }
                else
                {
                    using (Pen pen = new Pen(pal.SubText, 1.25f)) g.DrawPath(pen, bp);
                }
            }

            Rectangle txtR = new Rectangle(box.Right + S(12), bounds.Top, bounds.Width - boxSz - S(48), bounds.Height);
            using (SolidBrush tb = new SolidBrush(t.Done ? pal.Muted : pal.Text))
                g.DrawString(t.Text, t.Done ? fBodyStrike : fBody, tb, txtR, sfLeft);

            Rectangle delR = new Rectangle(bounds.Right - S(26), bounds.Top, S(22), bounds.Height);
            using (SolidBrush db = new SolidBrush((rowHov && todoHoveredDel) ? pal.Danger : pal.Muted))
                g.DrawString("×", fSmall, db, delR, sfCenter);
        }

        // ==================== TAB 4 · 好友互联 (4-TIER LIVING A2A HUB) ====================

        void SetA2AStatus(string msg, bool isErr)
        {
            a2aStatusMsg = msg ?? "";
            a2aStatusIsErr = isErr;
            if (activeTab == 4 && Visible) Invalidate();
        }

        static string ShortFpDisplay(string fp)
        {
            if (string.IsNullOrWhiteSpace(fp)) return I18n.T("等待生成中", "Queued");
            string s = fp.Trim();
            return s.Length <= 22 ? s : (s.Substring(0, 19) + "…");
        }

        static string FriendlyLeaseStatus(DelegationLeaseDto l)
        {
            if (l == null) return I18n.T("处理中", "Working");
            string st = (l.ExecutionStatus ?? "").Trim().ToLowerInvariant();
            if (!l.Active && (st == "revoked" || st == "cancelled")) return I18n.T("已撤回", "Recalled");
            if (st == "completed" || st == "done") return I18n.T("已完成", "Done");
            if (st == "failed" || st == "rejected") return I18n.T("未完成", "Open");
            if (st == "running" || st == "accepted" || l.Active) return I18n.T("进行中", "In progress");
            return I18n.T("已结束", "Closed");
        }

        static string FriendlyHandoffStatus(string status)
        {
            string s = (status ?? "").Trim().ToLowerInvariant();
            if (s == "pending") return I18n.T("等你点头", "Review");
            if (s == "accepted" || s == "running") return I18n.T("干活中", "Active");
            if (s == "done" || s == "completed") return I18n.T("已完成", "Done");
            if (s == "rejected" || s == "declined") return I18n.T("已婉拒", "Declined");
            return string.IsNullOrEmpty(s) ? I18n.T("待处理", "Pending") : s;
        }

        void AddA2AHit(Rectangle rect, string action, string arg1, string arg2)
        {
            int hid = 50000 + a2aHitRegions.Count;
            a2aHitRegions.Add(new A2AHitRegion { Rect = rect, Action = action, Arg1 = arg1 ?? "", Arg2 = arg2 ?? "", HoverId = hid });
        }

        bool IsA2AHitHovered(int hitIndex)
        {
            // 滚动时列表序号可能变化，以绘制当下的按钮位置判断悬停。
            return hoverPoint.HasValue && activeDragScroll == null && rA2AViewport.Contains(hoverPoint.Value)
                && a2aHitRegions[hitIndex].Rect.Contains(hoverPoint.Value);
        }

        bool IsA2AHitPressed(int hitIndex)
        {
            return pressedId == (50000 + hitIndex) && IsA2AHitHovered(hitIndex);
        }

        // 画面和滚动范围共用同一组高度。双行条目的标题和说明各占一行。
        int TeamHeadingHeight { get { return S(76); } }
        int TeamToolsHeight { get { return S(46); } }
        int TeamLabelHeight { get { return S(32); } }
        int TeamRowStep { get { return S(50); } }
        int TeamDetailStep { get { return S(68); } }

        void RebuildA2ALayout()
        {
            a2aLayoutDirty = false;
            a2aHitRegions.Clear();
            int w = Math.Max(S(360), rA2AViewport.Width);
            int cardGap = S(24);
            int y = S(4);

            // Card 1 · 局域网好友团队
            int c1Top = y;
            a2aSectionY[0] = 0;
            int cy = c1Top + TeamHeadingHeight;
            cy += TeamToolsHeight;
            if (a2aTeam != null && !string.IsNullOrEmpty(a2aTeam.InviteCode) && a2aTeam.Kind == "cabinet")
                cy += S(48);
            int rosterCnt = (a2aTeam != null && a2aTeam.Roster != null) ? a2aTeam.Roster.Count : 0;
            cy += TeamLabelHeight + (rosterCnt == 0 ? S(32) : rosterCnt * TeamRowStep);
            int jrCnt = (a2aTeam != null && a2aTeam.JoinRequests != null) ? a2aTeam.JoinRequests.Count : 0;
            if (jrCnt > 0) cy += S(14) + TeamLabelHeight + jrCnt * TeamRowStep;
            int hoCnt = (a2aTeam != null && a2aTeam.Handoffs != null) ? Math.Min(6, a2aTeam.Handoffs.Count) : 0;
            cy += S(16) + TeamLabelHeight + (hoCnt == 0 ? S(32) : hoCnt * TeamDetailStep);
            rA2ACard1 = new Rectangle(S(2), c1Top, w - S(4), cy + S(14) - c1Top);

            // Card 2 · 多人跨账号协作板
            int c2Top = rA2ACard1.Bottom + cardGap;
            a2aSectionY[1] = Math.Max(0, c2Top - S(4));
            cy = c2Top + TeamHeadingHeight + TeamToolsHeight;
            cy += (a2aBoards.Count == 0 ? S(40) : (a2aBoards.Count * TeamRowStep + S(6)));
            if (a2aBoards.Count > 0)
            {
                int msgCnt = (a2aSelectedBoardDetail != null && a2aSelectedBoardDetail.Messages != null)
                    ? Math.Min(4, a2aSelectedBoardDetail.Messages.Count) : 0;
                cy += S(12) + S(32) + Math.Max(S(46), msgCnt * S(36) + S(16)) + S(12);
            }
            rA2ACard2 = new Rectangle(S(2), c2Top, w - S(4), cy + S(14) - c2Top);

            // Card 3 · 跨公网宠物名片（防伪加密委托）
            int c3Top = rA2ACard2.Bottom + cardGap;
            a2aSectionY[2] = Math.Max(0, c3Top - S(4));
            cy = c3Top + TeamHeadingHeight + S(48) + TeamToolsHeight;
            cy += TeamLabelHeight + (a2aPeers.Count == 0 ? S(36) : a2aPeers.Count * TeamDetailStep);
            cy += S(16) + TeamLabelHeight + (a2aLeases.Count == 0 ? S(36) : Math.Min(6, a2aLeases.Count) * TeamDetailStep);
            rA2ACard3 = new Rectangle(S(2), c3Top, w - S(4), cy + S(14) - c3Top);

            // Card 4 · 定时活、长期目标与网页接管
            int c4Top = rA2ACard3.Bottom + cardGap;
            a2aSectionY[3] = Math.Max(0, c4Top - S(4));
            cy = c4Top + TeamHeadingHeight + S(82);
            cy += TeamLabelHeight + (a2aGoals.Count == 0 ? S(34) : a2aGoals.Count * TeamDetailStep);
            cy += S(16) + TeamLabelHeight + (a2aRoutines.Count == 0 ? S(34) : a2aRoutines.Count * TeamRowStep);
            rA2ACard4 = new Rectangle(S(2), c4Top, w - S(4), cy + S(14) - c4Top);

            a2aContentHeight = rA2ACard4.Bottom + S(24);
            a2aScroll.SetMetrics(rA2AViewport.Height, a2aContentHeight, rA2AScrollTrack);
        }

        void PaintA2AWorkspace(Graphics g)
        {
            if (a2aLayoutDirty) RebuildA2ALayout();
            a2aHitRegions.Clear();

            DrawPageMark(g, rA2AViewport.Left);
            int colX = rA2AViewport.Left + S(60);
            int hdrW = Math.Max(S(200), rA2ARefreshBtn.Left - colX - S(12));

            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(I18n.T("好友互联", "Team"), fPageTitle, tb, new RectangleF(colX, S(18), hdrW, S(32)), sfLeft);
            string subLine = !string.IsNullOrWhiteSpace(a2aStatusMsg)
                ? a2aStatusMsg
                : I18n.T("与好友分工，查看协作进度和待确认的请求。", "Share work, check progress and review requests.");
            using (SolidBrush sb = new SolidBrush(a2aStatusIsErr ? pal.Danger : (!string.IsNullOrWhiteSpace(a2aStatusMsg) ? pal.Success : pal.SubText)))
                g.DrawString(subLine, fSmall, sb, new RectangleF(colX, S(52), hdrW, S(22)), sfLeft);

            DrawCeramicBtn(g, rA2ARefreshBtn, a2aRefreshing ? I18n.T("刷新中", "Loading") : I18n.T("刷新", "Refresh"), false, hoveredId == 4100, pressedId == 4100, true);

            a2aScroll.SetMetrics(rA2AViewport.Height, a2aContentHeight, rA2AScrollTrack);

            GraphicsState saved = g.Save();
            g.SetClip(rA2AViewport, CombineMode.Intersect);
            // 始终按当前可视区重建按钮，局部刷新也不会丢掉其他可见按钮。多留出卡片阴影。
            Rectangle visible = rA2AViewport;
            visible.Inflate(0, S(10));
            Rectangle c1 = TeamCardBounds(rA2ACard1);
            if (visible.IntersectsWith(c1)) PaintLocalTeam(g, c1);
            Rectangle c2 = TeamCardBounds(rA2ACard2);
            if (visible.IntersectsWith(c2)) PaintSharedBoards(g, c2);
            Rectangle c3 = TeamCardBounds(rA2ACard3);
            if (visible.IntersectsWith(c3)) PaintPetCards(g, c3);
            Rectangle c4 = TeamCardBounds(rA2ACard4);
            if (visible.IntersectsWith(c4)) PaintTeamTasks(g, c4);

            g.Restore(saved);
            DrawViewportEdgeFeather(g, rA2AViewport, a2aScroll, pal.WindowBg);
            a2aScroll.Paint(g, rA2AScrollTrack, pal, uiScale);
        }

        Rectangle TeamCardBounds(Rectangle card)
        {
            card.Offset(rA2AViewport.Left, rA2AViewport.Top - a2aScroll.OffsetPx);
            return card;
        }

        void PaintLocalTeam(Graphics g, Rectangle c1)
        {
            int px = S(22);
            UiPaint.FillSoftSurface(g, c1, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);
            int y = c1.Top + S(20);
            int iw = c1.Width - px * 2;
            string teamKind = a2aTeam != null ? (a2aTeam.Kind ?? "none") : "none";
            string teamBadge = teamKind == "cabinet"
                ? (I18n.T("我是队长", "Team lead") + (string.IsNullOrWhiteSpace(a2aTeam.TeamName) ? "" : (" · " + a2aTeam.TeamName)))
                : (teamKind == "member"
                    ? (I18n.T("已加入团队", "Joined") + (string.IsNullOrWhiteSpace(a2aTeam.TeamName) ? "" : (" · " + a2aTeam.TeamName)))
                    : I18n.T("未连线", "Offline"));
            Color teamBadgeCol = teamKind == "cabinet" ? pal.Success : (teamKind == "member" ? pal.Accent : pal.Muted);
            DrawA2ACardHeader(g, c1.Left + px, y, iw, I18n.T("局域网好友团队", "Local team"), I18n.T("同一局域网里的好友桌宠可以互相递活、探头打招呼", "Pets on the same network can share tasks and say hello."), teamBadge, teamBadgeCol);
            y = c1.Top + TeamHeadingHeight;

            int bx = c1.Left + px, bh = S(34);
            if (teamKind == "none")
            {
                Rectangle rCreate = new Rectangle(bx, y, S(148), bh);
                int hi = a2aHitRegions.Count; AddA2AHit(rCreate, "team.create", "", "");
                DrawPrimaryBtn(g, rCreate, I18n.T("建队并生成邀请码", "Create team"), IsA2AHitHovered(hi), IsA2AHitPressed(hi), true);

                Rectangle rJoin = new Rectangle(rCreate.Right + S(10), y, S(132), bh);
                hi = a2aHitRegions.Count; AddA2AHit(rJoin, "team.join", "", "");
                DrawCeramicBtn(g, rJoin, I18n.T("输入邀请码加入", "Join with code"), false, IsA2AHitHovered(hi), IsA2AHitPressed(hi), true);
            }
            else
            {
                if (teamKind == "cabinet")
                {
                    Rectangle rInv = new Rectangle(bx, y, S(112), bh);
                    int hi = a2aHitRegions.Count; AddA2AHit(rInv, "team.invite", "", "");
                    DrawPrimaryBtn(g, rInv, I18n.T("刷新邀请码", "New code"), IsA2AHitHovered(hi), IsA2AHitPressed(hi), true);
                    bx = rInv.Right + S(10);
                }
                Rectangle rMsg = new Rectangle(bx, y, S(128), bh);
                int hi2 = a2aHitRegions.Count; AddA2AHit(rMsg, "team.message", "", "");
                DrawCeramicBtn(g, rMsg, I18n.T("给好友宠发消息", "Message a pet"), false, IsA2AHitHovered(hi2), IsA2AHitPressed(hi2), true);

                if (teamKind == "member")
                {
                    Rectangle rLeave = new Rectangle(c1.Right - px - S(86), y, S(86), bh);
                    int hi3 = a2aHitRegions.Count; AddA2AHit(rLeave, "team.leave", "", "");
                    DrawCeramicBtn(g, rLeave, I18n.T("退出团队", "Leave team"), false, IsA2AHitHovered(hi3), IsA2AHitPressed(hi3), true);
                }
            }
            y += TeamToolsHeight;

            if (teamKind == "cabinet" && a2aTeam != null && !string.IsNullOrEmpty(a2aTeam.InviteCode))
            {
                Rectangle invBar = new Rectangle(c1.Left + px, y, iw, S(36));
                using (GraphicsPath gp = UiPaint.MakeRoundRect(invBar, S(8)))
                using (SolidBrush sb2 = new SolidBrush(pal.AccentSoft)) g.FillPath(sb2, gp);
                using (SolidBrush tb = new SolidBrush(pal.Text))
                    g.DrawString(I18n.T("当前邀请码：", "Invite code · ") + a2aTeam.InviteCode + I18n.T("（发给同局域网好友即可入队）", " (share on the same network)"), fSmall, tb,
                        new RectangleF(invBar.Left + S(10), invBar.Top, invBar.Width - S(90), invBar.Height), sfLeft);
                Rectangle rCopyInv = new Rectangle(invBar.Right - S(72), invBar.Top + S(4), S(66), S(28));
                int hi = a2aHitRegions.Count; AddA2AHit(rCopyInv, "copy.text", a2aTeam.InviteCode, I18n.T("已复制团队邀请码 ✓", "Team code copied ✓"));
                DrawCeramicBtn(g, rCopyInv, I18n.T("复制", "Copy"), true, IsA2AHitHovered(hi), IsA2AHitPressed(hi), true);
                y += S(48);
            }

            DrawA2ASubLabel(g, c1.Left + px, y, iw, I18n.T("在线好友桌宠", "Pets online"));
            y += TeamLabelHeight;
            if (a2aTeam == null || a2aTeam.Roster == null || a2aTeam.Roster.Count == 0)
            {
                using (SolidBrush mb = new SolidBrush(pal.Muted))
                    g.DrawString(I18n.T("还没有连线的好友桌宠，建队或输入邀请码即可把大家的桌宠连起来", "Create or join a team to see other pets here."), fSmall, mb, new RectangleF(c1.Left + px, y, iw, S(28)), sfLeft);
                y += S(32);
            }
            else
            {
                for (int i = 0; i < a2aTeam.Roster.Count; i++)
                {
                    TeamRosterItemDto peer = a2aTeam.Roster[i];
                    Rectangle row = new Rectangle(c1.Left + px, y, iw, TeamRowStep - S(6));
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(row, S(8)))
                    using (SolidBrush rb = new SolidBrush(pal.SurfaceLift)) g.FillPath(rb, gp);
                    float dsz = S(8);
                    using (SolidBrush db = new SolidBrush(peer.Busy ? pal.Accent : pal.Success))
                        g.FillEllipse(db, row.Left + S(12), row.Top + (row.Height - dsz) * 0.5f, dsz, dsz);
                    string pTitle = peer.Name + (peer.IsCabinet ? I18n.T("（队长）", " (lead)") : "") + (peer.Busy ? I18n.T(" · 忙碌中", " · Busy") : I18n.T(" · 空闲", " · Free"));
                    using (SolidBrush nb = new SolidBrush(pal.Text))
                        g.DrawString(pTitle, fBody, nb, new RectangleF(row.Left + S(28), row.Top, Math.Max(S(80), row.Width - S(262)), row.Height), sfLeft);
                    using (SolidBrush sb2 = new SolidBrush(pal.Muted))
                        g.DrawString(peer.Role ?? "", fMicro, sb2, new RectangleF(row.Right - S(222), row.Top, S(144), row.Height), sfRight);
                    Rectangle rPing = new Rectangle(row.Right - S(68), row.Top + S(7), S(62), S(30));
                    int hi = a2aHitRegions.Count; AddA2AHit(rPing, "team.message", peer.Name, "");
                    DrawCeramicBtn(g, rPing, I18n.T("发消息", "Chat"), false, IsA2AHitHovered(hi), IsA2AHitPressed(hi), true);
                    y += TeamRowStep;
                }
            }

            if (a2aTeam != null && a2aTeam.JoinRequests != null && a2aTeam.JoinRequests.Count > 0)
            {
                y += S(14);
                DrawA2ASubLabel(g, c1.Left + px, y, iw, I18n.T("待审批的入队申请", "Join requests"));
                y += TeamLabelHeight;
                for (int i = 0; i < a2aTeam.JoinRequests.Count; i++)
                {
                    TeamJoinReqDto req = a2aTeam.JoinRequests[i];
                    Rectangle row = new Rectangle(c1.Left + px, y, iw, TeamRowStep - S(6));
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(row, S(9)))
                    {
                        using (SolidBrush bg = new SolidBrush(Color.FromArgb(254, 246, 236))) g.FillPath(bg, gp);
                        using (Pen bp = new Pen(Color.FromArgb(234, 202, 168), 0.95f)) g.DrawPath(bp, gp);
                    }
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString(I18n.T("「", "") + req.Name + I18n.T("」申请加入你的好友团队", " wants to join your team"), fSmall, tb, new RectangleF(row.Left + S(12), row.Top, Math.Max(S(80), row.Width - S(176)), row.Height), sfLeft);
                    Rectangle rDec = new Rectangle(row.Right - S(66), row.Top + S(7), S(58), S(30));
                    Rectangle rAcc = new Rectangle(rDec.Left - S(8) - S(82), row.Top + S(7), S(82), S(30));
                    int hiA = a2aHitRegions.Count; AddA2AHit(rAcc, "team.admit", req.Id, "yes");
                    int hiD = a2aHitRegions.Count; AddA2AHit(rDec, "team.admit", req.Id, "no");
                    DrawPrimaryBtn(g, rAcc, I18n.T("允许入队", "Allow"), IsA2AHitHovered(hiA), IsA2AHitPressed(hiA), true);
                    DrawCeramicBtn(g, rDec, I18n.T("婉拒", "Decline"), false, IsA2AHitHovered(hiD), IsA2AHitPressed(hiD), true);
                    y += TeamRowStep;
                }
            }

            y += S(16);
            DrawA2ASubLabel(g, c1.Left + px, y, iw, I18n.T("跨机递活记录", "Shared work"));
            y += TeamLabelHeight;
            if (a2aTeam == null || a2aTeam.Handoffs == null || a2aTeam.Handoffs.Count == 0)
            {
                using (SolidBrush mb = new SolidBrush(pal.Muted))
                    g.DrawString(I18n.T("暂时还没有互相递活的单子，连上好友后就能一键把活交过去", "Connect to another pet to share a task."), fSmall, mb, new RectangleF(c1.Left + px, y, iw, S(28)), sfLeft);
                y += S(32);
            }
            else
            {
                int count = Math.Min(6, a2aTeam.Handoffs.Count);
                for (int i = 0; i < count; i++)
                {
                    TeamHandoffItemDto ho = a2aTeam.Handoffs[i];
                    bool canDecide = string.Equals(ho.Dir, "in", StringComparison.OrdinalIgnoreCase) && string.Equals(ho.Status, "pending", StringComparison.OrdinalIgnoreCase);
                    Rectangle row = new Rectangle(c1.Left + px, y, iw, TeamDetailStep - S(6));
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(row, S(9)))
                    {
                        using (SolidBrush bg = new SolidBrush(canDecide ? Color.FromArgb(254, 246, 236) : pal.SurfaceLift)) g.FillPath(bg, gp);
                        using (Pen bp = new Pen(canDecide ? Color.FromArgb(234, 202, 168) : Color.FromArgb(145, pal.Hairline), 0.9f)) g.DrawPath(bp, gp);
                    }
                    string dirTxt = string.Equals(ho.Dir, "in", StringComparison.OrdinalIgnoreCase) ? I18n.T("收到递活", "Received") : I18n.T("已递出", "Sent");
                    string headTxt = dirTxt + " · " + (string.IsNullOrWhiteSpace(ho.PeerName) ? I18n.T("好友宠", "Friend") : ho.PeerName) + I18n.T("（", " (") + FriendlyHandoffStatus(ho.Status) + I18n.T("）", ")");
                    int textRight = canDecide ? S(176) : S(16);
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString(headTxt, fNav, tb, new RectangleF(row.Left + S(12), row.Top + S(8), Math.Max(S(80), row.Width - textRight - S(12)), S(20)), sfLeft);
                    string detailTxt = !string.IsNullOrWhiteSpace(ho.Result) ? (ho.Text + " · " + ho.Result) : ho.Text;
                    using (SolidBrush sb2 = new SolidBrush(pal.SubText))
                        g.DrawString(detailTxt ?? "", fSmall, sb2, new RectangleF(row.Left + S(12), row.Top + S(34), Math.Max(S(80), row.Width - textRight - S(12)), S(18)), sfLeft);
                    if (canDecide)
                    {
                        Rectangle rDec = new Rectangle(row.Right - S(66), row.Top + S(16), S(58), S(30));
                        Rectangle rAcc = new Rectangle(rDec.Left - S(8) - S(82), row.Top + S(16), S(82), S(30));
                        int hiA = a2aHitRegions.Count; AddA2AHit(rAcc, "team.handoff", ho.Id, "accept");
                        int hiD = a2aHitRegions.Count; AddA2AHit(rDec, "team.handoff", ho.Id, "decline");
                        DrawPrimaryBtn(g, rAcc, I18n.T("接下这单", "Accept"), IsA2AHitHovered(hiA), IsA2AHitPressed(hiA), true);
                        DrawCeramicBtn(g, rDec, I18n.T("婉拒", "Decline"), false, IsA2AHitHovered(hiD), IsA2AHitPressed(hiD), true);
                    }
                    y += TeamDetailStep;
                }
            }
        }

        void PaintSharedBoards(Graphics g, Rectangle c2)
        {
            int px = S(22);
            int iw = c2.Width - px * 2, bh = S(34);
            UiPaint.FillSoftSurface(g, c2, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);
            int y = c2.Top + S(20);
            DrawA2ACardHeader(g, c2.Left + px, y, iw, I18n.T("多人跨账号协作板", "Shared boards"), I18n.T("多台电脑的桌宠共用一块公共看板，发一条消息大家同步看到", "A shared space for messages across accounts and computers."),
                a2aBoards.Count > 0 ? (a2aBoards.Count + I18n.T(" 块协作板", a2aBoards.Count == 1 ? " board" : " boards")) : I18n.T("暂未加入", "No boards"), a2aBoards.Count > 0 ? pal.Success : pal.Muted);
            y = c2.Top + TeamHeadingHeight;

            Rectangle rNewBd = new Rectangle(c2.Left + px, y, S(108), bh);
            int hiNb = a2aHitRegions.Count; AddA2AHit(rNewBd, "board.create", "", "");
            DrawPrimaryBtn(g, rNewBd, I18n.T("新建协作板", "New board"), IsA2AHitHovered(hiNb), IsA2AHitPressed(hiNb), true);

            Rectangle rJoinBd = new Rectangle(rNewBd.Right + S(10), y, S(108), bh);
            int hiJb = a2aHitRegions.Count; AddA2AHit(rJoinBd, "board.join", "", "");
            DrawCeramicBtn(g, rJoinBd, I18n.T("加入协作板", "Join board"), false, IsA2AHitHovered(hiJb), IsA2AHitPressed(hiJb), true);
            y += TeamToolsHeight;

            if (a2aBoards.Count == 0)
            {
                using (SolidBrush mb = new SolidBrush(pal.Muted))
                    g.DrawString(I18n.T("还没有加入任何协作板，点「新建协作板」即可生成邀请码发给同事", "Create a board to invite teammates."), fSmall, mb, new RectangleF(c2.Left + px, y, iw, S(30)), sfLeft);
            }
            else
            {
                for (int i = 0; i < a2aBoards.Count; i++)
                {
                    BoardSummaryDto bd = a2aBoards[i];
                    bool isSel = (bd.Id == a2aSelectedBoardId);
                    Rectangle row = new Rectangle(c2.Left + px, y, iw, TeamRowStep - S(6));
                    int hiSel = a2aHitRegions.Count; AddA2AHit(new Rectangle(row.Left, row.Top, Math.Max(S(100), row.Width - S(168)), row.Height), "board.select", bd.Id, "");
                    UiPaint.FillSoftSurface(g, row, S(9), isSel ? pal.AccentSoft : pal.SurfaceLift, pal.Hairline, pal.Accent, isSel, IsA2AHitHovered(hiSel));

                    string info = bd.Name + " · " + bd.Members + I18n.T(" 位成员", " members");
                    using (SolidBrush nb = new SolidBrush(pal.Text))
                        g.DrawString(info, isSel ? fNav : fSmall, nb, new RectangleF(row.Left + S(12), row.Top, Math.Max(S(80), row.Width - S(238)), row.Height), sfLeft);

                    if (bd.Unread > 0)
                    {
                        Rectangle ur = new Rectangle(row.Right - S(224), row.Top + S(12), S(56), S(20));
                        using (GraphicsPath up = UiPaint.MakeRoundRect(ur, S(10)))
                        using (SolidBrush ub = new SolidBrush(Color.FromArgb(228, 92, 74))) g.FillPath(ub, up);
                        using (SolidBrush ut = new SolidBrush(Color.White)) g.DrawString(bd.Unread + I18n.T(" 未读", " unread"), fMicro, ut, ur, sfCenter);
                    }

                    Rectangle rCopyBd = new Rectangle(row.Right - S(156), row.Top + S(7), S(90), S(30));
                    Rectangle rRoleOrLeave = new Rectangle(row.Right - S(60), row.Top + S(7), S(52), S(30));
                    int hiCi = a2aHitRegions.Count; AddA2AHit(rCopyBd, "board.invite", bd.Id, "");
                    DrawCeramicBtn(g, rCopyBd, I18n.T("复制邀请码", "Copy invite"), false, IsA2AHitHovered(hiCi), IsA2AHitPressed(hiCi), true);
                    bool isBoardOwner = string.Equals(bd.Role, "owner", StringComparison.OrdinalIgnoreCase);
                    if (isBoardOwner)
                    {
                        Rectangle ownerPill = new Rectangle(rRoleOrLeave.X, row.Top + S(11), rRoleOrLeave.Width, S(22));
                        using (GraphicsPath op = UiPaint.MakeRoundRect(ownerPill, S(11)))
                        {
                            using (SolidBrush ob = new SolidBrush(Color.FromArgb(24, pal.Success))) g.FillPath(ob, op);
                            using (Pen open = new Pen(Color.FromArgb(110, pal.Success), 0.9f)) g.DrawPath(open, op);
                        }
                        using (SolidBrush ot = new SolidBrush(pal.Success))
                            g.DrawString(I18n.T("板主", "Owner"), fMicro, ot, ownerPill, sfCenter);
                    }
                    else
                    {
                        int hiLb = a2aHitRegions.Count; AddA2AHit(rRoleOrLeave, "board.leave", bd.Id, bd.Name);
                        DrawCeramicBtn(g, rRoleOrLeave, I18n.T("退出", "Exit"), false, IsA2AHitHovered(hiLb), IsA2AHitPressed(hiLb), true);
                    }
                    y += TeamRowStep;
                }

                y += S(10);
                bool boardReady = a2aSelectedBoardDetail != null && a2aSelectedBoardDetail.Summary != null &&
                    a2aSelectedBoardDetail.Summary.Id == a2aSelectedBoardId;
                string selName = boardReady ? a2aSelectedBoardDetail.Summary.Name : boardLoading ? I18n.T("加载中…", "Loading…") : I18n.T("请刷新协作板", "Refresh the board.");
                DrawA2ASubLabel(g, c2.Left + px, y, iw - S(130), I18n.T("最新动态 · ", "Activity · ") + selName);
                Rectangle rPostBd = new Rectangle(c2.Right - px - S(126), y - S(2), S(126), S(26));
                if (boardReady)
                {
                    int hiPb = a2aHitRegions.Count; AddA2AHit(rPostBd, "board.post", a2aSelectedBoardId, selName);
                    DrawCeramicBtn(g, rPostBd, I18n.T("发消息到协作板", "Post message"), true, IsA2AHitHovered(hiPb), IsA2AHitPressed(hiPb), true);
                }
                y += S(30);

                List<BoardMessageDto> bMsgs = boardReady ? a2aSelectedBoardDetail.Messages : null;
                int showCnt = bMsgs != null ? Math.Min(4, bMsgs.Count) : 0;
                int wellH = Math.Max(S(46), showCnt * S(36) + S(16));
                Rectangle well = new Rectangle(c2.Left + px, y, iw, wellH);
                using (GraphicsPath wp = UiPaint.MakeRoundRect(well, S(10)))
                {
                    using (SolidBrush wb = new SolidBrush(Color.FromArgb(248, 247, 244))) g.FillPath(wb, wp);
                    using (Pen wpen = new Pen(Color.FromArgb(145, pal.Hairline), 0.9f)) g.DrawPath(wpen, wp);
                }
                if (showCnt == 0)
                {
                    using (SolidBrush mb = new SolidBrush(pal.Muted))
                        g.DrawString(boardReady ? I18n.T("还没有消息，点右上角发起讨论", "No messages yet. Start the discussion above.") : selName, fSmall, mb, well, sfCenter);
                }
                else
                {
                    int startIdx = Math.Max(0, bMsgs.Count - showCnt);
                    int my = well.Top + S(8);
                    for (int m = startIdx; m < bMsgs.Count; m++)
                    {
                        BoardMessageDto bm = bMsgs[m];
                        string line = (string.IsNullOrWhiteSpace(bm.AuthorName) ? I18n.T("成员", "Member") : bm.AuthorName) + I18n.T("：", " · ") + TruncateInline(bm.Text, 56);
                        using (SolidBrush tb = new SolidBrush(pal.Text))
                            g.DrawString(line, fSmall, tb, new RectangleF(well.Left + S(12), my, well.Width - S(72), S(26)), sfLeft);
                        using (SolidBrush ab = new SolidBrush(pal.Muted))
                            g.DrawString(FormatShortMessageTime(bm.At), fMicro, ab, new RectangleF(well.Right - S(58), my, S(48), S(26)), sfRight);
                        my += S(36);
                    }
                }
            }
        }

        void PaintPetCards(Graphics g, Rectangle c3)
        {
            int px = S(22);
            int iw = c3.Width - px * 2, bh = S(34);
            UiPaint.FillSoftSurface(g, c3, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);
            int y = c3.Top + S(20);
            DrawA2ACardHeader(g, c3.Left + px, y, iw, I18n.T("跨公网宠物名片", "Pet cards"), I18n.T("跨城市跨网络也能交换防伪名片，设好费用与时限把活安全加密委托给好友宠", "Exchange signed cards and set a budget and deadline for remote requests."),
                a2aLanListening ? (I18n.T("局域网监听中 :", "Listening on port ") + a2aLanPort) : I18n.T("防伪签名保护", "Signed cards"), a2aLanListening ? pal.Success : pal.SubText);
            y = c3.Top + TeamHeadingHeight;

            Rectangle idBar = new Rectangle(c3.Left + px, y, iw, S(36));
            using (GraphicsPath gp = UiPaint.MakeRoundRect(idBar, S(9)))
            using (SolidBrush ib = new SolidBrush(pal.SurfaceLift)) g.FillPath(ib, gp);
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(I18n.T("我的防伪名片指纹：", "My card fingerprint · ") + ShortFpDisplay(a2aIdentity != null ? a2aIdentity.Fingerprint : ""), fSmall, tb,
                    new RectangleF(idBar.Left + S(12), idBar.Top, Math.Max(S(100), idBar.Width - S(164)), idBar.Height), sfLeft);
            Rectangle rCopyCard = new Rectangle(idBar.Right - S(148), idBar.Top + S(3), S(140), S(30));
            int hiCc = a2aHitRegions.Count; AddA2AHit(rCopyCard, "deleg.copycard", "", "");
            DrawCeramicBtn(g, rCopyCard, I18n.T("复制我的宠物名片", "Copy my card"), true, IsA2AHitHovered(hiCc), IsA2AHitPressed(hiCc), true);
            y += S(48);

            Rectangle rPinCard = new Rectangle(c3.Left + px, y, S(126), bh);
            int hiPc = a2aHitRegions.Count; AddA2AHit(rPinCard, "deleg.pin", "", "");
            DrawPrimaryBtn(g, rPinCard, I18n.T("贴入好友名片", "Paste card"), IsA2AHitHovered(hiPc), IsA2AHitPressed(hiPc), true);

            Rectangle rLanBtn = new Rectangle(rPinCard.Right + S(10), y, S(168), bh);
            int hiLan = a2aHitRegions.Count; AddA2AHit(rLanBtn, "deleg.lan", "", "");
            DrawCeramicBtn(g, rLanBtn, a2aLanListening ? I18n.T("局域网监听：已开启", "LAN listening · On") : I18n.T("局域网监听：已关闭", "LAN listening · Off"), a2aLanListening, IsA2AHitHovered(hiLan), IsA2AHitPressed(hiLan), true);
            y += TeamToolsHeight;

            DrawA2ASubLabel(g, c3.Left + px, y, iw, I18n.T("已收藏的好友宠物名片", "Saved pet cards"));
            y += TeamLabelHeight;
            if (a2aPeers.Count == 0)
            {
                using (SolidBrush mb = new SolidBrush(pal.Muted))
                    g.DrawString(I18n.T("还没有收藏好友名片，点「贴入好友名片」即可添加信任的好友桌宠", "Choose Paste card to add a trusted pet."), fSmall, mb, new RectangleF(c3.Left + px, y, iw, S(30)), sfLeft);
                y += S(36);
            }
            else
            {
                for (int i = 0; i < a2aPeers.Count; i++)
                {
                    DelegationPeerDto p = a2aPeers[i];
                    Rectangle row = new Rectangle(c3.Left + px, y, iw, TeamDetailStep - S(6));
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(row, S(9)))
                    using (SolidBrush bg = new SolidBrush(pal.SurfaceLift)) g.FillPath(bg, gp);
                    string nm = string.IsNullOrWhiteSpace(p.DisplayName) ? ShortFpDisplay(p.Fingerprint) : p.DisplayName;
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString(nm, fNav, tb, new RectangleF(row.Left + S(12), row.Top + S(8), Math.Max(S(80), row.Width - S(196)), S(20)), sfLeft);
                    string sub = !string.IsNullOrWhiteSpace(p.Note) ? p.Note : (I18n.T("防伪号：", "ID · ") + ShortFpDisplay(p.Fingerprint));
                    using (SolidBrush sb2 = new SolidBrush(pal.Muted))
                        g.DrawString(sub, fMicro, sb2, new RectangleF(row.Left + S(12), row.Top + S(34), Math.Max(S(80), row.Width - S(196)), S(20)), sfLeft);

                    Rectangle rUnpin = new Rectangle(row.Right - S(60), row.Top + S(16), S(52), S(30));
                    Rectangle rSendD = new Rectangle(rUnpin.Left - S(6) - S(104), row.Top + S(16), S(104), S(30));
                    int hiSd = a2aHitRegions.Count; AddA2AHit(rSendD, "deleg.send", p.Fingerprint, nm);
                    int hiUp = a2aHitRegions.Count; AddA2AHit(rUnpin, "deleg.unpin", p.Fingerprint, nm);
                    DrawPrimaryBtn(g, rSendD, I18n.T("发起加密委托", "Send request"), IsA2AHitHovered(hiSd), IsA2AHitPressed(hiSd), true);
                    DrawGhostBtn(g, rUnpin, I18n.T("移除", "Remove"), false, IsA2AHitHovered(hiUp));
                    y += TeamDetailStep;
                }
            }

            y += S(16);
            DrawA2ASubLabel(g, c3.Left + px, y, iw - S(100), I18n.T("进行中与已完成的加密委托", "Encrypted requests"));
            Rectangle rChkLease = new Rectangle(c3.Right - px - S(86), y - S(2), S(86), S(24));
            int hiCl = a2aHitRegions.Count; AddA2AHit(rChkLease, "deleg.check", "", "");
            DrawCeramicBtn(g, rChkLease, I18n.T("刷新回执", "Refresh"), false, IsA2AHitHovered(hiCl), IsA2AHitPressed(hiCl), true);
            y += TeamLabelHeight;
            if (a2aLeases.Count == 0)
            {
                using (SolidBrush mb = new SolidBrush(pal.Muted))
                    g.DrawString(I18n.T("暂无进行中或历史加密委托记录", "No encrypted requests yet."), fSmall, mb, new RectangleF(c3.Left + px, y, iw, S(30)), sfLeft);
            }
            else
            {
                int lCnt = Math.Min(6, a2aLeases.Count);
                for (int i = 0; i < lCnt; i++)
                {
                    DelegationLeaseDto l = a2aLeases[i];
                    Rectangle row = new Rectangle(c3.Left + px, y, iw, TeamDetailStep - S(6));
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(row, S(9)))
                    {
                        using (SolidBrush bg = new SolidBrush(l.Active ? Color.FromArgb(254, 247, 238) : pal.SurfaceLift)) g.FillPath(bg, gp);
                        using (Pen bp = new Pen(l.Active ? Color.FromArgb(232, 200, 168) : Color.FromArgb(145, pal.Hairline), 0.9f)) g.DrawPath(bp, gp);
                    }
                    string roleTag = l.Role == "requester" ? I18n.T("我发出的", "Sent") : I18n.T("我收到的", "Received");
                    string lHead = roleTag + " · " + (string.IsNullOrWhiteSpace(l.PeerName) ? ShortFpDisplay(l.PeerFingerprint) : l.PeerName)
                        + " · " + FriendlyLeaseStatus(l) + string.Format(I18n.T("（限额 ¥{0:0.##}）", " (cap ¥{0:0.##})"), l.MaxSpendYuan);
                    int rightRes = l.Active ? S(96) : S(16);
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString(lHead, fSmall, tb, new RectangleF(row.Left + S(12), row.Top + S(8), Math.Max(S(80), row.Width - rightRes - S(12)), S(20)), sfLeft);
                    string lSub = !string.IsNullOrWhiteSpace(l.ReceiptSummary) ? (I18n.T("回执：", "Receipt · ") + l.ReceiptSummary) : (l.Objective ?? "");
                    using (SolidBrush sb2 = new SolidBrush(pal.SubText))
                        g.DrawString(lSub, fMicro, sb2, new RectangleF(row.Left + S(12), row.Top + S(34), Math.Max(S(80), row.Width - rightRes - S(12)), S(18)), sfLeft);
                    if (l.Active)
                    {
                        Rectangle rRev = new Rectangle(row.Right - S(86), row.Top + S(16), S(78), S(30));
                        int hiRv = a2aHitRegions.Count; AddA2AHit(rRev, "deleg.revoke", l.Id, "");
                        DrawCeramicBtn(g, rRev, I18n.T("5秒撤回", "Recall"), true, IsA2AHitHovered(hiRv), IsA2AHitPressed(hiRv), true);
                    }
                    y += TeamDetailStep;
                }
            }
        }

        void PaintTeamTasks(Graphics g, Rectangle c4)
        {
            int px = S(22);
            int iw = c4.Width - px * 2, bh = S(34);
            UiPaint.FillSoftSurface(g, c4, S(14), pal.Surface, pal.Hairline, pal.Accent, false, false);
            int y = c4.Top + S(20);
            DrawA2ACardHeader(g, c4.Left + px, y, iw - S(168), I18n.T("定时活、长期目标与网页接管", "Schedules, goals & browser"), I18n.T("管好桌宠的长期盯盘目标、定时例行活以及浏览器自动填表权限", "Manage long-term goals, scheduled tasks and browser access."), "", pal.Muted);
            Rectangle rWebBtn = new Rectangle(c4.Right - px - S(160), y + S(2), S(160), S(30));
            int hiWb = a2aHitRegions.Count; AddA2AHit(rWebBtn, "workbench.open", "", "");
            DrawCeramicBtn(g, rWebBtn, I18n.T("在网页看完整高级台账", "HiveNex (Chinese)"), false, IsA2AHitHovered(hiWb), IsA2AHitPressed(hiWb), true);
            y = c4.Top + TeamHeadingHeight;

            bool brOn = (a2aBrowser != null && a2aBrowser.Enabled);
            Rectangle brRow = new Rectangle(c4.Left + px, y, iw, S(66));
            int hiBr = a2aHitRegions.Count; AddA2AHit(brRow, "browser.toggle", "", "");
            UiPaint.FillSoftSurface(g, brRow, S(10), brOn ? Color.FromArgb(244, 250, 246) : pal.SurfaceLift, pal.Hairline, pal.Success, brOn, IsA2AHitHovered(hiBr));
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(I18n.T("浏览器自动操作开关（解锁「自媒体发布总管」多平台填表）", "Browser automation for filling in forms"), fNav, tb, new RectangleF(brRow.Left + S(14), brRow.Top + S(9), Math.Max(S(100), brRow.Width - S(82)), S(21)), sfLeft);
            string brSub = brOn
                ? (I18n.T("已开启 · 遇到登录或最终发布仍会先弹窗等你接管", "On · You take over for login and final publishing.") + (a2aBrowser.AllowedHosts.Count > 0 ? (I18n.T(" · 已放行 ", " · Allowed ") + a2aBrowser.AllowedHosts.Count + I18n.T(" 个网站", " sites")) : ""))
                : I18n.T("当前已关闭 · 打开后可让桌宠在受控浏览器里帮你自动填表发草稿", "Off · Enable to let your pet prepare forms and drafts in a managed browser.");
            using (SolidBrush sb2 = new SolidBrush(pal.SubText))
                g.DrawString(brSub, fMicro, sb2, new RectangleF(brRow.Left + S(14), brRow.Top + S(36), Math.Max(S(100), brRow.Width - S(82)), S(18)), sfLeft);
            DrawTogglePill(g, brRow.Right - S(56), brRow.Top + (brRow.Height - S(22)) / 2, brOn);
            y += S(82);

            string goalHdr = a2aGoalsBudgetYuan > 0
                ? string.Format(I18n.T("长期目标（未结束目标累计使用 ¥{0:0.00} / ¥{1:0.00}）", "Goals · Open budgets ¥{0:0.00} / ¥{1:0.00}"), a2aGoalsUsedYuan, a2aGoalsBudgetYuan)
                : I18n.T("长期目标", "Long-term goals");
            DrawA2ASubLabel(g, c4.Left + px, y, iw, goalHdr);
            y += TeamLabelHeight;
            if (a2aGoals.Count == 0)
            {
                using (SolidBrush mb = new SolidBrush(pal.Muted))
                    g.DrawString(I18n.T("暂无长期目标，直接告诉桌宠“每周帮我追踪……”就会自动登记在这里", "No goals yet. Ask your assistant to track a project."), fSmall, mb, new RectangleF(c4.Left + px, y, iw, S(28)), sfLeft);
                y += S(34);
            }
            else
            {
                for (int i = 0; i < a2aGoals.Count; i++)
                {
                    GoalItemDto gl = a2aGoals[i];
                    bool isRunning = gl.Status == "active";
                    bool canResume = gl.Status == "blocked" || gl.Status == "over_budget";
                    Rectangle row = new Rectangle(c4.Left + px, y, iw, TeamDetailStep - S(6));
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(row, S(9)))
                    using (SolidBrush bg = new SolidBrush(pal.SurfaceLift)) g.FillPath(bg, gp);
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString(gl.Title ?? I18n.T("长期目标", "Long-term goals"), fSmall, tb, new RectangleF(row.Left + S(12), row.Top + S(8), Math.Max(S(80), row.Width - S(100)), S(20)), sfLeft);
                    string state = gl.Status == "stopped" ? I18n.T("已终止", "Ended") : gl.Status == "done" ? I18n.T("已完成", "Done") :
                        isRunning ? I18n.T("进行中", "In progress") : gl.Status == "over_budget" ? I18n.T("预算不足", "Low budget") :
                        gl.Status == "blocked" ? I18n.T("需要处理", "Needs attention") : (string.IsNullOrEmpty(gl.StatusText) ? I18n.T("状态待刷新", "Refresh") : gl.StatusText);
                    string gSub = state
                        + (string.IsNullOrWhiteSpace(gl.ScheduleText) ? "" : (" · " + gl.ScheduleText))
                        + string.Format(I18n.T(" · 已用 ¥{0:0.00}", " · Spent ¥{0:0.00}"), gl.SpentYuan);
                    using (SolidBrush sb2 = new SolidBrush(isRunning ? pal.Success : pal.Muted))
                        g.DrawString(gSub, fMicro, sb2, new RectangleF(row.Left + S(12), row.Top + S(34), Math.Max(S(80), row.Width - S(100)), S(20)), sfLeft);

                    Rectangle rTog = new Rectangle(row.Right - S(74), row.Top + S(16), S(66), S(30));
                    if (isRunning || canResume)
                    {
                        int hiGl = a2aHitRegions.Count;
                        AddA2AHit(rTog, "goal.toggle", gl.Id, isRunning ? "stop" : "resume");
                        DrawCeramicBtn(g, rTog, isRunning ? I18n.T("终止…", "End…") : I18n.T("继续", "Resume"), canResume, IsA2AHitHovered(hiGl), IsA2AHitPressed(hiGl), true);
                    }
                    y += TeamDetailStep;
                }
            }

            y += S(16);
            DrawA2ASubLabel(g, c4.Left + px, y, iw - S(112), I18n.T("自动任务", "Scheduled tasks"));
            Rectangle manageTasks = new Rectangle(c4.Left + px + iw - S(94), y - S(3), S(94), S(30));
            int manageHit = a2aHitRegions.Count;
            AddA2AHit(manageTasks, "routine.manage", "", "");
            DrawCeramicBtn(g, manageTasks, I18n.T("管理任务", "Manage"), false, IsA2AHitHovered(manageHit), IsA2AHitPressed(manageHit), false);
            y += TeamLabelHeight;
            if (a2aRoutines.Count == 0)
            {
                using (SolidBrush mb = new SolidBrush(pal.Muted))
                    g.DrawString(I18n.T("试着输入“每周五下午五点帮我整理周报”，核对后再保存", "Try “Every Friday at 5 pm write a weekly report” and review the plan."), fSmall, mb, new RectangleF(c4.Left + px, y, iw, S(28)), sfLeft);
            }
            else
            {
                for (int i = 0; i < a2aRoutines.Count; i++)
                {
                    RoutineItemDto rt = a2aRoutines[i];
                    Rectangle row = new Rectangle(c4.Left + px, y, iw, TeamRowStep - S(6));
                    using (GraphicsPath gp = UiPaint.MakeRoundRect(row, S(9)))
                    using (SolidBrush bg = new SolidBrush(pal.SurfaceLift)) g.FillPath(bg, gp);
                    using (SolidBrush tb = new SolidBrush(pal.Text))
                        g.DrawString(rt.Title ?? I18n.T("定时任务", "Schedules"), fSmall, tb, new RectangleF(row.Left + S(12), row.Top, Math.Max(S(80), row.Width - S(210)), row.Height), sfLeft);
                    using (SolidBrush sb2 = new SolidBrush(pal.Muted))
                        g.DrawString(rt.ScheduleText ?? "", fMicro, sb2, new RectangleF(row.Right - S(194), row.Top, S(118), row.Height), sfRight);
                    Rectangle rDel = new Rectangle(row.Right - S(68), row.Top + S(7), S(60), S(30));
                    int hiRt = a2aHitRegions.Count; AddA2AHit(rDel, "routine.remove", rt.Id, rt.Title);
                    DrawCeramicBtn(g, rDel, I18n.T("删除", "Delete"), false, IsA2AHitHovered(hiRt), IsA2AHitPressed(hiRt), true);
                    y += TeamRowStep;
                }
            }
        }

        void DrawA2ACardHeader(Graphics g, int x, int y, int w, string title, string sub, string badge, Color badgeCol)
        {
            int titleW = w;
            if (!string.IsNullOrEmpty(badge))
            {
                int bw = Math.Max(S(68), (int)Math.Ceiling(g.MeasureString(badge, fMicro).Width) + S(20));
                Rectangle br = new Rectangle(x + w - bw, y + S(2), bw, S(22));
                using (GraphicsPath bp = UiPaint.MakeRoundRect(br, S(11)))
                using (SolidBrush bbg = new SolidBrush(Color.FromArgb(26, badgeCol))) g.FillPath(bbg, bp);
                using (SolidBrush bfg = new SolidBrush(badgeCol)) g.DrawString(badge, fMicro, bfg, br, sfCenter);
                titleW = Math.Max(S(80), w - bw - S(10));
            }
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(title, fSectionTitle, tb, new RectangleF(x, y, titleW, S(24)), sfLeft);
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(sub, fSmall, sb, new RectangleF(x, y + S(28), w, S(21)), sfLeft);
        }

        void DrawA2ASubLabel(Graphics g, int x, int y, int w, string label)
        {
            using (SolidBrush sb = new SolidBrush(pal.SubText))
                g.DrawString(label, fNav, sb, new RectangleF(x, y, w, S(22)), sfLeft);
        }

        bool ShowA2AInputModal(string title, string sub, string label1, string ph1, string init1, bool multi1, string label2, string ph2, string init2, string okLabel, out string val1, out string val2)
        {
            val1 = ""; val2 = "";
            bool wasTop = TopMost;
            try
            {
                TopMost = false;
                using (TactileInputModal dlg = new TactileInputModal(pal, Math.Max(uiScale, realDpi), title, sub, label1, ph1, init1, multi1, true, label2, ph2, init2, okLabel))
                {
                    dlg.ShowModal(this);
                    if (!dlg.Confirmed) return false;
                    val1 = dlg.Value1;
                    val2 = dlg.Value2;
                    return true;
                }
            }
            finally { TopMost = wasTop; }
        }

        bool ShowA2AConfirm(string title, string msg, string okLabel, bool isDanger)
        {
            bool wasTop = TopMost;
            try
            {
                TopMost = false;
                return TactileDialog.ShowConfirm(this, pal, Math.Max(uiScale, realDpi), title, msg, okLabel, I18n.T("取消", "Cancel"), isDanger);
            }
            finally { TopMost = wasTop; }
        }

        bool HandleA2AMouseDown(Point pt)
        {
            if (rA2ARefreshBtn.Contains(pt))
            {
                RefreshA2AState();
                SetA2AStatus(I18n.T("正在刷新好友互联状态...", "Refreshing team…"), false);
                return true;
            }
            for (int i = 0; i < 4; i++)
            {
                if (rA2AJumpBtns[i].Contains(pt))
                {
                    ScrollA2AToSection(i, true);
                    return true;
                }
            }
            if (rA2AViewport.Contains(pt))
            {
                for (int i = 0; i < a2aHitRegions.Count; i++)
                {
                    if (a2aHitRegions[i].Rect.Contains(pt))
                    {
                        ExecuteA2AAction(a2aHitRegions[i].Action, a2aHitRegions[i].Arg1, a2aHitRegions[i].Arg2);
                        return true;
                    }
                }
            }
            return false;
        }

        void LoadSelectedBoard(string boardId, bool markRead)
        {
            int request = ++boardDetailRequest;
            boardLoading = true;
            if (a2aSelectedBoardDetail != null && a2aSelectedBoardDetail.Summary.Id != boardId)
                a2aSelectedBoardDetail = null;
            a2aLayoutDirty = true;
            Invalidate();
            hiveEngine.GetBoardDetailAsync(boardId, delegate(BoardDetailDto detail)
            {
                RunOnUi(delegate
                {
                    if (request != boardDetailRequest || a2aSelectedBoardId != boardId) return;
                    boardLoading = false;
                    a2aLayoutDirty = true;
                    if (detail == null || detail.Summary == null || detail.Summary.Id != boardId)
                    {
                        a2aSelectedBoardDetail = null;
                        SetA2AStatus(I18n.T("协作板加载失败，请刷新后重试", "Could not load the board. Refresh to retry."), true);
                        Invalidate();
                        return;
                    }
                    a2aSelectedBoardDetail = detail;
                    Invalidate();
                    if (!markRead || !Visible || activeTab != 4 || detail.Summary.Unread <= 0) return;
                    int last = detail.Summary.LastSeq;
                    hiveEngine.MarkBoardReadAsync(boardId, last, delegate(bool ok, string error)
                    {
                        RunOnUi(delegate
                        {
                            if (!ok) { SetA2AStatus(I18n.T("已读状态更新失败 · ", "Could not mark as read · ") + error, true); return; }
                            foreach (BoardSummaryDto row in a2aBoards)
                                if (row.Id == boardId && row.LastSeq <= last) row.Unread = 0;
                            detail.Summary.Unread = 0;
                            Invalidate();
                        });
                    });
                });
            });
        }

        void ExecuteA2AAction(string action, string arg1, string arg2)
        {
            bool live = (hiveEngine != null && hiveEngine.IsReady);

            if (action == "copy.text")
            {
                if (TryCopyTextToClipboard(arg1)) SetA2AStatus(string.IsNullOrEmpty(arg2) ? I18n.T("已复制到剪贴板 ✓", "Copied ✓") : arg2, false);
                return;
            }
            if (action == "workbench.open")
            {
                if (RequestOpenWorkbench != null) RequestOpenWorkbench();
                else if (hiveEngine != null) hiveEngine.OpenFullWorkbench();
                else SetA2AStatus(I18n.T("正常启动桌宠后可打开完整网页台账", "Open the web dashboard from the running app."), false);
                return;
            }
            if (hiveEngine != null && !live)
            {
                SetA2AStatus(I18n.T("助理还在连接，操作未执行。请连接后重试。", "Still connecting. Nothing was run. Try again once connected."), true);
                return;
            }
            if (action == "team.create" || action == "team.invite")
            {
                if (!live)
                {
                    a2aTeam.Kind = "cabinet";
                    if (string.IsNullOrEmpty(a2aTeam.TeamName)) a2aTeam.TeamName = I18n.T("我的好友团队", "My team");
                    a2aTeam.InviteCode = "CAPY-" + DateTime.Now.ToString("mmss");
                    TryCopyTextToClipboard(a2aTeam.InviteCode);
                    a2aLayoutDirty = true;
                    SetA2AStatus(I18n.T("预览模式：已生成并复制邀请码 ", "Preview · Code copied ") + a2aTeam.InviteCode + " ✓", false);
                    return;
                }
                if (a2aTeam != null && a2aTeam.Kind == "cabinet")
                {
                    SetA2AStatus(I18n.T("正在生成新邀请码...", "Generating invite code…"), false);
                    hiveEngine.CreateTeamInviteAsync("trusted", delegate(bool ok, string err, TeamStateDto ts)
                    {
                        RunOnUi(delegate
                        {
                            if (ok && ts != null)
                            {
                                a2aTeam = ts;
                                if (!string.IsNullOrEmpty(ts.InviteCode)) TryCopyTextToClipboard(ts.InviteCode);
                                a2aLayoutDirty = true;
                                SetA2AStatus(I18n.T("已生成并复制团队邀请码：", "Team code copied · ") + (ts.InviteCode ?? "") + " ✓", false);
                            }
                            else SetA2AStatus(I18n.T("生成邀请码失败：", "Could not create a code ·  ") + (err ?? I18n.T("请稍后再试", "Try again later.")), true);
                        });
                    });
                }
                else
                {
                    string teamName, unused;
                    if (!ShowA2AInputModal(I18n.T("建立局域网好友团队", "Create a local team"), I18n.T("建队后会自动生成邀请码，同局域网好友填码即可互连桌宠", "Create a code for others on your network to connect their pets."), I18n.T("给团队起个名字", "Team name"), I18n.T("例如：晨光协作组", "e.g. Sunrise"), I18n.T("我的好友团队", "My team"), false, null, null, null, I18n.T("建队并生成邀请码", "Create team"), out teamName, out unused))
                        return;
                    SetA2AStatus(I18n.T("正在建队并生成邀请码...", "Creating a team and code…"), false);
                    hiveEngine.OpenTeamAsync(teamName, delegate(bool ok, string err, TeamStateDto ts)
                    {
                        RunOnUi(delegate
                        {
                            if (!ok) { SetA2AStatus(I18n.T("建队未成功：", "Could not create team · ") + (err ?? I18n.T("请稍后再试", "Try again later.")), true); return; }
                            if (ts != null) a2aTeam = ts;
                            hiveEngine.CreateTeamInviteAsync("trusted", delegate(bool ok2, string err2, TeamStateDto ts2)
                            {
                                RunOnUi(delegate
                                {
                                    if (ok2 && ts2 != null)
                                    {
                                        a2aTeam = ts2;
                                        if (!string.IsNullOrEmpty(ts2.InviteCode)) TryCopyTextToClipboard(ts2.InviteCode);
                                        a2aLayoutDirty = true;
                                        SetA2AStatus(I18n.T("建队成功！已复制邀请码：", "Team created. Code copied · ") + (ts2.InviteCode ?? "") + " ✓", false);
                                    }
                                    else SetA2AStatus(I18n.T("已建队，但生成邀请码失败：", "Team created. Invite failed · ") + (err2 ?? ""), true);
                                });
                            });
                        });
                    });
                }
                return;
            }
            if (action == "team.join")
            {
                string code, myName;
                if (!ShowA2AInputModal(I18n.T("加入好友的局域网团队", "Join a local team"), I18n.T("输入队长发给你的邀请码，队长点一下允许即可连线", "Enter the invite code. Your team lead will approve the request."), I18n.T("团队邀请码", "Invite code"), I18n.T("粘贴队长发来的邀请码", "Paste the code from your team lead"), "", false, I18n.T("我的称呼（选填）", "Display name (optional)"), I18n.T("例如：小林的桌宠", "e.g. Lin's pet"), Environment.UserName, I18n.T("申请加入", "Request access"), out code, out myName))
                    return;
                if (!live) { a2aTeam.Kind = "member"; a2aTeam.TeamName = I18n.T("好友团队", "Members"); a2aLayoutDirty = true; SetA2AStatus(I18n.T("预览模式：已申请加入团队 ✓", "Preview · Request sent ✓"), false); return; }
                SetA2AStatus(I18n.T("正在向队长发送入队申请...", "Requesting access…"), false);
                hiveEngine.JoinTeamAsync(code, myName, delegate(bool ok, string err, TeamStateDto ts)
                {
                    RunOnUi(delegate
                    {
                        if (ok) { if (ts != null) a2aTeam = ts; a2aLayoutDirty = true; SetA2AStatus(I18n.T("已发出入队申请，等队长点一下允许即可连线 ✓", "Request sent. Waiting for your team lead ✓"), false); }
                        else SetA2AStatus(I18n.T("加入团队失败：", "Could not join · ") + (err ?? I18n.T("请检查邀请码", "Check the invite code.")), true);
                    });
                });
                return;
            }
            if (action == "team.leave")
            {
                if (a2aTeam == null || !string.Equals(a2aTeam.Kind, "member", StringComparison.OrdinalIgnoreCase))
                    return;
                if (!ShowA2AConfirm(I18n.T("退出局域网好友团队", "Leave local team"), I18n.T("确定要退出当前局域网好友团队吗？\n退出后可以随时重新建队或凭邀请码加入。", "Leave this team?\nYou can create a new one or rejoin with a code."), I18n.T("退出团队", "Leave team"), true)) return;
                if (!live) { a2aTeam = new TeamStateDto(); a2aLayoutDirty = true; SetA2AStatus(I18n.T("已退出团队", "Left team."), false); Invalidate(rSidebar); return; }
                hiveEngine.LeaveTeamAsync(delegate(bool ok, string err, TeamStateDto ts)
                {
                    RunOnUi(delegate
                    {
                        if (ok) { a2aTeam = ts ?? new TeamStateDto(); a2aLayoutDirty = true; SetA2AStatus(I18n.T("已退出局域网团队", "Left local team."), false); Invalidate(rSidebar); }
                        else SetA2AStatus(I18n.T("退出团队未成功：", "Could not leave team · ") + (err ?? ""), true);
                    });
                });
                return;
            }
            if (action == "team.admit")
            {
                bool yes = (arg2 == "yes");
                if (!live)
                {
                    for (int i = a2aTeam.JoinRequests.Count - 1; i >= 0; i--)
                        if (a2aTeam.JoinRequests[i].Id == arg1) a2aTeam.JoinRequests.RemoveAt(i);
                    a2aLayoutDirty = true;
                    if (RequestClearPeerAlert != null) RequestClearPeerAlert("team_admit:" + arg1);
                    SetA2AStatus(yes ? I18n.T("已允许好友入队 ✓", "Member added ✓") : I18n.T("已婉拒该入队申请", "Join request declined."), false);
                    Invalidate(rSidebar);
                    return;
                }
                hiveEngine.AdmitTeamMemberAsync(arg1, yes, delegate(bool ok, string err, TeamStateDto ts)
                {
                    RunOnUi(delegate
                    {
                        if (ok)
                        {
                            if (ts != null) a2aTeam = ts;
                            if (RequestClearPeerAlert != null) RequestClearPeerAlert("team_admit:" + arg1);
                            a2aLayoutDirty = true;
                            SetA2AStatus(yes ? I18n.T("已允许好友入队 ✓", "Member added ✓") : I18n.T("已婉拒入队申请", "Join request declined."), false);
                            Invalidate(rSidebar);
                        }
                        else SetA2AStatus(I18n.T("处理入队申请失败：", "Request failed · ") + (err ?? ""), true);
                    });
                });
                return;
            }
            if (action == "team.handoff")
            {
                bool accept = (arg2 == "accept");
                if (!live)
                {
                    for (int i = 0; i < a2aTeam.Handoffs.Count; i++)
                        if (a2aTeam.Handoffs[i].Id == arg1) a2aTeam.Handoffs[i].Status = accept ? "accepted" : "rejected";
                    a2aLayoutDirty = true;
                    if (RequestClearPeerAlert != null) RequestClearPeerAlert("team_handoff:" + arg1);
                    SetA2AStatus(accept ? I18n.T("已接下这单 ✓", "Task accepted ✓") : I18n.T("已婉拒这单", "Task declined."), false);
                    Invalidate(rSidebar);
                    return;
                }
                hiveEngine.DecideTeamHandoffAsync(arg1, accept, accept ? "" : I18n.T("暂不接单", "Not available"), delegate(bool ok, string err, TeamStateDto ts)
                {
                    RunOnUi(delegate
                    {
                        if (ok)
                        {
                            if (ts != null) a2aTeam = ts;
                            if (RequestClearPeerAlert != null) RequestClearPeerAlert("team_handoff:" + arg1);
                            a2aLayoutDirty = true;
                            SetA2AStatus(accept ? I18n.T("已接下好友宠的递活 ✓", "Request accepted ✓") : I18n.T("已婉拒该递活", "Request declined."), false);
                            Invalidate(rSidebar);
                        }
                        else SetA2AStatus(I18n.T("处理递活失败：", "Task failed · ") + (err ?? ""), true);
                    });
                });
                return;
            }
            if (action == "team.message")
            {
                string toName = arg1 ?? "";
                string msgText;
                if (!ShowA2AInputModal(I18n.T("给好友宠发消息", "Message a pet"), I18n.T("消息会直接送到对方桌宠那儿，对方会立刻探头收到提醒", "The recipient's pet will notify them right away."), I18n.T("对方名字（留空发给全队）", "Recipient (blank for everyone)"), I18n.T("例如：小林的橘猫", "e.g. Lin's cat"), toName, false, I18n.T("想说的话或递交的活", "Message or task"), I18n.T("例如：麻烦帮我核对一下这份活动报价", "e.g. Could you check the quote for our event?"), "", I18n.T("立刻发送", "Send now"), out toName, out msgText))
                    return;
                if (string.IsNullOrWhiteSpace(msgText)) { SetA2AStatus(I18n.T("请先写一句话再发送哦", "Write a message first."), true); return; }
                if (!live) { SetA2AStatus(I18n.T("预览模式：已发给「", "Preview · Sent to “") + (string.IsNullOrWhiteSpace(toName) ? I18n.T("全队好友", "Everyone") : toName) + I18n.T("」✓", "” ✓"), false); return; }
                hiveEngine.SendTeamMessageAsync(toName, msgText, delegate(bool ok, string err)
                {
                    RunOnUi(delegate
                    {
                        SetA2AStatus(ok ? I18n.T("消息已发送给好友桌宠 ✓", "Message sent ✓") : (I18n.T("发送未成功：", "Could not send · ") + (err ?? "")), !ok);
                        if (ok) RefreshA2AState();
                    });
                });
                return;
            }
            if (action == "board.select")
            {
                a2aSelectedBoardId = arg1;
                if (live)
                {
                    LoadSelectedBoard(arg1, true);
                }
                else
                {
                    for (int i = 0; i < a2aBoards.Count; i++)
                        if (a2aBoards[i].Id == arg1) { a2aBoards[i].Unread = 0; if (a2aSelectedBoardDetail != null) a2aSelectedBoardDetail.Summary = a2aBoards[i]; }
                    Invalidate(rSidebar);
                    Invalidate();
                }
                return;
            }
            if (action == "board.create")
            {
                string bName, unused;
                if (!ShowA2AInputModal(I18n.T("新建多人协作板", "New shared board"), I18n.T("创建后可一键复制邀请码发给不同账号的同事一起协作", "Copy the invitation to work together across accounts."), I18n.T("协作板名称", "Board name"), I18n.T("例如：Q4 新品上线协同板", "e.g. Q4 launch"), "", false, null, null, null, I18n.T("创建协作板", "Create"), out bName, out unused))
                    return;
                if (!live)
                {
                    BoardSummaryDto nb = new BoardSummaryDto { Id = "bd_" + Guid.NewGuid().ToString("N").Substring(0, 6), Name = bName, Role = "owner", HostName = I18n.T("我", "Me"), Members = 1 };
                    a2aBoards.Insert(0, nb);
                    a2aSelectedBoardId = nb.Id;
                    a2aSelectedBoardDetail = new BoardDetailDto { Summary = nb, InviteLink = "BOARD-" + nb.Id.ToUpperInvariant() };
                    a2aLayoutDirty = true;
                    SetA2AStatus(I18n.T("已新建协作板「", "Created board “") + bName + I18n.T("」✓", "” ✓"), false);
                    return;
                }
                hiveEngine.CreateBoardAsync(bName, delegate(bool ok, string err, BoardDetailDto det)
                {
                    RunOnUi(delegate
                    {
                        if (ok && det != null)
                        {
                            if (det.Summary != null) a2aSelectedBoardId = det.Summary.Id;
                            a2aSelectedBoardDetail = det;
                            SetA2AStatus(I18n.T("已新建协作板「", "Created board “") + bName + I18n.T("」✓", "” ✓"), false);
                            RefreshA2AState();
                        }
                        else SetA2AStatus(I18n.T("新建协作板失败：", "Could not create board · ") + (err ?? ""), true);
                    });
                });
                return;
            }
            if (action == "board.join")
            {
                string link, dispName;
                if (!ShowA2AInputModal(I18n.T("加入多人协作板", "Join a shared board"), I18n.T("粘贴同事发来的协作板邀请码，即可接入同一块看板", "Paste an invite from a teammate to join their board."), I18n.T("协作板邀请码", "Board invitation"), I18n.T("粘贴邀请码或邀请链接", "Paste an invite code or link"), "", false, I18n.T("我在看板里的名字（选填）", "Display name (optional)"), I18n.T("例如：我的桌宠", "e.g. My pet"), Environment.UserName, I18n.T("加入协作板", "Join board"), out link, out dispName))
                    return;
                if (!live) { SetA2AStatus(I18n.T("预览模式：已加入协作板 ✓", "Preview · Joined ✓"), false); return; }
                LeaderBotView lb = GetSelectedLeader();
                hiveEngine.JoinBoardAsync(link, dispName, lb != null ? lb.Id : "", delegate(bool ok, string err, BoardDetailDto det)
                {
                    RunOnUi(delegate
                    {
                        if (ok) { if (det != null) { a2aSelectedBoardDetail = det; if (det.Summary != null) a2aSelectedBoardId = det.Summary.Id; } SetA2AStatus(I18n.T("已加入协作板 ✓", "Joined board ✓"), false); RefreshA2AState(); }
                        else SetA2AStatus(I18n.T("加入协作板失败：", "Could not join · ") + (err ?? ""), true);
                    });
                });
                return;
            }
            if (action == "board.invite")
            {
                if (!live)
                {
                    string fakeLink = (a2aSelectedBoardDetail != null && !string.IsNullOrEmpty(a2aSelectedBoardDetail.InviteLink)) ? a2aSelectedBoardDetail.InviteLink : ("BOARD-INVITE-" + arg1);
                    TryCopyTextToClipboard(fakeLink);
                    SetA2AStatus(I18n.T("已复制协作板邀请码 ✓", "Board invite copied ✓"), false);
                    return;
                }
                hiveEngine.GetBoardInviteAsync(arg1, delegate(bool ok, string err, string link)
                {
                    RunOnUi(delegate
                    {
                        if (ok && !string.IsNullOrEmpty(link)) { TryCopyTextToClipboard(link); SetA2AStatus(I18n.T("已复制协作板邀请码 ✓", "Board invite copied ✓"), false); }
                        else SetA2AStatus(I18n.T("获取邀请码失败：", "Could not get code · ") + (err ?? ""), true);
                    });
                });
                return;
            }
            if (action == "board.post")
            {
                if (arg1 != a2aSelectedBoardId || a2aSelectedBoardDetail == null ||
                    a2aSelectedBoardDetail.Summary.Id != arg1) { SetA2AStatus(I18n.T("请等待协作板加载完成", "Wait for the board to load."), true); return; }
                arg2 = a2aSelectedBoardDetail.Summary.Name;
                string msg, unused;
                if (!ShowA2AInputModal(I18n.T("发消息到协作板", "Post message"), I18n.T("协作板「", "Everyone on “") + arg2 + I18n.T("」里的所有成员与桌宠都能立刻看到", "” can see this message right away."), I18n.T("消息内容", "Message"), I18n.T("写下同步进展，也可以 @某位桌宠名字提醒它干活", "Share an update or @mention a pet to ask for help."), "", true, null, null, null, I18n.T("发布消息", "Post"), out msg, out unused))
                    return;
                if (!live)
                {
                    if (a2aSelectedBoardDetail != null)
                        a2aSelectedBoardDetail.Messages.Add(new BoardMessageDto { Id = "m_" + Guid.NewGuid().ToString("N").Substring(0, 6), BoardId = arg1, At = DateTime.Now.ToString("HH:mm"), AuthorName = I18n.T("我", "Me"), Text = msg });
                    a2aLayoutDirty = true;
                    SetA2AStatus(I18n.T("已发布到协作板 ✓", "Posted ✓"), false);
                    return;
                }
                hiveEngine.PostBoardMessageAsync(arg1, msg, null, delegate(bool ok, string err)
                {
                    RunOnUi(delegate
                    {
                        SetA2AStatus(ok ? I18n.T("消息已发到协作板 ✓", "Message posted ✓") : (I18n.T("发送失败：", "Could not send · ") + (err ?? "")), !ok);
                        if (ok) RefreshA2AState();
                    });
                });
                return;
            }
            if (action == "board.leave")
            {
                if (!ShowA2AConfirm(I18n.T("退出协作板", "Leave board"), I18n.T("确定要退出协作板「", "Leave “") + arg2 + I18n.T("」吗？", "”?"), I18n.T("退出协作板", "Leave board"), true)) return;
                if (!live)
                {
                    for (int i = a2aBoards.Count - 1; i >= 0; i--) if (a2aBoards[i].Id == arg1) a2aBoards.RemoveAt(i);
                    a2aSelectedBoardId = a2aBoards.Count > 0 ? a2aBoards[0].Id : "";
                    a2aLayoutDirty = true;
                    SetA2AStatus(I18n.T("已退出协作板", "Left board."), false);
                    Invalidate(rSidebar);
                    return;
                }
                hiveEngine.LeaveBoardAsync(arg1, delegate(bool ok, string err)
                {
                    RunOnUi(delegate
                    {
                        SetA2AStatus(ok ? I18n.T("已退出协作板", "Left board.") : (I18n.T("退出失败：", "Could not leave · ") + (err ?? "")), !ok);
                        if (ok) RefreshA2AState();
                    });
                });
                return;
            }
            if (action == "deleg.copycard")
            {
                string cardText = a2aIdentity != null && !string.IsNullOrWhiteSpace(a2aIdentity.ShareCardText)
                    ? a2aIdentity.ShareCardText : (a2aIdentity != null ? a2aIdentity.Fingerprint : "");
                if (!string.IsNullOrEmpty(cardText) && TryCopyTextToClipboard(cardText))
                    SetA2AStatus(I18n.T("已复制我的防伪宠物名片，发给好友贴入即可互信 ✓", "Pet card copied. Share it with your friend ✓"), false);
                else
                    SetA2AStatus(I18n.T("名片尚未生成，请稍点刷新再试", "Card unavailable. Refresh and try again."), true);
                return;
            }
            if (action == "deleg.pin")
            {
                string cardText, alias;
                if (!ShowA2AInputModal(I18n.T("贴入好友宠物名片", "Add a pet card"), I18n.T("把好友发来的防伪名片整段粘贴到下面，核验通过后即可安全委托干活", "Paste the complete signed card. It must be verified before you can send requests."), I18n.T("好友宠物名片内容", "Pet card"), I18n.T("粘贴整段防伪名片文本...", "Paste the full signed card…"), "", true, I18n.T("备注昵称（选填）", "Nickname (optional)"), I18n.T("例如：陈工的设计宠", "e.g. Chen's design pet"), "", I18n.T("核验并收藏", "Verify & save"), out cardText, out alias))
                    return;
                if (!live)
                {
                    a2aPeers.Add(new DelegationPeerDto { Fingerprint = "NEW-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant(), DisplayName = string.IsNullOrWhiteSpace(alias) ? I18n.T("新好友桌宠", "New friend") : alias, Note = I18n.T("刚收藏的防伪名片", "Recently saved card") });
                    a2aLayoutDirty = true;
                    SetA2AStatus(I18n.T("预览模式：已核验并收藏好友名片 ✓", "Preview · Card verified and saved ✓"), false);
                    return;
                }
                hiveEngine.PinDelegationPeerCardAsync(cardText, alias, delegate(bool ok, string err)
                {
                    RunOnUi(delegate
                    {
                        SetA2AStatus(ok ? I18n.T("已核验并收藏好友名片 ✓", "Card verified and saved ✓") : (I18n.T("名片核验未通过：", "Verification failed · ") + (err ?? "")), !ok);
                        if (ok) RefreshA2AState();
                    });
                });
                return;
            }
            if (action == "deleg.unpin")
            {
                if (!ShowA2AConfirm(I18n.T("移除好友名片", "Remove card"), I18n.T("确定不再收藏「", "Remove the card for “") + arg2 + I18n.T("」的宠物名片吗？", "”?"), I18n.T("移除名片", "Remove"), true)) return;
                if (!live)
                {
                    for (int i = a2aPeers.Count - 1; i >= 0; i--) if (a2aPeers[i].Fingerprint == arg1) a2aPeers.RemoveAt(i);
                    a2aLayoutDirty = true;
                    SetA2AStatus(I18n.T("已移除好友名片", "Card removed."), false);
                    return;
                }
                hiveEngine.UnpinDelegationPeerAsync(arg1, delegate(bool ok, string err)
                {
                    RunOnUi(delegate
                    {
                        SetA2AStatus(ok ? I18n.T("已移除好友名片", "Card removed.") : (I18n.T("移除失败：", "Could not remove · ") + (err ?? "")), !ok);
                        if (ok) RefreshA2AState();
                    });
                });
                return;
            }
            if (action == "deleg.lan")
            {
                bool wantStart = !a2aLanListening;
                if (!live)
                {
                    a2aLanListening = wantStart;
                    a2aLanPort = wantStart ? 47777 : 0;
                    SetA2AStatus(wantStart ? I18n.T("预览模式：已开启局域网直连监听（端口 47777）", "Preview · Listening on LAN port 47777") : I18n.T("预览模式：已关闭局域网监听", "Preview · LAN listening off"), false);
                    return;
                }
                hiveEngine.ToggleDelegationLanAsync(wantStart, delegate(bool ok, int port, string err)
                {
                    RunOnUi(delegate
                    {
                        if (ok) { a2aLanListening = wantStart; a2aLanPort = port; SetA2AStatus(wantStart ? (I18n.T("已开启局域网监听（端口 ", "Listening on LAN port ") + port + I18n.T("）✓", " ✓")) : I18n.T("已关闭局域网监听", "LAN listening off"), false); }
                        else SetA2AStatus(I18n.T("切换监听失败：", "Could not change listening · ") + (err ?? ""), true);
                    });
                });
                return;
            }
            if (action == "deleg.send")
            {
                bool wasTop = TopMost;
                string obj, host, relay;
                double budget;
                int hrs, port;
                bool okDlg;
                try
                {
                    TopMost = false;
                    using (TactileDelegationModal dlg = new TactileDelegationModal(pal, Math.Max(uiScale, realDpi), arg2))
                    {
                        dlg.ShowModal(this);
                        okDlg = dlg.Confirmed;
                        obj = dlg.Objective;
                        budget = dlg.MaxSpendYuan;
                        hrs = dlg.ExpiresHours;
                        host = dlg.Host;
                        port = dlg.Port;
                        relay = dlg.RelayUrl;
                    }
                }
                finally { TopMost = wasTop; }
                if (!okDlg) return;
                if (!live)
                {
                    a2aLeases.Insert(0, new DelegationLeaseDto { Id = "ls_" + Guid.NewGuid().ToString("N").Substring(0, 6), Role = "requester", PeerName = arg2, PeerFingerprint = arg1, Objective = obj, Active = true, ExecutionStatus = "running", MaxSpendYuan = budget, ExpiresAt = hrs + I18n.T(" 小时", hrs == 1 ? " hour" : " hours") });
                    a2aLayoutDirty = true;
                    SetA2AStatus(I18n.T("预览模式：已加密发出委托给「", "Preview · Request sent to “") + arg2 + I18n.T("」✓", "” ✓"), false);
                    Invalidate(rSidebar);
                    return;
                }
                SetA2AStatus(I18n.T("正在加密发出委托...", "Sending encrypted request…"), false);
                hiveEngine.SendDelegationTaskAsync(arg1, host, port, relay, obj, budget, hrs, delegate(bool ok, string err)
                {
                    RunOnUi(delegate
                    {
                        SetA2AStatus(ok ? (I18n.T("已加密发出委托给「", "Encrypted request sent to “") + arg2 + I18n.T("」，5 秒内可随时撤回 ✓", "”. You have 5 seconds to recall it ✓")) : (I18n.T("委托发送失败：", "Request failed · ") + (err ?? "")), !ok);
                        if (ok) RefreshA2AState();
                    });
                });
                return;
            }
            if (action == "deleg.revoke")
            {
                if (!live)
                {
                    for (int i = 0; i < a2aLeases.Count; i++) if (a2aLeases[i].Id == arg1) { a2aLeases[i].Active = false; a2aLeases[i].ExecutionStatus = "revoked"; }
                    a2aLayoutDirty = true;
                    SetA2AStatus(I18n.T("已撤回该加密委托", "Request recalled."), false);
                    Invalidate(rSidebar);
                    return;
                }
                hiveEngine.RevokeDelegationLeaseAsync(arg1, delegate(bool ok, string err)
                {
                    RunOnUi(delegate
                    {
                        SetA2AStatus(ok ? I18n.T("已撤回该加密委托 ✓", "Request recalled ✓") : (I18n.T("撤回失败：", "Could not recall · ") + (err ?? "")), !ok);
                        if (ok) RefreshA2AState();
                    });
                });
                return;
            }
            if (action == "deleg.check")
            {
                if (!live) { SetA2AStatus(I18n.T("预览模式：回执已是最新状态 ✓", "Preview · Up to date ✓"), false); return; }
                SetA2AStatus(I18n.T("正在拉取最新委托回执...", "Getting receipts…"), false);
                hiveEngine.CheckDelegationLeasesAsync(delegate(bool ok, string err)
                {
                    RunOnUi(delegate
                    {
                        SetA2AStatus(ok ? I18n.T("已刷新最新委托回执 ✓", "Receipts updated ✓") : (I18n.T("刷新回执失败：", "Refresh failed · ") + (err ?? "")), !ok);
                        RefreshA2AState();
                    });
                });
                return;
            }
            if (action == "browser.toggle")
            {
                bool nextOn = !(a2aBrowser != null && a2aBrowser.Enabled);
                if (!live)
                {
                    if (a2aBrowser == null) a2aBrowser = new BrowserStatusDto();
                    a2aBrowser.Enabled = nextOn;
                    SetA2AStatus(nextOn ? I18n.T("已开启浏览器自动操作（自媒体发布总管已解锁）✓", "Browser automation enabled ✓") : I18n.T("已关闭浏览器自动操作", "Browser automation off"), false);
                    return;
                }
                hiveEngine.SetBrowserEnabledAsync(nextOn, delegate(bool ok, string err)
                {
                    RunOnUi(delegate
                    {
                        if (ok)
                        {
                            if (a2aBrowser == null) a2aBrowser = new BrowserStatusDto();
                            a2aBrowser.Enabled = nextOn;
                            SetA2AStatus(nextOn ? I18n.T("已开启浏览器自动操作，发布总管已解锁 ✓", "Browser automation enabled ✓") : I18n.T("已关闭浏览器自动操作", "Browser automation off"), false);
                            RefreshA2AState();
                        }
                        else SetA2AStatus(I18n.T("切换浏览器权限失败：", "Could not change browser access · ") + (err ?? ""), true);
                    });
                });
                return;
            }
            if (action == "goal.toggle")
            {
                GoalItemDto goal = a2aGoals.Find(delegate(GoalItemDto item) { return item.Id == arg1; });
                bool wantResume = arg2 == "resume";
                if (goal == null || (wantResume ? goal.Status != "blocked" && goal.Status != "over_budget" :
                    arg2 != "stop" || goal.Status != "active"))
                {
                    SetA2AStatus(I18n.T("此目标当前不能执行该操作，请刷新后查看", "Action unavailable. Refresh to check this goal."), true);
                    return;
                }
                if (!wantResume && !ShowA2AConfirm(I18n.T("终止长期目标", "End goal"),
                    I18n.T("确定终止「", "End “") + goal.Title + I18n.T("」吗？\n后续计划将取消，终止后不能继续。如需再次执行，必须新建目标。", "”?\nAll future runs will be canceled. You cannot resume an ended goal. Create a new goal to start again."), I18n.T("确认终止", "End goal"), true)) return;
                if (!live)
                {
                    goal.Status = wantResume ? "active" : "stopped";
                    SetA2AStatus(wantResume ? I18n.T("预览 · 已继续", "Preview · Resumed") : I18n.T("预览 · 已终止", "Preview · Ended"), false);
                    return;
                }
                hiveEngine.ToggleGoalAsync(arg1, wantResume, delegate(bool ok, string result)
                {
                    RunOnUi(delegate
                    {
                        SetA2AStatus(ok ? result : (I18n.T("操作失败 · ", "Action failed · ") + result), !ok);
                        RefreshA2AState();
                    });
                });
                return;
            }
            if (action == "routine.manage")
            {
                ShowAutomaticTasks(selectedLeaderId);
                if (live) RefreshA2AState();
                return;
            }
            if (action == "routine.remove")
            {
                if (!ShowA2AConfirm(I18n.T("删除定时活", "Delete task"), I18n.T("确定要删除定时活「", "Delete “") + arg2 + I18n.T("」吗？", "”?"), I18n.T("删除", "Delete"), true)) return;
                if (!live)
                {
                    for (int i = a2aRoutines.Count - 1; i >= 0; i--) if (a2aRoutines[i].Id == arg1) a2aRoutines.RemoveAt(i);
                    a2aLayoutDirty = true;
                    SetA2AStatus(I18n.T("已删除定时活", "Task deleted."), false);
                    return;
                }
                hiveEngine.RemoveRoutineAsync(arg1, delegate(bool ok, string err)
                {
                    RunOnUi(delegate
                    {
                        SetA2AStatus(ok ? I18n.T("已删除定时活 ✓", "Task deleted ✓") : (I18n.T("删除失败：", "Could not delete · ") + (err ?? "")), !ok);
                        if (ok) RefreshA2AState();
                    });
                });
            }
        }

        // ==================== SHARED DRAWING HELPERS & ICONS ====================

        Bitmap GetBrandAppIcon()
        {
            if (brandAppIconLoaded) return brandAppIcon;
            brandAppIconLoaded = true;
            try
            {
                using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("CapyCursor.app_icon.png"))
                {
                    if (st != null)
                    {
                        using (Image src = Image.FromStream(st))
                        {
                            Bitmap copy = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
                            using (Graphics g = Graphics.FromImage(copy))
                            {
                                g.CompositingMode = CompositingMode.SourceCopy;
                                g.DrawImage(src, 0, 0, src.Width, src.Height);
                            }
                            brandAppIcon = copy;
                        }
                    }
                }
            }
            catch { }
            return brandAppIcon;
        }

        void DrawCeramicBtn(Graphics g, Rectangle r, string text, bool softAccent, bool hover, bool pressed, bool smallFont)
        {
            Color fill = softAccent ? UiPaint.Blend(pal.Surface, PagePaper, 0.34f) : pal.Surface;
            Color border = softAccent ? Color.FromArgb(93, PageInk) : pal.Hairline;
            UiPaint.FillTactileButton(g, r, S(9), fill, border, false, hover, pressed);
            RectangleF tr = new RectangleF(r.X + S(4), r.Y + (pressed ? 1f : 0f), Math.Max(4, r.Width - S(8)), r.Height);
            using (SolidBrush tb = new SolidBrush(softAccent ? PageInk : pal.Text))
                g.DrawString(text, smallFont ? fSmall : fBody, tb, tr, sfCenter);
        }

        void DrawCeramicDropdownBtn(Graphics g, Rectangle r, string text, bool hover, bool pressed)
        {
            UiPaint.FillTactileButton(g, r, S(9), pal.Surface, pal.Hairline, false, hover, pressed);
            float dy = pressed ? 1f : 0f;
            int chevReserve = S(16);
            RectangleF tr = new RectangleF(r.X + S(6), r.Y + dy, Math.Max(4, r.Width - chevReserve - S(4)), r.Height);
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(text, fSmall, tb, tr, sfCenter);

            float cx = r.Right - S(13);
            float cy = r.Top + r.Height * 0.5f + dy + 0.5f;
            float d = Math.Max(3.0f, 3.2f * uiScale);
            using (Pen pen = new Pen(hover ? pal.Text : pal.SubText, Math.Max(1.35f, 1.45f * uiScale)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, new[]
                {
                    new PointF(cx - d, cy - d * 0.42f),
                    new PointF(cx, cy + d * 0.48f),
                    new PointF(cx + d, cy - d * 0.42f)
                });
            }
        }

        void DrawPrimaryBtn(Graphics g, Rectangle r, string text, bool hover, bool pressed, bool smallFont)
        {
            UiPaint.FillTactileButton(g, r, S(10), PageInk, Color.Transparent, true, hover, pressed);
            RectangleF tr = new RectangleF(r.X + S(4), r.Y + (pressed ? 1f : 0f), Math.Max(4, r.Width - S(8)), r.Height);
            using (SolidBrush tb = new SolidBrush(pal.PrimaryText))
                g.DrawString(text, smallFont ? fSmall : fNav, tb, tr, sfCenter);
        }

        void DrawGhostBtn(Graphics g, Rectangle r, string text, bool highlight, bool hover)
        {
            if (hover || highlight)
            {
                using (GraphicsPath gp = UiPaint.MakeRoundRect(r, S(8)))
                using (SolidBrush br = new SolidBrush(highlight ? pal.AccentSoft : Color.FromArgb(18, pal.Text)))
                    g.FillPath(br, gp);
            }
            using (SolidBrush tb = new SolidBrush(highlight ? pal.Accent : (hover ? pal.Text : pal.SubText)))
                g.DrawString(text, fSmall, tb, r, sfCenter);
        }

        void DrawGroupedSwitchRow(Graphics g, Rectangle r, string text, string statusPill, bool isOn, bool hover, bool greenPill)
        {
            if (hover)
            {
                Rectangle hiR = new Rectangle(r.Left - S(6), r.Top + S(3), r.Width + S(12), r.Height - S(6));
                using (GraphicsPath hp = UiPaint.MakeRoundRect(hiR, S(9)))
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(14, pal.Text)))
                    g.FillPath(hb, hp);
            }
            using (SolidBrush tb = new SolidBrush(pal.Text))
                g.DrawString(text, fBody, tb, new RectangleF(r.Left + S(2), r.Top, r.Width - S(128), r.Height), sfLeft);

            if (!string.IsNullOrEmpty(statusPill))
            {
                int badgeWidth = Math.Min(S(145), Math.Max(S(50), (int)Math.Ceiling(g.MeasureString(statusPill, fMicro).Width) + S(14)));
                Rectangle pr = new Rectangle(r.Right - S(56) - badgeWidth, r.Top + (r.Height - S(22)) / 2, badgeWidth, S(22));
                Color pillCol = greenPill ? pal.Success : pal.Accent;
                using (GraphicsPath pp = UiPaint.MakeRoundRect(pr, S(11)))
                using (SolidBrush pb = new SolidBrush(Color.FromArgb(26, pillCol)))
                    g.FillPath(pb, pp);
                using (SolidBrush pt = new SolidBrush(pillCol))
                    g.DrawString(statusPill, fMicro, pt, pr, sfCenter);
            }
            DrawTogglePill(g, r.Right - S(46), r.Top + (r.Height - S(22)) / 2, isOn);
        }

        void DrawTogglePill(Graphics g, int x, int y, bool isOn)
        {
            int w = S(40), h = S(22);
            using (GraphicsPath tp = UiPaint.MakeRoundRect(new RectangleF(x, y, w, h), h * 0.5f))
            {
                using (SolidBrush br = new SolidBrush(isOn ? pal.Accent : pal.SurfaceWell)) g.FillPath(br, tp);
                if (!isOn)
                {
                    using (Pen pen = new Pen(Color.FromArgb(135, pal.Hairline), 1.0f)) g.DrawPath(pen, tp);
                }
            }
            int knob = h - S(4);
            int kx = isOn ? (x + w - knob - S(2)) : (x + S(2));
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(22, pal.ShadowInk)))
                g.FillEllipse(sh, kx, y + S(3), knob, knob);
            using (SolidBrush kb = new SolidBrush(Color.FromArgb(255, 254, 251)))
                g.FillEllipse(kb, kx, y + S(2), knob, knob);
        }

        void DrawNavIcon4(Graphics g, int idx, int x, int y, int sz, Color col)
        {
            using (Pen p = new Pen(col, Math.Max(1.45f, 1.6f * uiScale)))
            using (SolidBrush br = new SolidBrush(col))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                if (idx == 0)
                {
                    // 对话与班子: crisp rounded chat bubble with two calm dots
                    using (GraphicsPath bp = UiPaint.MakeRoundRect(new RectangleF(x + sz * 0.08f, y + sz * 0.14f, sz * 0.84f, sz * 0.62f), sz * 0.22f))
                        g.DrawPath(p, bp);
                    g.DrawLine(p, x + sz * 0.28f, y + sz * 0.76f, x + sz * 0.18f, y + sz * 0.90f);
                    g.FillEllipse(br, x + sz * 0.30f, y + sz * 0.39f, sz * 0.13f, sz * 0.13f);
                    g.FillEllipse(br, x + sz * 0.56f, y + sz * 0.39f, sz * 0.13f, sz * 0.13f);
                }
                else if (idx == 1)
                {
                    // 萌宠市场: clean 2x2 showcase tiles
                    float t = sz * 0.34f;
                    using (GraphicsPath g1 = UiPaint.MakeRoundRect(new RectangleF(x + sz * 0.10f, y + sz * 0.10f, t, t), sz * 0.09f))
                    using (GraphicsPath g2 = UiPaint.MakeRoundRect(new RectangleF(x + sz * 0.56f, y + sz * 0.10f, t, t), sz * 0.09f))
                    using (GraphicsPath g3 = UiPaint.MakeRoundRect(new RectangleF(x + sz * 0.10f, y + sz * 0.56f, t, t), sz * 0.09f))
                    using (GraphicsPath g4 = UiPaint.MakeRoundRect(new RectangleF(x + sz * 0.56f, y + sz * 0.56f, t, t), sz * 0.09f))
                    { g.DrawPath(p, g1); g.DrawPath(p, g2); g.DrawPath(p, g3); g.DrawPath(p, g4); }
                }
                else if (idx == 2)
                {
                    // 桌宠装扮: adorable paw print
                    g.FillEllipse(br, x + sz * 0.25f, y + sz * 0.45f, sz * 0.50f, sz * 0.42f);
                    g.FillEllipse(br, x + sz * 0.10f, y + sz * 0.22f, sz * 0.22f, sz * 0.24f);
                    g.FillEllipse(br, x + sz * 0.38f, y + sz * 0.10f, sz * 0.24f, sz * 0.24f);
                    g.FillEllipse(br, x + sz * 0.68f, y + sz * 0.22f, sz * 0.22f, sz * 0.24f);
                }
                else if (idx == 4)
                {
                    ActionIcons.Draw(g, ActionSymbol.People, new Rectangle(x, y, sz, sz), col);
                }
                else
                {
                    // 偏好设置: crisp twin Apple-style sliders
                    g.DrawLine(p, x + sz * 0.12f, y + sz * 0.32f, x + sz * 0.88f, y + sz * 0.32f);
                    g.DrawLine(p, x + sz * 0.12f, y + sz * 0.68f, x + sz * 0.88f, y + sz * 0.68f);
                    g.FillEllipse(br, x + sz * 0.26f, y + sz * 0.20f, sz * 0.24f, sz * 0.24f);
                    g.FillEllipse(br, x + sz * 0.54f, y + sz * 0.56f, sz * 0.24f, sz * 0.24f);
                }
            }
        }

        void DrawActionIcon(Graphics g, int idx, int x, int y, int sz, Color col)
        {
            float cx = x + sz * 0.5f, cy = y + sz * 0.5f;
            using (Pen p = new Pen(col, Math.Max(1.6f, 1.75f * uiScale)))
            using (SolidBrush br = new SolidBrush(col))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                switch (idx)
                {
                    case 0:
                        g.FillEllipse(br, cx - sz * 0.26f, cy - sz * 0.18f, sz * 0.20f, sz * 0.28f);
                        g.FillEllipse(br, cx + sz * 0.08f, cy - sz * 0.04f, sz * 0.20f, sz * 0.28f);
                        break;
                    case 1:
                        g.DrawArc(p, cx - sz * 0.32f, cy - sz * 0.22f, sz * 0.64f, sz * 0.54f, 190, 160);
                        g.FillEllipse(br, cx + sz * 0.20f, cy + sz * 0.02f, sz * 0.14f, sz * 0.14f);
                        break;
                    case 2:
                        g.FillEllipse(br, cx - sz * 0.16f, cy - sz * 0.02f, sz * 0.32f, sz * 0.26f);
                        g.FillEllipse(br, cx - sz * 0.26f, cy - sz * 0.22f, sz * 0.14f, sz * 0.14f);
                        g.FillEllipse(br, cx - sz * 0.07f, cy - sz * 0.30f, sz * 0.14f, sz * 0.14f);
                        g.FillEllipse(br, cx + sz * 0.12f, cy - sz * 0.22f, sz * 0.14f, sz * 0.14f);
                        break;
                    case 3:
                        g.DrawArc(p, cx - sz * 0.32f, cy - sz * 0.28f, sz * 0.64f, sz * 0.56f, 10, 160);
                        g.DrawLine(p, cx - sz * 0.32f, cy, cx + sz * 0.32f, cy);
                        g.FillEllipse(br, cx - sz * 0.05f, cy + sz * 0.06f, sz * 0.10f, sz * 0.10f);
                        break;
                    case 4:
                        g.DrawArc(p, cx - sz * 0.28f, cy - sz * 0.28f, sz * 0.56f, sz * 0.56f, 40, 280);
                        g.DrawLine(p, cx + sz * 0.20f, cy - sz * 0.16f, cx + sz * 0.32f, cy - sz * 0.04f);
                        break;
                    case 5:
                        g.FillEllipse(br, cx - sz * 0.24f, cy - sz * 0.20f, sz * 0.26f, sz * 0.26f);
                        g.FillEllipse(br, cx - sz * 0.02f, cy - sz * 0.20f, sz * 0.26f, sz * 0.26f);
                        g.FillPolygon(br, new[] { new PointF(cx - sz * 0.23f, cy - sz * 0.02f), new PointF(cx + sz * 0.23f, cy - sz * 0.02f), new PointF(cx, cy + sz * 0.28f) });
                        break;
                    case 6:
                        g.FillEllipse(br, cx - sz * 0.14f, cy - sz * 0.30f, sz * 0.28f, sz * 0.26f);
                        g.DrawArc(p, cx - sz * 0.28f, cy + sz * 0.06f, sz * 0.56f, sz * 0.24f, 190, 160);
                        break;
                    case 7:
                        g.DrawLine(p, cx, cy - sz * 0.28f, cx, cy + sz * 0.06f);
                        g.FillEllipse(br, cx - sz * 0.07f, cy + sz * 0.18f, sz * 0.14f, sz * 0.14f);
                        break;
                    case 8:
                        g.FillEllipse(br, cx - sz * 0.22f, cy - sz * 0.16f, sz * 0.20f, sz * 0.20f);
                        g.FillEllipse(br, cx - sz * 0.06f, cy - sz * 0.16f, sz * 0.20f, sz * 0.20f);
                        g.FillPolygon(br, new[] { new PointF(cx - sz * 0.21f, cy - sz * 0.02f), new PointF(cx + sz * 0.13f, cy - sz * 0.02f), new PointF(cx - sz * 0.04f, cy + sz * 0.22f) });
                        g.FillEllipse(br, cx + sz * 0.14f, cy - sz * 0.28f, sz * 0.12f, sz * 0.12f);
                        break;
                    case 9:
                        g.DrawEllipse(p, cx - sz * 0.30f, cy - sz * 0.15f, sz * 0.60f, sz * 0.30f);
                        g.FillEllipse(br, cx + sz * 0.16f, cy - sz * 0.20f, sz * 0.14f, sz * 0.14f);
                        break;
                    case 10:
                        g.DrawArc(p, cx - sz * 0.12f, cy - sz * 0.16f, sz * 0.28f, sz * 0.32f, -55, 110);
                        g.DrawArc(p, cx - sz * 0.24f, cy - sz * 0.26f, sz * 0.52f, sz * 0.52f, -55, 110);
                        g.FillEllipse(br, cx - sz * 0.26f, cy - sz * 0.09f, sz * 0.18f, sz * 0.18f);
                        break;
                    case 11:
                        g.DrawArc(p, cx - sz * 0.24f, cy - sz * 0.24f, sz * 0.48f, sz * 0.48f, 35, 250);
                        g.DrawArc(p, cx - sz * 0.06f, cy - sz * 0.26f, sz * 0.36f, sz * 0.40f, 65, 185);
                        break;
                    case 12:
                        g.DrawArc(p, cx - sz * 0.30f, cy - sz * 0.08f, sz * 0.60f, sz * 0.44f, 185, 170);
                        g.DrawLine(p, cx, cy - sz * 0.30f, cx, cy - sz * 0.16f);
                        g.DrawLine(p, cx - sz * 0.22f, cy - sz * 0.22f, cx - sz * 0.12f, cy - sz * 0.12f);
                        g.DrawLine(p, cx + sz * 0.22f, cy - sz * 0.22f, cx + sz * 0.12f, cy - sz * 0.12f);
                        break;
                    case 13:
                        g.DrawLine(p, cx - sz * 0.10f, cy + sz * 0.16f, cx - sz * 0.10f, cy - sz * 0.22f);
                        g.DrawLine(p, cx + sz * 0.20f, cy + sz * 0.08f, cx + sz * 0.20f, cy - sz * 0.26f);
                        g.DrawLine(p, cx - sz * 0.10f, cy - sz * 0.22f, cx + sz * 0.20f, cy - sz * 0.26f);
                        g.FillEllipse(br, cx - sz * 0.24f, cy + sz * 0.08f, sz * 0.18f, sz * 0.15f);
                        g.FillEllipse(br, cx + sz * 0.06f, cy, sz * 0.18f, sz * 0.15f);
                        break;
                    case 14:
                        g.DrawEllipse(p, cx - sz * 0.24f, cy - sz * 0.18f, sz * 0.48f, sz * 0.44f);
                        g.FillEllipse(br, cx - sz * 0.12f, cy - sz * 0.02f, sz * 0.09f, sz * 0.09f);
                        g.FillEllipse(br, cx + sz * 0.06f, cy - sz * 0.08f, sz * 0.09f, sz * 0.09f);
                        g.FillEllipse(br, cx + sz * 0.20f, cy - sz * 0.30f, sz * 0.11f, sz * 0.11f);
                        break;
                    case 15:
                        g.DrawArc(p, cx - sz * 0.30f, cy - sz * 0.14f, sz * 0.60f, sz * 0.44f, 0, 180);
                        g.FillEllipse(br, cx - sz * 0.22f, cy - sz * 0.24f, sz * 0.14f, sz * 0.16f);
                        g.FillEllipse(br, cx + sz * 0.08f, cy - sz * 0.24f, sz * 0.14f, sz * 0.16f);
                        break;
                    case 16:
                        g.DrawArc(p, cx - sz * 0.26f, cy - sz * 0.26f, sz * 0.52f, sz * 0.52f, 35, 290);
                        g.FillEllipse(br, cx - sz * 0.12f, cy - sz * 0.08f, sz * 0.09f, sz * 0.09f);
                        g.FillEllipse(br, cx - sz * 0.02f, cy + sz * 0.08f, sz * 0.09f, sz * 0.09f);
                        g.FillEllipse(br, cx + sz * 0.22f, cy - sz * 0.04f, sz * 0.08f, sz * 0.08f);
                        break;
                    case 17:
                        g.FillEllipse(br, cx - sz * 0.18f, cy - sz * 0.04f, sz * 0.32f, sz * 0.28f);
                        g.FillEllipse(br, cx - sz * 0.22f, cy - sz * 0.22f, sz * 0.12f, sz * 0.12f);
                        g.FillEllipse(br, cx - sz * 0.05f, cy - sz * 0.27f, sz * 0.12f, sz * 0.12f);
                        g.DrawArc(p, cx + sz * 0.06f, cy - sz * 0.26f, sz * 0.26f, sz * 0.30f, -65, 115);
                        break;
                    case 19:
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float eye = cx + side * sz * .19f;
                            g.DrawEllipse(p, eye - sz * .115f, cy - sz * .24f, sz * .23f, sz * .30f);
                            g.FillEllipse(br, eye - sz * .055f, cy - sz * .14f, sz * .10f, sz * .13f);
                            g.DrawArc(p, eye - sz * .12f, cy + sz * .16f, sz * .24f, sz * .2f, 190, 160);
                        }
                        break;
                    default:
                        g.DrawArc(p, cx - sz * 0.28f, cy - sz * 0.08f, sz * 0.24f, sz * 0.18f, 15, 150);
                        g.DrawArc(p, cx + sz * 0.04f, cy - sz * 0.08f, sz * 0.24f, sz * 0.18f, 15, 150);
                        g.DrawLine(p, cx + sz * 0.12f, cy - sz * 0.26f, cx + sz * 0.26f, cy - sz * 0.26f);
                        g.DrawLine(p, cx + sz * 0.26f, cy - sz * 0.26f, cx + sz * 0.12f, cy - sz * 0.14f);
                        g.DrawLine(p, cx + sz * 0.12f, cy - sz * 0.14f, cx + sz * 0.26f, cy - sz * 0.14f);
                        break;
                }
            }
        }

        // ==================== POPUP MENUS FOR TAB 0 HEADER ====================

        internal List<TactileMenuItem> BuildPreviewPetMenuItems()
        {
            LeaderBotView lb = GetSelectedLeader();
            if (lb == null)
            {
                List<LeaderBotView> list = GetDisplayLeaders();
                if (list.Count > 0) lb = list[0];
            }
            return BuildLeaderPetMenuItems(lb);
        }

        List<TactileMenuItem> BuildLeaderPetMenuItems(LeaderBotView lb)
        {
            List<TactileMenuItem> items = new List<TactileMenuItem>();
            int lang = settings.Language;
            string curPetId = settings.ActivePetId;
            if (lb != null)
            {
                int idx = GetLeaderIndex(lb.Id);
                curPetId = settings.GetPetForLeader(lb.Id, idx);
            }

            items.Add(TactileMenuItem.Header(lang == 1 ? "Pet Appearance" : "选择外形"));
            using (new PaintBatch(this))
            for (int i = 0; i < petLibrary.All.Count; i++)
            {
                PetSpec p = petLibrary.All[i];
                string capPetId = p.Id;
                LeaderBotView capLeader = lb;
                string hint = p.IsBuiltIn ? null : (lang == 1 ? "Custom" : "自制");
                items.Add(TactileMenuItem.Action(
                    p.GetName(lang),
                    delegate
                    {
                        ApplyPetLookToLeader(capPetId, capLeader);
                        NotifyChanged();
                    },
                    isChecked: string.Equals(curPetId, p.Id, StringComparison.Ordinal),
                    icon: GetPetThumb(p),
                    rightHint: hint));
            }
            return items;
        }

        void ShowLeaderPetPickerMenu(LeaderBotView lb, Rectangle anchor)
        {
            if (lb == null) return;
            List<TactileMenuItem> items = BuildLeaderPetMenuItems(lb);
            TactilePopupMenu.ShowBelow(this, RectangleToScreen(anchor), items, pal, uiScale, S(210));
        }

        void ShowDressLeaderPickerMenu(Rectangle anchor)
        {
            List<LeaderBotView> leaders = GetDisplayLeaders();
            if (leaders.Count == 0) return;
            EnsureDressTargetLeaderValid();
            List<TactileMenuItem> items = new List<TactileMenuItem>();
            items.Add(TactileMenuItem.Header(I18n.T("选择要装扮的领导", "Choose an assistant")));
            using (new PaintBatch(this))
            for (int i = 0; i < leaders.Count; i++)
            {
                LeaderBotView cap = leaders[i];
                PetSpec sp = petLibrary.FindById(settings.GetPetForLeader(cap.Id, i));
                items.Add(TactileMenuItem.Action(
                    cap.Name,
                    delegate
                    {
                        dressTargetLeaderId = cap.Id;
                        Invalidate();
                    },
                    isChecked: string.Equals(dressTargetLeaderId, cap.Id, StringComparison.Ordinal),
                    icon: GetPetThumb(sp),
                    rightHint: sp != null ? sp.GetName(settings.Language) : null));
            }
            TactilePopupMenu.ShowBelow(this, RectangleToScreen(anchor), items, pal, uiScale, S(218));
        }

        void ShowLeaderVoiceMenu(LeaderBotView lb, Rectangle anchor)
        {
            if (lb == null) return;
            List<TactileMenuItem> items = new List<TactileMenuItem>();
            string explicitVoice;
            bool hasExplicitVoice = settings.LeaderVoiceMap.TryGetValue(lb.Id, out explicitVoice) && !string.IsNullOrWhiteSpace(explicitVoice);
            string curVoice = hasExplicitVoice ? explicitVoice : "";
            int curRateVal = settings.GetVoiceRateForLeader(lb.Id);
            int curRateIdx = curRateVal < 0 ? 0 : (curRateVal > 0 ? 2 : 1);

            items.Add(TactileMenuItem.Header(I18n.T("播报音色", "Voice")));
            string defaultHint = string.IsNullOrWhiteSpace(settings.VoiceName) ? I18n.T("系统默认", "System default") : VoiceEngine.FriendlyVoiceName(settings.VoiceName);
            items.Add(TactileMenuItem.Action(
                I18n.T("沿用默认音色", "Use default voice"),
                delegate { settings.BindVoiceToLeader(lb.Id, "", curRateIdx); NotifyChanged(); },
                isChecked: !hasExplicitVoice,
                rightHint: defaultHint));

            string[] voiceChoices = (cachedInstalledVoices != null && cachedInstalledVoices.Length > 0)
                ? cachedInstalledVoices : VoiceEngine.ListInstalledVoices();
            if (cachedInstalledVoices == null || cachedInstalledVoices.Length == 0)
                cachedInstalledVoices = voiceChoices;

            for (int vi = 0; vi < voiceChoices.Length; vi++)
            {
                string vn = voiceChoices[vi];
                if (string.IsNullOrWhiteSpace(vn)) continue;
                string capturedVoice = vn;
                string friendly = VoiceEngine.FriendlyVoiceName(vn);
                items.Add(TactileMenuItem.Action(
                    friendly,
                    delegate { settings.BindVoiceToLeader(lb.Id, capturedVoice, curRateIdx); NotifyChanged(); },
                    isChecked: hasExplicitVoice && string.Equals(curVoice, vn, StringComparison.OrdinalIgnoreCase)));
            }

            items.Add(TactileMenuItem.Separator());
            items.Add(TactileMenuItem.Header(I18n.T("播报语速", "Speech rate")));
            string[] rateLabels = { I18n.T("偏慢", "Slow"), I18n.T("标准", "Normal"), I18n.T("轻快", "Fast") };
            for (int r = 0; r < 3; r++)
            {
                int capturedR = r;
                items.Add(TactileMenuItem.Action(
                    rateLabels[r],
                    delegate { settings.BindVoiceToLeader(lb.Id, curVoice, capturedR); NotifyChanged(); },
                    isChecked: (curRateIdx == r)));
            }

            if (voiceEngine != null)
            {
                items.Add(TactileMenuItem.Separator());
                items.Add(TactileMenuItem.Action(
                    I18n.T("试听当前音色", "Preview voice"),
                    delegate
                    {
                        voiceEngine.SpeakWithVoice(I18n.T("你好呀，我是", "Hi, I'm ") + lb.Name + I18n.T("，有事随时吩咐我哦！", ". Just ask if you need anything!"),
                            settings.GetVoiceForLeader(lb.Id), settings.GetVoiceRateForLeader(lb.Id));
                    }));
            }

            TactilePopupMenu.ShowBelow(this, RectangleToScreen(anchor), items, pal, uiScale, S(220));
        }

        void ShowLeaderMoreMenu(LeaderBotView lb, Rectangle anchor)
        {
            if (lb == null) return;
            int idx = GetLeaderIndex(lb.Id);
            bool isDocked = IsLeaderDocked(lb.Id);
            bool isMain = IsLeaderMainPet(lb.Id, idx);
            List<TactileMenuItem> items = new List<TactileMenuItem>();
            AddDraftMenuItems(items, lb.Id);
            items.Add(TactileMenuItem.Action(I18n.T("今日收集箱", "Inbox"), delegate { OpenInbox(lb.Id); }));
            items.Add(TactileMenuItem.Action(I18n.T("自动任务", "Scheduled tasks"), delegate { ShowAutomaticTasks(lb.Id); }));
            items.Add(TactileMenuItem.Header(I18n.T("总管管理", "Manage assistant")));
            if (isDocked && !isMain)
            {
                items.Add(TactileMenuItem.Action(I18n.T("收回后台歇着", "Hide from desktop"), delegate
                {
                    if (RequestHideLeaderFromEdge != null) RequestHideLeaderFromEdge(lb.Id);
                    Invalidate();
                }));
            }
            items.Add(TactileMenuItem.Action(I18n.T("打开工作守则", "Open instructions"), delegate { OpenHandbookForLeader(lb); }));
            items.Add(TactileMenuItem.Action(I18n.T("修改名字与职责", "Edit name and role"), delegate { PromptEditLeaderProfileDialog(lb); }));
            items.Add(TactileMenuItem.Action(I18n.T("新开一段对话", "New chat"), delegate { StartNewConversationForLeader(lb); }));
            items.Add(TactileMenuItem.Action(I18n.T("打包萌宠蛋", "Export pet egg"), delegate { if (RequestExportPetEgg != null) RequestExportPetEgg(lb.Id); }));
            items.Add(TactileMenuItem.Separator());
            items.Add(TactileMenuItem.Action(I18n.T("在网页看完整台账", "Open HiveNex dashboard (Chinese)"), delegate
            {
                if (RequestOpenWorkbench != null) RequestOpenWorkbench();
                else if (hiveEngine != null) hiveEngine.OpenFullWorkbench();
            }));
            TactilePopupMenu.ShowBelow(this, RectangleToScreen(anchor), items, pal, uiScale, S(196));
        }

        void ShowRosterLeaderContextMenu(LeaderBotView lb, int idx, Point screenPt)
        {
            if (lb == null) return;
            List<TactileMenuItem> items = new List<TactileMenuItem>();

            bool isMain = IsLeaderMainPet(lb.Id, idx);
            bool isDocked = IsLeaderDocked(lb.Id);

            items.Add(TactileMenuItem.Action(
                I18n.T("设为桌面主宠", "Make main pet"),
                delegate
                {
                    if (RequestPromoteLeaderToMain != null) RequestPromoteLeaderToMain(lb.Id);
                },
                rightHint: isMain ? I18n.T("当前主宠", "Main pet") : null,
                isEnabled: !isMain,
                bold: true));

            if (isDocked && !isMain)
            {
                items.Add(TactileMenuItem.Action(I18n.T("收回后台歇着", "Hide from desktop"), delegate
                {
                    if (RequestHideLeaderFromEdge != null) RequestHideLeaderFromEdge(lb.Id);
                    Invalidate();
                }));
            }
            else
            {
                items.Add(TactileMenuItem.Action(I18n.T("派去边缘", "Dock"), delegate
                {
                    Point avatar = new Point(rRosterListViewport.Left + S(14) * 2 + S(42) / 2,
                        rRosterListViewport.Top + S(6) + idx * (rosterRowH + S(6)) + rosterRowH / 2 - rosterScroll.OffsetPx);
                    if (RequestDeployLeaderToEdge != null) RequestDeployLeaderToEdge(lb.Id,
                        rRosterListViewport.Contains(avatar) ? PointToScreen(avatar) : screenPt);
                    Invalidate();
                }));
            }

            items.Add(TactileMenuItem.Separator());
            items.Add(TactileMenuItem.Action(I18n.T("打开工作守则", "Open instructions"), delegate { OpenHandbookForLeader(lb); }));
            items.Add(TactileMenuItem.Action(I18n.T("修改名字与职责", "Edit name and role"), delegate { PromptEditLeaderProfileDialog(lb); }));
            items.Add(TactileMenuItem.Action(I18n.T("新开一段对话", "New chat"), delegate { StartNewConversationForLeader(lb); }));
            items.Add(TactileMenuItem.Action(I18n.T("打包萌宠蛋", "Export pet egg"), delegate { if (RequestExportPetEgg != null) RequestExportPetEgg(lb.Id); }));
            items.Add(TactileMenuItem.Separator());

            bool isPrimary = IsPrimarySecretary(lb);
            items.Add(TactileMenuItem.Action(
                I18n.T("删除助手和对话", "Delete assistant and chats"),
                delegate { PromptDismissLeader(lb); },
                rightHint: isPrimary ? I18n.T("主助理", "Main assistant") : null,
                isEnabled: !isPrimary,
                isDanger: true));

            TactilePopupMenu.ShowAt(this, screenPt, items, pal, uiScale, S(192));
        }

        void OpenHandbookForLeader(LeaderBotView lb)
        {
            if (lb == null) return;
            if (hiveEngine == null || !hiveEngine.IsReady)
            {
                SetComposerHint(I18n.T("后台助理就绪后即可打开「", "Wait for the connection to open instructions for ") + lb.Name + I18n.T("」的工作守则", "."), false);
                return;
            }
            SetComposerHint(I18n.T("正在打开「", "Opening instructions for ") + lb.Name + I18n.T("」的工作守则...", "…"), false);
            hiveEngine.OpenOrExportLeaderHandbookAsync(lb.Id, true, delegate(string mdPath, string err)
            {
                RunOnUi(delegate
                {
                    if (!string.IsNullOrEmpty(err))
                        SetComposerHint(I18n.T("打开工作守则未成功：", "Could not open instructions · ") + err, true);
                    else
                        SetComposerHint(I18n.T("已打开工作守则，修改保存后立刻生效", "Instructions opened. Save to apply changes."), false);
                });
            });
        }

        void PromptEditLeaderProfileDialog(LeaderBotView lb)
        {
            if (lb == null) return;
            bool wasTop = TopMost;
            string nextName, nextRole;
            bool confirmed;
            try
            {
                TopMost = false;
                float dlgDpi = Math.Max(uiScale, realDpi);
                confirmed = TactileDialog.ShowEditLeader(this, pal, dlgDpi, lb.Name, lb.Role, out nextName, out nextRole);
            }
            finally { TopMost = wasTop; }

            if (!confirmed) return;

            if (hiveEngine == null || !hiveEngine.IsReady)
            {
                lb.Name = nextName;
                lb.Role = nextRole;
                SetComposerHint(I18n.T("已更新「", "Updated name and role for ") + nextName + I18n.T("」的名字与职责", "."), false);
                Invalidate();
                return;
            }

            string targetId = lb.Id;
            string storedName = nextName == lb.Name ? lb.OriginalName : nextName;
            string storedRole = nextRole == lb.Role ? lb.OriginalRole : nextRole;
            hiveEngine.UpdateLeaderProfileAsync(targetId, storedName, storedRole, delegate(bool ok, string msg)
            {
                RunOnUi(delegate
                {
                    if (!ok)
                    {
                        SetComposerHint(I18n.T("修改未成功：", "Could not update · ") + (string.IsNullOrEmpty(msg) ? I18n.T("请稍后再试", "Try again later.") : msg), true);
                        return;
                    }
                    lb.Name = storedName;
                    lb.Role = storedRole;
                    SetComposerHint(I18n.T("已更新「", "Updated name and role for ") + nextName + I18n.T("」的名字与职责", "."), false);
                    NotifyChanged();
                    Invalidate();
                });
            });
        }

        void PromptDismissLeader(LeaderBotView lb)
        {
            if (lb == null || IsPrimarySecretary(lb)) return;
            if (hiveEngine != null && !hiveEngine.IsReady)
            { SetComposerHint(I18n.T("助手还未连接，无法删除", "Connect before deleting."), true); return; }
            bool wasTop = TopMost;
            bool confirmed;
            try
            {
                TopMost = false;
                float dlgDpi = Math.Max(uiScale, realDpi);
                confirmed = TactileDialog.ShowConfirm(
                    this, pal, dlgDpi,
                    I18n.T("删除助手和对话", "Delete assistant and chats"),
                    I18n.T("删除「", "Delete “") + lb.Name + I18n.T("」及其专属团队，将停止相关任务并删除对话、记忆和资料索引。此操作无法撤销。\n\n如果只想让它离开屏幕，请取消并选择收回后台。", "” and the team? This stops their tasks and deletes chats, memories and indexes. This cannot be undone.\n\nTo hide the assistant instead, cancel and choose Hide from desktop."),
                    I18n.T("确认删除", "Delete"), I18n.T("取消", "Cancel"), true);
            }
            finally { TopMost = wasTop; }

            if (!confirmed) return;

            if (hiveEngine == null)
            {
                previewLeaders.Remove(lb);
                EnsureSelectedLeaderValid(false);
                drafts.RemoveAll(delegate(ChatDraft d) { return d.Bot == lb.Id; });
                SetComposerHint(I18n.T("已删除「", "Deleted “") + lb.Name + I18n.T("」", "”"), false);
                Invalidate();
                return;
            }

            string targetId = lb.Id;
            string removedName = lb.Name;
            hiveEngine.DismissLeaderAsync(targetId, delegate(bool ok, string msg)
            {
                RunOnUi(delegate
                {
                    if (!ok)
                    {
                        SetComposerHint(I18n.T("删除未完成，请刷新列表核对。 ", "Deletion not confirmed. Refresh to check. ") + (string.IsNullOrEmpty(msg) ? I18n.T("请稍后再试", "Try again later.") : msg), true);
                        return;
                    }
                    settings.EdgeDockedLeaders.Remove(targetId);
                    EnsureSelectedLeaderValid(true);
                    drafts.RemoveAll(delegate(ChatDraft d) { return d.Bot == targetId; });
                    SetComposerHint(I18n.T("已删除「", "Deleted “") + removedName + I18n.T("」", "”"), false);
                    NotifyChanged();
                    Invalidate();
                });
            });
        }

        void ShowMarketImportMenu(Rectangle anchor)
        {
            List<TactileMenuItem> items = new List<TactileMenuItem>();
            items.Add(TactileMenuItem.Header(I18n.T("选择导入方式", "Choose import type")));
            items.Add(TactileMenuItem.Action(I18n.T("导入萌宠蛋...", "Import pet egg…"), delegate { OpenImportPetEggDialog(); }, rightHint: I18n.T("萌宠包", "Pet package")));
            items.Add(TactileMenuItem.Separator());
            items.Add(TactileMenuItem.Action(I18n.T("导入角色工作守则...", "Import instructions…"), delegate { OpenImportMarkdownRoleFileDialog(); }, rightHint: I18n.T("守则文档", "Instructions")));
            items.Add(TactileMenuItem.Action(I18n.T("导入专家团文件夹...", "Import team folder…"), delegate { OpenImportMarkdownTeamFolderDialog(); }, rightHint: I18n.T("文件夹", "Folder")));
            TactilePopupMenu.ShowBelow(this, RectangleToScreen(anchor), items, pal, uiScale, S(236));
        }

        void OpenImportPetEggDialog()
        {
            bool wasTop = TopMost;
            try
            {
                TopMost = false;
                using (OpenFileDialog dlg = new OpenFileDialog
                {
                    Title = I18n.T("选择要领养的萌宠蛋或角色守则文件", "Choose a pet egg or instructions"),
                    Filter = I18n.T("萌宠蛋与角色守则 (*.petegg.json;*.md;*.markdown)|*.petegg.json;*.md;*.markdown|萌宠蛋文件 (*.petegg.json;*.json)|*.petegg.json;*.json|所有文件 (*.*)|*.*", "Pet eggs and instructions (*.petegg.json;*.md;*.markdown)|*.petegg.json;*.md;*.markdown|Pet eggs (*.petegg.json;*.json)|*.petegg.json;*.json|All files (*.*)|*.*"),
                    CheckFileExists = true
                })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.FileName))
                    {
                        if (IsMarkdownRoleExtension(dlg.FileName))
                            ImportMarkdownRoleOrTeamInStudio(dlg.FileName);
                        else if (RequestAdoptPetEggFile != null)
                            RequestAdoptPetEggFile(dlg.FileName);
                    }
                }
            }
            catch { }
            finally { TopMost = wasTop; }
        }

        void OpenImportMarkdownRoleFileDialog()
        {
            bool wasTop = TopMost;
            try
            {
                TopMost = false;
                using (OpenFileDialog dlg = new OpenFileDialog
                {
                    Title = I18n.T("选择角色工作守则文件", "Choose instructions"),
                    Filter = I18n.T("工作守则文件 (*.md;*.markdown)|*.md;*.markdown|所有文件 (*.*)|*.*", "Markdown (*.md;*.markdown)|*.md;*.markdown|All files (*.*)|*.*"),
                    CheckFileExists = true
                })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.FileName))
                        ImportMarkdownRoleOrTeamInStudio(dlg.FileName);
                }
            }
            catch { }
            finally { TopMost = wasTop; }
        }

        void OpenImportMarkdownTeamFolderDialog()
        {
            bool wasTop = TopMost;
            try
            {
                TopMost = false;
                using (FolderBrowserDialog dlg = new FolderBrowserDialog
                {
                    Description = I18n.T("选择包含角色工作守则的专家团文件夹", "Choose a team folder with instructions"),
                    ShowNewFolderButton = false
                })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
                        ImportMarkdownRoleOrTeamInStudio(dlg.SelectedPath);
                }
            }
            catch { }
            finally { TopMost = wasTop; }
        }

        bool SaveAndDressSprite(PetSpec created, byte[] png, string targetId)
        {
            try
            {
                created.SpritePath = petLibrary.SaveSpritePng(created.Id, png);
                if (!petLibrary.AddAndSave(created)) throw new IOException();
            }
            catch
            {
                lblPaintStatus.ForeColor = pal.Danger;
                lblPaintStatus.Text = I18n.T("造型未保存，请检查文件占用或磁盘空间后重试", "Could not save. Check file access or free space.");
                return false;
            }

            // 生成过程可能较长。只给发起请求的助手换装，被移除的助手不再重新绑定。
            LeaderBotView target = GetDisplayLeaders().Find(delegate(LeaderBotView item) { return item.Id == targetId; });
            if (target != null || (string.IsNullOrEmpty(targetId) && GetDisplayLeaders().Count == 0))
            {
                ApplyPetLookToLeader(created.Id, target);
                if (targetId == dressTargetLeaderId) queuedDemo = "juggle";
            }
            NotifyChanged();
            lblPaintStatus.ForeColor = settings.LastSaveFailed ? pal.Danger : pal.Success;
            lblPaintStatus.Text = settings.LastSaveFailed ? I18n.T("造型已存入造型库，换装偏好未保存", "Look saved. Could not update your preference.") :
                target == null ? I18n.T("已存入造型库，可随时选择", "Saved to your collection.") :
                I18n.T("「", "“") + target.Name + I18n.T("」已换上「", "” is wearing “") + created.GetName(settings.Language) + I18n.T("」，并已存入造型库", "”. Saved to your collection.");
            return !settings.LastSaveFailed;
        }

        void ImportLocalSpritePet()
        {
            bool wasTop = TopMost;
            try
            {
                TopMost = false;
                using (OpenFileDialog dlg = new OpenFileDialog
                {
                    Title = I18n.T("选择一张宠物图片（自动去背景变身桌宠）", "Choose a pet image for background removal"),
                    Filter = I18n.T("图片文件 (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp", "Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp"),
                    CheckFileExists = true
                })
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        byte[] cutout = SpriteCutout.ProcessToTransparentPng(File.ReadAllBytes(dlg.FileName), 220);
                        if (cutout == null || cutout.Length <= 64)
                            throw new InvalidDataException();
                        string baseName = Path.GetFileNameWithoutExtension(dlg.FileName);
                        if (baseName.Length > 8) baseName = baseName.Substring(0, 8);
                        PetSpec created = PetSpec.FromSpriteImage(baseName, I18n.T("本地图片 · 自动去底", "Local image · Background removed"), "", "");
                        LeaderBotView target = GetDressTargetLeader();
                        SaveAndDressSprite(created, cutout, target == null ? "" : target.Id);
                    }
                }
            }
            catch
            {
                lblPaintStatus.ForeColor = pal.Danger;
                lblPaintStatus.Text = I18n.T("无法读取图片，请确认文件可打开且为 PNG、JPEG 或 BMP 格式", "Choose a readable PNG, JPEG or BMP image.");
            }
            finally { TopMost = wasTop; }
        }

        // ==================== SCROLLBARS, WHEEL & MOUSE INTERACTION ====================

        TactileScrollState[] GetActiveTabScrolls()
        {
            if (scrollGroups == null)
                scrollGroups = new[] {
                    new[] { rosterScroll, chatScroll }, new[] { marketOfficialScroll },
                    new[] { dressPetsScroll }, new[] { dressActionsScroll }, new[] { dressWorkshopScroll },
                    new[] { prefsScroll }, new[] { a2aScroll }
                };
            int group = activeTab == 2 ? 2 + dressSubView : (activeTab < 2 ? activeTab : activeTab + 2);
            return scrollGroups[group];
        }

        void SyncChildScrollOffset(TactileScrollState s)
        {
            if (s == dressWorkshopScroll) workshopCanvas.Top = -dressWorkshopScroll.OffsetPx;
            else if (s == prefsScroll) prefsCanvas.Top = -prefsScroll.OffsetPx;
        }

        internal bool RouteMouseWheel(Point pt, int delta)
        {
            if (delta == 0) return false;
            if (activeTab == 2 && rStagePlay.Contains(pt))
            {
                stageWheel += delta;
                WakeAnimTimer();
                return true;
            }

            bool handled = false;
            if (activeTab == 0)
            {
                if (rRosterListViewport.Contains(pt)) handled = rosterScroll.OnWheel(delta);
                else if (rChatStreamViewport.Contains(pt))
                {
                    if (chatSelectBox.Visible) DismissChatSelectBox();
                    handled = chatScroll.OnWheel(delta);
                }
            }
            else if (activeTab == 1)
            {
                if (rMarketOfficialCard.Contains(pt)) handled = marketOfficialScroll.OnWheel(delta);
            }
            else if (activeTab == 2)
            {
                if (dressSubView == 0 && (rPetGridViewport.Contains(pt) || rPetScrollTrack.Contains(pt)))
                    handled = dressPetsScroll.OnWheel(delta);
                else if (dressSubView == 1 && (rActionGridViewport.Contains(pt) || rActionScrollTrack.Contains(pt)))
                    handled = dressActionsScroll.OnWheel(delta);
                else if (dressSubView == 2 && (workshopViewport.Bounds.Contains(pt) || rWorkshopScrollTrack.Contains(pt)))
                    handled = dressWorkshopScroll.OnWheel(delta);
            }
            else if (activeTab == 4)
            {
                if (pt.X >= rSidebar.Right) handled = a2aScroll.OnWheel(delta);
            }
            else if (activeTab == 3)
            {
                if (pt.X >= rSidebar.Right) handled = prefsScroll.OnWheel(delta);
            }

            if (handled)
                WakeAnimTimer();
            return handled;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!wheelFilterAdded) RouteMouseWheel(e.Location, e.Delta);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Point pt = e.Location;

            // Dismiss inline bubble selection whenever user clicks outside chatSelectBox
            if (chatSelectBox.Visible)
                DismissChatSelectBox();

            // 1. Check genuinely draggable tactile scrollbars FIRST!
            if (e.Button == MouseButtons.Left)
            {
                TactileScrollState[] scrolls = GetActiveTabScrolls();
                for (int i = 0; i < scrolls.Length; i++)
                {
                    if (scrolls[i].OnMouseDown(pt, e.Button))
                    {
                        activeDragScroll = scrolls[i];
                        Capture = true;
                        SyncChildScrollOffset(activeDragScroll);
                        WakeAnimTimer();
                        Invalidate();
                        return;
                    }
                }
            }

            // 2. Window chrome controls
            if (e.Button == MouseButtons.Left)
            {
                if (rCloseBtn.Contains(pt)) { Hide(); return; }
                if (rMaxBtn.Contains(pt)) { ToggleMaximizeRestore(); return; }
                if (rMinBtn.Contains(pt)) { WindowState = FormWindowState.Minimized; return; }
                if (languageButton.Contains(pt)) { ShowLanguages(); return; }
            }

            if (e.Button == MouseButtons.Left)
            {
                if (rCommonActions[0].Contains(pt)) { if (RequestQuickChat != null) RequestQuickChat(selectedLeaderId); return; }
                if (rCommonActions[1].Contains(pt)) { if (RequestClipboard != null) RequestClipboard(); return; }
                if (rCommonActions[2].Contains(pt)) { SelectTab(6); return; }
            }
            else if (e.Button != MouseButtons.Right || (activeTab != 0 && activeTab != 2)) return;

            // 当前页的名单、筛选和分区在侧栏内。先分派，再处理空白处拖动。
            if (sectionBounds.Contains(pt))
            {
                if (activeTab == 0) HandleChatMouseDown(pt, e.Button, e.Clicks);
                else if (e.Button == MouseButtons.Left)
                {
                    if (activeTab == 1) HandleMarketMouseDown(pt);
                    else if (activeTab == 2) HandleDressMouseDown(pt, e.Button);
                    else if (activeTab == 3) HandlePrefsHeaderMouseDown(pt);
                    else if (activeTab == 4) HandleA2AMouseDown(pt);
                }
                return;
            }
            if (e.Button == MouseButtons.Right && rSidebar.Contains(pt)) return;

            // 鼠标和窗口内按键使用同一份页面顺序。
            int bookmark = BookmarkAt(pt);
            if (bookmark >= 0) { ChooseBookmark(bookmark); return; }

            for (int m = 0; m < 3; m++)
            {
                if (rMoodSwatches[m].Contains(pt))
                {
                    settings.ThemeMode = m;
                    ApplyPaletteForMode(m);
                    NotifyChanged();
                    return;
                }
            }
            if (rPauseBtn.Contains(pt)) { if (RequestTogglePause != null) RequestTogglePause(); return; }
            if (rQuitBtn.Contains(pt)) { if (RequestExit != null) RequestExit(); return; }

            // Double-clicking the top header bar inside the left rail toggles Maximize / Restore cleanly
            if (e.Button == MouseButtons.Left && e.Clicks == 2 && rDragTop.Contains(pt) && rSidebar.Contains(pt))
            {
                ToggleMaximizeRestore();
                return;
            }

            // Empty left rail drags the window effortlessly when not maximized!
            if (rSidebar.Contains(pt))
            {
                if (e.Button == MouseButtons.Left && WindowState == FormWindowState.Normal)
                {
                    draggingWindow = true;
                    dragOffset = pt;
                }
                return;
            }

            // 4. Tab-specific handlers
            if (activeTab == 0) { if (HandleChatMouseDown(pt, e.Button, e.Clicks)) return; }
            else if (activeTab == 1) { if (HandleMarketMouseDown(pt)) return; }
            else if (activeTab == 2) { if (HandleDressMouseDown(pt, e.Button)) return; }
            else if (activeTab == 4) { if (HandleA2AMouseDown(pt)) return; }
            else if (activeTab == 3) { if (HandlePrefsHeaderMouseDown(pt)) return; }

            // Top drag strip: double-click toggles Maximize/Restore; single drag moves window when Normal
            if (e.Button == MouseButtons.Left && rDragTop.Contains(pt))
            {
                if (e.Clicks == 2)
                {
                    ToggleMaximizeRestore();
                    return;
                }
                if (WindowState == FormWindowState.Normal)
                {
                    draggingWindow = true;
                    dragOffset = pt;
                }
            }
        }

        bool HandleChatMouseDown(Point pt, MouseButtons btn, int clicks)
        {
            if (btn == MouseButtons.Left && rRosterAddBtn.Contains(pt)) { if (RequestCreateLeader != null) RequestCreateLeader(); return true; }

            // Roster leader rows (left click: select + drag-out-to-edge; right click: full leader context menu!)
            if (rRosterListViewport.Contains(pt))
            {
                int idx = HitTestRosterIndex(pt);
                if (idx >= 0)
                {
                    List<LeaderBotView> leaders = GetDisplayLeaders();
                    LeaderBotView lb = leaders[idx];
                    SelectLeaderById(lb.Id);
                    if (btn == MouseButtons.Right)
                    {
                        ShowRosterLeaderContextMenu(lb, idx, Cursor.Position);
                    }
                    else if (btn == MouseButtons.Left)
                    {
                        leaderDragBotId = lb.Id;
                        leaderDragName = lb.Name;
                        leaderDragSpec = petLibrary.FindById(settings.GetPetForLeader(lb.Id, idx));
                        leaderDragStart = pt;
                        leaderDragActive = false;
                        leaderDragOutside = false;
                        Capture = true;
                    }
                    return true;
                }
                return false;
            }

            // Right-click inside chat stream -> WeChat-grade tactile bubble context menu!
            if (btn == MouseButtons.Right && rChatStreamViewport.Contains(pt))
            {
                if (chatLayoutDirty) RebuildChatLayouts();
                int baseX = rChatStreamViewport.Left;
                int scrollOff = chatScroll.OffsetPx;
                int baseY = rChatStreamViewport.Top - scrollOff;
                int vpH = rChatStreamViewport.Height;
                int cullPad = S(16);
                for (int i = 0; i < chatLayouts.Count; i++)
                {
                    ChatBubbleLayout lay = chatLayouts[i];
                    if (lay.Top + lay.Height < scrollOff - cullPad) continue;
                    if (lay.Top > scrollOff + vpH + cullPad) break;
                    Rectangle bubR = new Rectangle(baseX + lay.BubbleRect.X, baseY + lay.BubbleRect.Y, lay.BubbleRect.Width, lay.BubbleRect.Height);
                    if (bubR.Contains(pt))
                    {
                        ShowChatBubbleContextMenu(lay, pt, Cursor.Position);
                        return true;
                    }
                }
                return true;
            }

            if (btn != MouseButtons.Left) return false;

            if (rNewChat.Contains(pt)) { StartNewConversationForSelectedLeader(); return true; }
            if (rHistory.Contains(pt)) { ShowChatHistory(); return true; }

            // Demo Mode Banner CTA -> jump directly to Tab 3 section 0 (大模型连接)
            if (!rDemoBannerBtn.IsEmpty && rDemoBannerBtn.Contains(pt))
            {
                pendingPrefsSection = 0;
                SelectTab(3);
                return true;
            }

            // Right header controls
            LeaderBotView sel = GetSelectedLeader();
            if (sel != null)
            {
                if (!rChatHdrHelperBadge.IsEmpty && rChatHdrHelperBadge.Contains(pt))
                {
                    if (RequestOpenWorkTrace != null) RequestOpenWorkTrace(sel.Id);
                    return true;
                }
                if (rChatHdrDeployBtn.Contains(pt))
                {
                    bool isDocked = IsLeaderDocked(sel.Id);
                    if (isDocked)
                    {
                        if (RequestPromoteLeaderToMain != null) RequestPromoteLeaderToMain(sel.Id);
                    }
                    else
                    {
                        if (RequestDeployLeaderToEdge != null) RequestDeployLeaderToEdge(sel.Id, DispatchOrigin());
                    }
                    Invalidate();
                    return true;
                }
                if (rChatHdrPetBtn.Contains(pt)) { ShowLeaderPetPickerMenu(sel, rChatHdrPetBtn); return true; }
                if (rChatHdrVoiceBtn.Contains(pt)) { ShowLeaderVoiceMenu(sel, rChatHdrVoiceBtn); return true; }
                if (rChatHdrMoreBtn.Contains(pt)) { ShowLeaderMoreMenu(sel, rChatHdrMoreBtn); return true; }
            }

            if (rManageAttachments.Contains(pt) && AttachmentCount > 0) { ManageAttachments(); return true; }
            // Composer buttons & attachment remove chips
            for (int i = 0; i < rAttachmentChipDel.Count && i < AttachmentCount; i++)
            {
                if (rAttachmentChipDel[i].Contains(pt))
                {
                    RemoveAttachment(AttachmentPath(i));
                    return true;
                }
            }
            if (pendingPicture != null && rAttachmentChips.Count > 0 && rAttachmentChips[0].Contains(pt))
            {
                if (!PictureInspector.Open(this, chatInput, pendingPicture.ImagePng, pal, uiScale))
                    SetComposerHint(I18n.T("图片预览失败，请重新粘贴", "Preview failed. Paste the image again."), true);
                return true;
            }
            if (rComposerAttachBtn.Contains(pt)) { PickAttachmentsDialog(); return true; }
            if (rComposerVoiceBtn.Contains(pt)) { ToggleComposerVoiceDictation(); return true; }
            if (rComposerSendBtn.Contains(pt))
            {
                if (IsSelectedLeaderBusy()) StopSelectedLeaderTurn();
                else SendCurrentChatMessage();
                return true;
            }
            if (ShouldShowScrollToBottomPill() && rChatScrollBottomBtn.Contains(pt))
            {
                chatScroll.ScrollToBottom(true);
                WakeAnimTimer();
                InvalidateChatStreamRegion();
                return true;
            }
            if (rComposerCard.Contains(pt)) { chatInput.Focus(); return true; }

            // Conversation stream hits (starters, 复制/朗读/重试/检查模型/team card/links/artifacts, select)
            if (rChatStreamViewport.Contains(pt))
            {
                List<AssistantMessageView> msgs = GetCurrentChatMessages();
                if (msgs == null || msgs.Count == 0)
                {
                    for (int i = 0; i < 3; i++)
                        if (rChatStarterBtns[i].Contains(pt)) { SendStarterPrompt(ChatStarterPrompts[i]); return true; }
                    return true;
                }

                if (chatLayoutDirty) RebuildChatLayouts();
                int baseX = rChatStreamViewport.Left;
                int scrollOff = chatScroll.OffsetPx;
                int baseY = rChatStreamViewport.Top - scrollOff;
                int vpH = rChatStreamViewport.Height;
                int cullPad = S(16);
                for (int i = 0; i < chatLayouts.Count; i++)
                {
                    ChatBubbleLayout lay = chatLayouts[i];
                    if (lay.Top + lay.Height < scrollOff - cullPad) continue;
                    if (lay.Top > scrollOff + vpH + cullPad) break;

                    if (!lay.ErrorRetryRect.IsEmpty)
                    {
                        Rectangle rr = new Rectangle(baseX + lay.ErrorRetryRect.X, baseY + lay.ErrorRetryRect.Y, lay.ErrorRetryRect.Width, lay.ErrorRetryRect.Height);
                        if (rr.Contains(pt)) { RetryErrorBubble(i); return true; }
                        Rectangle cmr = new Rectangle(baseX + lay.ErrorCheckModelRect.X, baseY + lay.ErrorCheckModelRect.Y, lay.ErrorCheckModelRect.Width, lay.ErrorCheckModelRect.Height);
                        if (cmr.Contains(pt)) { pendingPrefsSection = 0; SelectTab(3); return true; }
                    }
                    if (!lay.TeamAcceptRect.IsEmpty)
                    {
                        Rectangle ta = new Rectangle(baseX + lay.TeamAcceptRect.X, baseY + lay.TeamAcceptRect.Y, lay.TeamAcceptRect.Width, lay.TeamAcceptRect.Height);
                        if (ta.Contains(pt)) { DecideInlineTeamPart(lay.Msg, true); return true; }
                        Rectangle td = new Rectangle(baseX + lay.TeamDeclineRect.X, baseY + lay.TeamDeclineRect.Y, lay.TeamDeclineRect.Width, lay.TeamDeclineRect.Height);
                        if (td.Contains(pt)) { DecideInlineTeamPart(lay.Msg, false); return true; }
                    }
                    for (int li = 0; li < lay.LinkHits.Count; li++)
                    {
                        Rectangle lr = new Rectangle(baseX + lay.LinkHits[li].Rect.X, baseY + lay.LinkHits[li].Rect.Y, lay.LinkHits[li].Rect.Width, lay.LinkHits[li].Rect.Height);
                        if (lr.Contains(pt))
                        {
                            OpenSafeHttpUrl(lay.LinkHits[li].Url);
                            return true;
                        }
                    }
                    if (!lay.CopyBtnRect.IsEmpty)
                    {
                        Rectangle cr = new Rectangle(baseX + lay.CopyBtnRect.X, baseY + lay.CopyBtnRect.Y, lay.CopyBtnRect.Width, lay.CopyBtnRect.Height);
                        if (cr.Contains(pt))
                        {
                            CopyChatBubbleMessage(lay.Msg);
                            return true;
                        }
                    }
                    if (!lay.SpeakBtnRect.IsEmpty)
                    {
                        Rectangle sr = new Rectangle(baseX + lay.SpeakBtnRect.X, baseY + lay.SpeakBtnRect.Y, lay.SpeakBtnRect.Width, lay.SpeakBtnRect.Height);
                        if (sr.Contains(pt))
                        {
                            ToggleSpeakChatMessage(lay.Msg);
                            return true;
                        }
                    }
                    for (int a = 0; a < lay.ArtifactRects.Count; a++)
                    {
                        Rectangle ar = new Rectangle(baseX + lay.ArtifactRects[a].X, baseY + lay.ArtifactRects[a].Y, lay.ArtifactRects[a].Width, lay.ArtifactRects[a].Height);
                        if (ar.Contains(pt))
                        {
                            OpenArtifactTarget(sel != null ? sel.Id : "", lay.ArtifactTargets[a]);
                            return true;
                        }
                    }
                    if (!lay.TextRect.IsEmpty)
                    {
                        Rectangle bubR = new Rectangle(baseX + lay.BubbleRect.X, baseY + lay.BubbleRect.Y, lay.BubbleRect.Width, lay.BubbleRect.Height);
                        Rectangle textR = new Rectangle(baseX + lay.TextRect.X, baseY + lay.TextRect.Y, lay.TextRect.Width, lay.TextRect.Height);
                        if (clicks == 2 && bubR.Contains(pt))
                        {
                            ActivateChatSelectBox(lay, pt, true);
                            return true;
                        }
                        if (clicks == 1 && textR.Contains(pt))
                        {
                            bubbleDragPending = true;
                            bubbleDragLayoutIndex = i;
                            bubbleDragStartClient = pt;
                            return true;
                        }
                    }
                }
                return true;
            }
            return false;
        }

        int HitTestOfficialHireIndex(Point pt)
        {
            if (!rMarketOfficialViewport.Contains(pt) || pt.X < rMarketOfficialViewport.Right - S(16) - S(OfficialHireBtnW)) return -1;
            List<OfficialMarketItem> filtered = GetFilteredOfficialMarketItems();
            int rowH = officialRowHeight;
            int relY = pt.Y - rMarketOfficialViewport.Top + marketOfficialScroll.OffsetPx;
            if (relY < 0) return -1;
            int idx = relY / rowH;
            if (idx < 0 || idx >= filtered.Count) return -1;
            int ry = rMarketOfficialViewport.Top + idx * rowH - marketOfficialScroll.OffsetPx;
            Rectangle hireR = new Rectangle(rMarketOfficialViewport.Right - S(16) - S(OfficialHireBtnW), ry + (rowH - S(OfficialHireBtnH)) / 2, S(OfficialHireBtnW), S(OfficialHireBtnH));
            return hireR.Contains(pt) ? idx : -1;
        }

        int HitTestTwoColCard(Point pt, Rectangle vp, int count, int cardH, int gapX, int gapY, int scrollOff, out Rectangle hitCard)
        {
            hitCard = Rectangle.Empty;
            if (!vp.Contains(pt) || count <= 0) return -1;
            int cardW = (vp.Width - gapX - S(4)) / 2;
            if (cardH <= 0 || cardW <= 0) return -1;
            int x = vp.Left + S(2), y = vp.Top + S(4) - scrollOff;
            if (pt.X < x || pt.Y < y) return -1;
            int col = (pt.X - x) / (cardW + gapX), row = (pt.Y - y) / (cardH + gapY);
            int index = row * 2 + col;
            if (col >= 2 || index >= count) return -1;
            Rectangle rect = new Rectangle(x + col * (cardW + gapX), y + row * (cardH + gapY), cardW, cardH);
            if (!rect.Contains(pt)) return -1;
            hitCard = rect;
            return index;
        }

        bool HandleMarketMouseDown(Point pt)
        {
            if (rMarketImportEggBtn.Contains(pt)) { ShowMarketImportMenu(rMarketImportEggBtn); return true; }
            if (rMarketRefreshBtn.Contains(pt)) { EnsureOfficialMarketLoaded(true); return true; }
            for (int c = 0; c < 5; c++)
            {
                if (rMarketCatBtns[c].Contains(pt))
                {
                    if (marketCategoryFilter != c)
                    {
                        marketCategoryFilter = c;
                        marketOfficialScroll.Reset();
                        Invalidate();
                    }
                    return true;
                }
            }

            for (int i = 0; i < ExpertPacks.Length; i++)
            {
                if (rPackListenBtns[i].Contains(pt))
                {
                    if (voiceEngine != null) voiceEngine.SpeakWithVoice(ExpertPacks[i].VoiceSample, settings.VoiceName, settings.GetVoiceRate());
                    return true;
                }
                if (rPackLaunchBtns[i].Contains(pt))
                {
                    ExpertPackDef pack = ExpertPacks[i];
                    LeaderBotView leader = FindMarketLeader("pack:" + pack.PackId, pack.Name);
                    if (leader != null) OpenForLeader(leader.Id);
                    else if (RequestLaunchExpertPack != null) RequestLaunchExpertPack(pack.PackId);
                    return true;
                }
            }

            int hireIdx = HitTestOfficialHireIndex(pt);
            if (hireIdx >= 0)
            {
                List<OfficialMarketItem> filtered = GetFilteredOfficialMarketItems();
                if (hireIdx < filtered.Count)
                {
                    OfficialMarketItem item = filtered[hireIdx];
                    if (RequestHireOfficial != null) RequestHireOfficial(item.Id, item.OriginalName);
                }
                return true;
            }
            return false;
        }

        bool HandleDressMouseDown(Point pt, MouseButtons btn)
        {
            if (!rDressLeaderPill.IsEmpty && rDressLeaderPill.Contains(pt))
            {
                ShowDressLeaderPickerMenu(rDressLeaderPill);
                return true;
            }
            if (rSoundBtn.Contains(pt)) { TriggerActionDemo("squeak"); return true; }
            for (int i = 0; i < 4; i++)
                if (rStageQuickBtns[i].Contains(pt)) { TriggerActionDemo(qDemos1[i]); return true; }
            for (int i = 0; i < 3; i++)
                if (rStageQuickBtns2[i].Contains(pt)) { TriggerActionDemo(qDemos2[i]); return true; }
            if (rStageRandomBtn.Contains(pt)) { TriggerRandomActionDemo(); return true; }

            if (rStagePlay.Contains(pt))
            {
                stageMouse = new Point(pt.X - rStagePlay.Left, pt.Y - rStagePlay.Top);
                if (btn == MouseButtons.Left) { stageClicks |= 1; stageDrag.Begin(pt); }
                else if (btn == MouseButtons.Right) stageClicks |= 2;
                else if (btn == MouseButtons.Middle) stageClicks |= 4;
                WakeAnimTimer();
                return true;
            }

            for (int i = 0; i < 3; i++)
                if (rDressSubBtns[i].Contains(pt)) { SelectDressSubView(i); return true; }

            if (dressSubView == 0)
            {
                for (int f = 0; f < 3; f++)
                    if (rPetFilterBtns[f].Contains(pt)) { petFilter = f; dressPetsScroll.Reset(); Invalidate(); return true; }

                IList<PetSpec> list = GetFilteredPets();
                Rectangle cardR;
                int pIdx = HitTestTwoColCard(pt, rPetGridViewport, list.Count, petCardHeight, S(12), S(12), dressPetsScroll.OffsetPx, out cardR);
                if (pIdx >= 0)
                {
                    PetSpec p = list[pIdx];
                    Rectangle delR = new Rectangle(cardR.Right - S(26), cardR.Bottom - S(26), S(20), S(20));
                    if (!p.IsBuiltIn && delR.Contains(pt))
                    {
                        bool confirmed = ShowA2AConfirm(
                            I18n.T("删除自制造型", "Delete custom look"),
                            I18n.T("确定要删除自制造型「", "Delete “") + p.GetName(settings.Language) + I18n.T("」吗？\n使用此造型的助手会恢复默认外观，原始图片不受影响。删除无法撤销。", "”?\nPets wearing it will return to their default look. The original image stays. This cannot be undone."),
                            I18n.T("确认删除", "Delete"), true);
                        if (!confirmed) return true;
                        bool wasActive = (settings.ActivePetId == p.Id);
                        if (!petLibrary.RemoveCustom(p.Id))
                        {
                            TactileDialog.ShowInfo(this, pal, uiScale, I18n.T("未能删除造型", "Could not delete look"), I18n.T("请关闭正在使用图片的程序，再试一次。", "Close any app using this image and try again."));
                            return true;
                        }
                        foreach (string owner in new List<string>(settings.LeaderPetMap.Keys))
                            if (settings.LeaderPetMap[owner] == p.Id) settings.BindPetToLeader(owner, PetSpec.BuiltIn[0].Id);
                        Bitmap tb;
                        if (petThumbs.TryGetValue(p.Id, out tb)) { tb.Dispose(); petThumbs.Remove(p.Id); }
                        if (wasActive) settings.ActivePetId = PetSpec.BuiltIn[0].Id;
                        NotifyChanged();
                        return true;
                    }
                    ApplyPetLookToDressTarget(p.Id);
                    queuedDemo = "juggle";
                    WakeAnimTimer();
                    NotifyChanged();
                    return true;
                }
                if (rRandomPetBtn.Contains(pt) && petLibrary.All.Count > 1)
                {
                    int curIdx = petLibrary.IndexOf(GetDressTargetPet().Id);
                    int next = (curIdx + 1 + actionRng.Next(petLibrary.All.Count - 1)) % petLibrary.All.Count;
                    ApplyPetLookToDressTarget(petLibrary.All[next].Id);
                    queuedDemo = "juggle";
                    WakeAnimTimer();
                    NotifyChanged();
                    return true;
                }
                if (rGoWorkshopBtn.Contains(pt)) { SelectDressSubView(2); return true; }
            }
            else if (dressSubView == 1)
            {
                for (int f = 0; f < 3; f++)
                    if (rActionFilterBtns[f].Contains(pt))
                    {
                        if (actionFilter != f) { actionFilter = f; dressActionsScroll.Reset(); Invalidate(); }
                        return true;
                    }
                if (rActionRandomBtn.Contains(pt)) { TriggerRandomActionDemo(); return true; }

                IList<PetActionItem> list = PetActionCatalog.Filter(actionFilter);
                Rectangle cardR;
                int aIdx = HitTestTwoColCard(pt, rActionGridViewport, list.Count, actionCardHeight, S(12), S(10), dressActionsScroll.OffsetPx, out cardR);
                if (aIdx >= 0) { TriggerActionDemo(list[aIdx].Key); return true; }
            }
            return false;
        }

        bool HandlePrefsHeaderMouseDown(Point pt)
        {
            for (int i = 0; i < 4; i++)
            {
                if (rPrefsJumpBtns[i].Contains(pt))
                {
                    ScrollPrefsToSection(i, true);
                    return true;
                }
            }
            return false;
        }

        bool IsLeaderDragInDeployZone(Point clientPt, Point screenPt)
        {
            if (!ClientRectangle.Contains(clientPt)) return true;
            Rectangle wa = Screen.FromPoint(screenPt).WorkingArea;
            int edgeZone = S(128);
            if (!settings.DockOnLeft)
                return screenPt.X >= wa.Right - edgeZone;
            return screenPt.X <= wa.Left + edgeZone;
        }

        void HideAndDisposeLeaderDragGhost()
        {
            if (leaderDragGhost != null)
            {
                try { leaderDragGhost.HideQuietly(); } catch { }
                try { leaderDragGhost.Dispose(); } catch { }
                leaderDragGhost = null;
            }
        }

        void CancelLeaderDrag()
        {
            bool hadDrag = !string.IsNullOrEmpty(leaderDragBotId) || leaderDragActive || leaderDragGhost != null;
            leaderDragBotId = null;
            leaderDragName = null;
            leaderDragSpec = null;
            leaderDragActive = false;
            leaderDragOutside = false;
            HideAndDisposeLeaderDragGhost();
            if (Capture) Capture = false;
            if (hadDrag)
            {
                Cursor = Cursors.Default;
                if (!IsDisposed && Visible) Invalidate(rRosterPane);
            }
        }

        void FinishLeaderDrag(Point clientPt, Point screenPt)
        {
            string bid = leaderDragBotId;
            string bName = leaderDragName;
            bool wasDrag = leaderDragActive;
            bool inDeployZone = wasDrag && IsLeaderDragInDeployZone(clientPt, screenPt);

            leaderDragBotId = null;
            leaderDragName = null;
            leaderDragSpec = null;
            leaderDragActive = false;
            leaderDragOutside = false;
            HideAndDisposeLeaderDragGhost();
            if (Capture) Capture = false;
            Cursor = Cursors.Default;

            if (inDeployZone && !string.IsNullOrEmpty(bid))
            {
                if (RequestDeployLeaderToEdge != null) RequestDeployLeaderToEdge(bid, screenPt);
                string sideWord = settings.DockOnLeft ? I18n.T("左边缘", "Left edge") : I18n.T("右边缘", "Right edge");
                SetComposerHint(I18n.T("已派「", "Sent “") + (string.IsNullOrWhiteSpace(bName) ? I18n.T("助手", "Assistant") : bName) + I18n.T("」去", " to the ") + sideWord + I18n.T("打横探头值班！", " to peek."), false);
                Invalidate();
            }
            else if (wasDrag)
            {
                Invalidate(rRosterPane);
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture) stageDrag = new PointerDrag();
            if (!suppressLeaderDragCaptureCancel && !Capture && (!string.IsNullOrEmpty(leaderDragBotId) || leaderDragActive))
                CancelLeaderDrag();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            draggingWindow = false;
            pressedId = -1;
            if (e.Button == MouseButtons.Left) stageDrag = new PointerDrag();

            bubbleDragPending = false;
            if (bubbleDragSelecting)
            {
                bubbleDragSelecting = false;
                if (Capture) Capture = false;
                if (chatSelectBox.Visible) chatSelectBox.Focus();
            }

            if (activeDragScroll != null)
            {
                activeDragScroll.OnMouseUp(e.Location);
                activeDragScroll = null;
                Capture = false;
                WakeAnimTimer();
                Invalidate();
            }

            if (!string.IsNullOrEmpty(leaderDragBotId))
                FinishLeaderDrag(e.Location, Cursor.Position);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point pt = e.Location;

            if (bubbleDragSelecting)
            {
                if ((e.Button & MouseButtons.Left) != 0 && chatSelectBox.Visible)
                {
                    int curChar = GetTextBoxCharIndexForClientPoint(pt);
                    ApplyChatSelectRange(bubbleDragAnchorChar, curChar);
                }
                else
                {
                    bubbleDragSelecting = false;
                    if (Capture) Capture = false;
                }
                return;
            }

            if (bubbleDragPending)
            {
                if ((e.Button & MouseButtons.Left) == 0)
                {
                    bubbleDragPending = false;
                    bubbleDragLayoutIndex = -1;
                }
                else
                {
                    int dx = pt.X - bubbleDragStartClient.X, dy = pt.Y - bubbleDragStartClient.Y;
                    if (dx * dx + dy * dy >= 16)
                    {
                        int layIdx = bubbleDragLayoutIndex;
                        bubbleDragPending = false;
                        bubbleDragLayoutIndex = -1;
                        if (layIdx >= 0 && layIdx < chatLayouts.Count)
                        {
                            ActivateChatSelectBox(chatLayouts[layIdx], bubbleDragStartClient, false);
                            if (chatSelectBox.Visible)
                            {
                                bubbleDragAnchorChar = GetTextBoxCharIndexForClientPoint(bubbleDragStartClient);
                                int curChar = GetTextBoxCharIndexForClientPoint(pt);
                                ApplyChatSelectRange(bubbleDragAnchorChar, curChar);
                                bubbleDragSelecting = true;
                                Capture = true;
                                Cursor = Cursors.IBeam;
                            }
                        }
                        return;
                    }
                }
            }

            if (activeDragScroll != null)
            {
                if (activeDragScroll.OnMouseMove(pt))
                {
                    SyncChildScrollOffset(activeDragScroll);
                    if (activeDragScroll == chatScroll) InvalidateChatStreamRegion();
                    else Invalidate();
                }
                return;
            }

            if (draggingWindow)
            {
                Location = new Point(Location.X + e.X - dragOffset.X, Location.Y + e.Y - dragOffset.Y);
                return;
            }

            if (!string.IsNullOrEmpty(leaderDragBotId))
            {
                if ((e.Button & MouseButtons.Left) == 0)
                {
                    CancelLeaderDrag();
                    return;
                }
                int dx = pt.X - leaderDragStart.X, dy = pt.Y - leaderDragStart.Y;
                int thresh = S(8);
                if (!leaderDragActive && (dx * dx + dy * dy) >= thresh * thresh)
                {
                    leaderDragActive = true;
                    if (!Capture) Capture = true;
                }
                if (leaderDragActive)
                {
                    Point screenPt = Cursor.Position;
                    bool inDeployZone = IsLeaderDragInDeployZone(pt, screenPt);
                    Cursor = inDeployZone ? Cursors.SizeAll : Cursors.Hand;

                    suppressLeaderDragCaptureCancel = true;
                    try
                    {
                        if (leaderDragGhost == null || leaderDragGhost.IsDisposed)
                            leaderDragGhost = new LeaderDragGhostForm();
                        Bitmap av = GetPetThumb(leaderDragSpec ?? ActivePet);
                        leaderDragGhost.UpdateDrag(screenPt, leaderDragName, av, inDeployZone, settings.DockOnLeft, uiScale, pal);
                        if (!Capture) Capture = true;
                    }
                    finally
                    {
                        suppressLeaderDragCaptureCancel = false;
                    }

                    if (inDeployZone != leaderDragOutside)
                    {
                        leaderDragOutside = inDeployZone;
                        Invalidate(rRosterPane);
                    }
                }
                return;
            }

            // Hover feedback for tactile scrollbars
            TactileScrollState[] scrolls = GetActiveTabScrolls();
            bool overScroll = false;
            for (int i = 0; i < scrolls.Length; i++)
            {
                if (scrolls[i].OnMouseMove(pt))
                {
                    WakeAnimTimer();
                    Invalidate(scrolls[i].TrackRect);
                }
                if (scrolls[i].HitTestTrack(pt)) overScroll = true;
            }

            if (activeTab == 2 && rStagePlay.Contains(pt))
            {
                stageMouse = new Point(pt.X - rStagePlay.Left, pt.Y - rStagePlay.Top);
                WakeAnimTimer();
            }

            hoverPoint = pt;
            UpdateStudioHover(pt, overScroll, false);
        }

        void UpdateStudioHover(Point pt, bool overScroll, bool scrolling)
        {
            int hit = overScroll ? -1 : HitTestHover(pt);
            bool overChatText = (!overScroll && hit == -1 && activeTab == 0 && IsPointOverChatBubbleText(pt));
            Cursor wantCursor = overScroll ? Cursors.Hand : (hit == 1025 ? Cursors.IBeam : (hit != -1 ? Cursors.Hand : (overChatText ? Cursors.IBeam : Cursors.Default)));
            if (Cursor != wantCursor) Cursor = wantCursor;

            if (hit != hoveredId)
            {
                bool prevStreamOnly = (hoveredId == -1 || hoveredId >= 15000);
                bool nextStreamOnly = (hit == -1 || hit >= 15000);
                bool onlyDrawer = (hoveredId == -1 || (hoveredId <= -20 && hoveredId >= -24)) &&
                    (hit == -1 || (hit <= -20 && hit >= -24));
                int old = hoveredId;
                hoveredId = hit;
                // 滚动循环已经标脏了整个视口。普通悬停则只更新受影响的两张卡。
                if (scrolling || InvalidateCardHover(old, hit)) return;
                if (onlyDrawer)
                    Invalidate(drawerBounds);
                else if (activeTab == 0 && prevStreamOnly && nextStreamOnly)
                    InvalidateChatStreamRegion();
                else
                    Invalidate();
            }
        }

        bool InvalidateCardHover(int old, int hit)
        {
            Rectangle vp;
            int start, h, gap;
            if (activeTab == 1 && (old == -1 || (old >= 2300 && old < 3000)) &&
                (hit == -1 || (hit >= 2300 && hit < 3000)))
            {
                Rectangle buttons = rMarketOfficialViewport;
                int w = Math.Min(S(OfficialHireBtnW + 28), buttons.Width);
                Invalidate(new Rectangle(buttons.Right - w, buttons.Y, w, buttons.Height));
                return true;
            }
            if (activeTab == 0 && (old == -1 || (old >= 1100 && old < 2000)) &&
                (hit == -1 || (hit >= 1100 && hit < 2000)))
            {
                Invalidate(rRosterPane);
                return true;
            }
            if (activeTab != 2 || dressSubView == 2) return false;
            bool looks = dressSubView == 0;
            vp = looks ? rPetGridViewport : rActionGridViewport;
            start = looks ? 3100 : 3500;
            h = looks ? petCardHeight : actionCardHeight;
            gap = S(looks ? 12 : 10);
            if ((old != -1 && (old < start || old >= start + 200)) ||
                (hit != -1 && (hit < start || hit >= start + 200))) return false;
            int off = (looks ? dressPetsScroll : dressActionsScroll).OffsetPx;
            int first = (old == -1 ? hit : old) - start;
            int second = (hit == -1 ? old : hit) - start;
            int top = vp.Top + S(4) + Math.Min(first / 2, second / 2) * (h + gap) - off;
            int bottom = vp.Top + S(4) + Math.Max(first / 2, second / 2) * (h + gap) - off + h;
            Rectangle rows = Rectangle.FromLTRB(vp.Left, top - S(8), vp.Right, bottom + S(10));
            Invalidate(Rectangle.Intersect(vp, rows));
            return true;
        }

        bool IsPointOverChatBubbleText(Point pt)
        {
            if (!rChatStreamViewport.Contains(pt) || chatLayouts.Count == 0) return false;
            int baseX = rChatStreamViewport.Left;
            int scrollOff = chatScroll.OffsetPx;
            int baseY = rChatStreamViewport.Top - scrollOff;
            int vpH = rChatStreamViewport.Height;
            int cullPad = S(16);
            for (int i = 0; i < chatLayouts.Count; i++)
            {
                ChatBubbleLayout lay = chatLayouts[i];
                if (lay.Top + lay.Height < scrollOff - cullPad) continue;
                if (lay.Top > scrollOff + vpH + cullPad) break;
                if (!lay.TextRect.IsEmpty)
                {
                    Rectangle textR = new Rectangle(baseX + lay.TextRect.X, baseY + lay.TextRect.Y, lay.TextRect.Width, lay.TextRect.Height);
                    if (textR.Contains(pt)) return true;
                }
            }
            return false;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hoverPoint = null;
            TactileScrollState[] scrolls = GetActiveTabScrolls();
            for (int i = 0; i < scrolls.Length; i++)
            {
                if (scrolls[i].OnMouseLeave())
                {
                    WakeAnimTimer();
                    Invalidate(scrolls[i].TrackRect);
                }
            }

            if (!leaderDragActive && activeDragScroll == null && hoveredId != -1)
            {
                int old = hoveredId;
                hoveredId = -1;
                Cursor = Cursors.Default;
                if (!InvalidateCardHover(old, -1)) Invalidate();
            }
        }

        int HitTestHover(Point pt)
        {
            if (rCloseBtn.Contains(pt)) return -10;
            if (rMaxBtn.Contains(pt)) return -14;
            if (rMinBtn.Contains(pt)) return -15;
            if (languageButton.Contains(pt)) return -16;
            for (int i = 0; i < rCommonActions.Length; i++) if (rCommonActions[i].Contains(pt)) return -60 - i;
            if (rPauseBtn.Contains(pt)) return -12;
            if (rQuitBtn.Contains(pt)) return -13;
            int bookmark = BookmarkAt(pt);
            if (bookmark >= 0) return -20 - bookmark;
            for (int i = 0; i < 3; i++) if (rMoodSwatches[i].Contains(pt)) return -30 - i;

            if (activeTab == 0)
            {
                if (rRosterAddBtn.Contains(pt)) return 1001;
                if (rNewChat.Contains(pt)) return 1002;
                if (rHistory.Contains(pt)) return 1003;
                if (!rChatHdrHelperBadge.IsEmpty && rChatHdrHelperBadge.Contains(pt)) return 1014;
                if (!rDemoBannerBtn.IsEmpty && rDemoBannerBtn.Contains(pt)) return 1015;
                if (rChatHdrDeployBtn.Contains(pt)) return 1010;
                if (rChatHdrPetBtn.Contains(pt)) return 1011;
                if (rChatHdrVoiceBtn.Contains(pt)) return 1012;
                if (rChatHdrMoreBtn.Contains(pt)) return 1013;
                if (rComposerAttachBtn.Contains(pt)) return 1020;
                if (rComposerVoiceBtn.Contains(pt)) return 1021;
                if (rComposerSendBtn.Contains(pt)) return 1022;
                if (ShouldShowScrollToBottomPill() && rChatScrollBottomBtn.Contains(pt)) return 1026;
                if (rManageAttachments.Contains(pt)) return ManageAttachmentsHit;
                for (int i = 0; i < rAttachmentChipDel.Count; i++)
                    if (rAttachmentChipDel[i].Contains(pt)) return 1060 + i;
                if (pendingPicture != null && rAttachmentChips.Count > 0 && rAttachmentChips[0].Contains(pt)) return 1028;
                if (rComposerInputWell.Contains(pt)) return 1025;

                int rIdx = HitTestRosterIndex(pt);
                if (rIdx >= 0) return 1100 + rIdx;
                if (rChatStreamViewport.Contains(pt))
                {
                    List<AssistantMessageView> msgs = GetCurrentChatMessages();
                    if (msgs == null || msgs.Count == 0)
                    {
                        if (chatLoading) return -1;
                        for (int i = 0; i < 3; i++) if (rChatStarterBtns[i].Contains(pt)) return 1040 + i;
                        return -1;
                    }
                    int baseX = rChatStreamViewport.Left;
                    int scrollOff = chatScroll.OffsetPx;
                    int baseY = rChatStreamViewport.Top - scrollOff;
                    int vpH = rChatStreamViewport.Height;
                    int cullPad = S(16);
                    for (int i = 0; i < chatLayouts.Count; i++)
                    {
                        ChatBubbleLayout lay = chatLayouts[i];
                        if (lay.Top + lay.Height < scrollOff - cullPad) continue;
                        if (lay.Top > scrollOff + vpH + cullPad) break;
                        if (!lay.ErrorRetryRect.IsEmpty)
                        {
                            Rectangle rr = new Rectangle(baseX + lay.ErrorRetryRect.X, baseY + lay.ErrorRetryRect.Y, lay.ErrorRetryRect.Width, lay.ErrorRetryRect.Height);
                            if (rr.Contains(pt)) return 30000 + i * 2;
                            Rectangle cmr = new Rectangle(baseX + lay.ErrorCheckModelRect.X, baseY + lay.ErrorCheckModelRect.Y, lay.ErrorCheckModelRect.Width, lay.ErrorCheckModelRect.Height);
                            if (cmr.Contains(pt)) return 30000 + i * 2 + 1;
                        }
                        if (!lay.TeamAcceptRect.IsEmpty)
                        {
                            Rectangle ta = new Rectangle(baseX + lay.TeamAcceptRect.X, baseY + lay.TeamAcceptRect.Y, lay.TeamAcceptRect.Width, lay.TeamAcceptRect.Height);
                            if (ta.Contains(pt)) return 35000 + i * 2;
                            Rectangle td = new Rectangle(baseX + lay.TeamDeclineRect.X, baseY + lay.TeamDeclineRect.Y, lay.TeamDeclineRect.Width, lay.TeamDeclineRect.Height);
                            if (td.Contains(pt)) return 35000 + i * 2 + 1;
                        }
                        for (int li = 0; li < lay.LinkHits.Count; li++)
                        {
                            Rectangle lr = new Rectangle(baseX + lay.LinkHits[li].Rect.X, baseY + lay.LinkHits[li].Rect.Y, lay.LinkHits[li].Rect.Width, lay.LinkHits[li].Rect.Height);
                            if (lr.Contains(pt)) return 40000 + i * 16 + li;
                        }
                        if (!lay.CopyBtnRect.IsEmpty)
                        {
                            Rectangle cr = new Rectangle(baseX + lay.CopyBtnRect.X, baseY + lay.CopyBtnRect.Y, lay.CopyBtnRect.Width, lay.CopyBtnRect.Height);
                            if (cr.Contains(pt)) return 17000 + i;
                        }
                        if (!lay.SpeakBtnRect.IsEmpty)
                        {
                            Rectangle sr = new Rectangle(baseX + lay.SpeakBtnRect.X, baseY + lay.SpeakBtnRect.Y, lay.SpeakBtnRect.Width, lay.SpeakBtnRect.Height);
                            if (sr.Contains(pt)) return 15000 + i;
                        }
                        for (int a = 0; a < lay.ArtifactRects.Count; a++)
                        {
                            Rectangle ar = new Rectangle(baseX + lay.ArtifactRects[a].X, baseY + lay.ArtifactRects[a].Y, lay.ArtifactRects[a].Width, lay.ArtifactRects[a].Height);
                            if (ar.Contains(pt)) return 20000 + i * 16 + a;
                        }
                    }
                }
            }
            else if (activeTab == 1)
            {
                if (rMarketImportEggBtn.Contains(pt)) return 2001;
                if (rMarketRefreshBtn.Contains(pt)) return 2002;
                for (int c = 0; c < 5; c++) if (rMarketCatBtns[c].Contains(pt)) return 2050 + c;
                for (int i = 0; i < ExpertPacks.Length; i++)
                {
                    if (rPackListenBtns[i].Contains(pt)) return 2100 + i;
                    if (rPackLaunchBtns[i].Contains(pt)) return 2200 + i;
                }
                int hIdx = HitTestOfficialHireIndex(pt);
                if (hIdx >= 0) return 2300 + hIdx;
            }
            else if (activeTab == 2)
            {
                if (!rDressLeaderPill.IsEmpty && rDressLeaderPill.Contains(pt)) return 3008;
                if (rSoundBtn.Contains(pt)) return -11;
                for (int i = 0; i < 4; i++) if (rStageQuickBtns[i].Contains(pt)) return -40 - i;
                for (int i = 0; i < 3; i++) if (rStageQuickBtns2[i].Contains(pt)) return -44 - i;
                if (rStageRandomBtn.Contains(pt)) return -47;
                for (int i = 0; i < 3; i++) if (rDressSubBtns[i].Contains(pt)) return 3000 + i;

                if (dressSubView == 0)
                {
                    for (int f = 0; f < 3; f++) if (rPetFilterBtns[f].Contains(pt)) return 3010 + f;
                    if (rRandomPetBtn.Contains(pt)) return 3020;
                    if (rGoWorkshopBtn.Contains(pt)) return 3021;
                    if (!rPetGridViewport.Contains(pt)) return -1;
                    IList<PetSpec> list = GetFilteredPets();
                    Rectangle cardR;
                    int pIdx = HitTestTwoColCard(pt, rPetGridViewport, list.Count, petCardHeight, S(12), S(12), dressPetsScroll.OffsetPx, out cardR);
                    if (pIdx >= 0)
                    {
                        Rectangle delR = new Rectangle(cardR.Right - S(26), cardR.Bottom - S(26), S(20), S(20));
                        return (!list[pIdx].IsBuiltIn && delR.Contains(pt)) ? (3300 + pIdx) : (3100 + pIdx);
                    }
                }
                else if (dressSubView == 1)
                {
                    for (int f = 0; f < 3; f++) if (rActionFilterBtns[f].Contains(pt)) return 3030 + f;
                    if (rActionRandomBtn.Contains(pt)) return 3035;
                    if (!rActionGridViewport.Contains(pt)) return -1;
                    IList<PetActionItem> list = PetActionCatalog.Filter(actionFilter);
                    Rectangle cardR;
                    int aIdx = HitTestTwoColCard(pt, rActionGridViewport, list.Count, actionCardHeight, S(12), S(10), dressActionsScroll.OffsetPx, out cardR);
                    if (aIdx >= 0) return 3500 + aIdx;
                }
            }
            else if (activeTab == 4)
            {
                if (rA2ARefreshBtn.Contains(pt)) return 4100;
                for (int i = 0; i < 4; i++) if (rA2AJumpBtns[i].Contains(pt)) return 4110 + i;
                if (rA2AViewport.Contains(pt))
                {
                    for (int i = 0; i < a2aHitRegions.Count; i++)
                        if (a2aHitRegions[i].Rect.Contains(pt)) return a2aHitRegions[i].HoverId;
                }
            }
            else if (activeTab == 3)
            {
                for (int i = 0; i < 4; i++) if (rPrefsJumpBtns[i].Contains(pt)) return 4000 + i;
            }
            return -1;
        }

        void NotifyChanged() { if (SettingsChanged != null) SettingsChanged(); Invalidate(true); }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CancelLeaderDrag();
                TactilePopupMenu.CloseActive();
                DetachWheelFilter();
                if (reminders != null) { reminders.ListChanged -= UpdateAlarmLabel; reminders.TodosChanged -= RefreshTodoList; }
                petLibrary.Changed -= OnPetLibraryChanged;
                if (hiveEngine != null)
                {
                    hiveEngine.LeadersChanged -= OnHiveLiveDataChanged;
                    hiveEngine.BotStatesChanged -= OnHiveLiveDataChanged;
                    hiveEngine.ReadyChanged -= OnHiveReadyChanged;
                    hiveEngine.MessageUpdated -= OnHiveMessageUpdated;
                    hiveEngine.TurnFinished -= OnHiveTurnFinished;
                    hiveEngine.TeamStateUpdated -= OnHiveTeamStateUpdated;
                    hiveEngine.BoardUpdated -= OnHiveBoardUpdated;
                    hiveEngine.DelegationUpdated -= OnHiveDelegationUpdated;
                    hiveEngine.GoalUpdated -= OnHiveGoalUpdated;
                }
                if (voiceEngine != null) voiceEngine.SpeakingChanged -= OnVoiceSpeakingChanged;
                animTimer.Dispose();
                copyFeedbackTimer.Dispose();
                releasePreviewTimer.Dispose();
                refreshTeamTimer.Dispose();
                ReleaseStageResources();
                if (chatMeasureGfx != null) { chatMeasureGfx.Dispose(); chatMeasureGfx = null; }
                if (chatMeasureBmp != null) { chatMeasureBmp.Dispose(); chatMeasureBmp = null; }
                sfCenter.Dispose(); sfLeft.Dispose(); sfRight.Dispose(); sfWrap.Dispose(); sfChatWrap.Dispose(); sfCenterWrap.Dispose();
                foreach (Bitmap b in petThumbs.Values) b.Dispose();
                petThumbs.Clear();
                if (brandAppIcon != null) { brandAppIcon.Dispose(); brandAppIcon = null; }
            }
            base.Dispose(disposing);
        }
    }
}
