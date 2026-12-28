using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed partial class AiPopupWindow
    {
        // 每段回复保留最新内容和原始顺序，只合并同一帧内的展示。结束时同步刷新。
        readonly Timer replyRefreshTimer = new Timer { Interval = 50 };
        AssistantMessageView pendingReply;
        bool directReplyDirty;

        void ScheduleReplyRefresh()
        {
            if (Visible && !replyRefreshTimer.Enabled) replyRefreshTimer.Start();
        }

        void FlushReplyRefresh()
        {
            replyRefreshTimer.Stop();
            AssistantMessageView update = pendingReply;
            pendingReply = null;
            bool updateDirect = directReplyDirty;
            directReplyDirty = false;
            if (IsDisposed || Disposing) return;
            if (update != null && hiveBusy) RenderTurnMessages(update);
            if (updateDirect && activeReq != null)
                SetOutputText(turnPrefixText + FormatReadableMarkdown(directStreamRaw.ToString()), true);
        }

        const int EM_GETFIRSTVISIBLELINE = 0x00CE;
        const int EM_LINESCROLL = 0x00B6;

        [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
        static extern IntPtr SendReplyMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);

        int FirstReplyLine()
        {
            return SendReplyMessage(outputBox.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero).ToInt32();
        }

        int ReplyLineCount()
        {
            return 1 + outputBox.GetLineFromCharIndex(outputBox.TextLength);
        }

        // 原生文本框已完成自动换行，无须对每次增量重复测量整个聊天记录。
        void SyncReplyScrollBar()
        {
            if (!outputBox.IsHandleCreated || outputBox.ClientSize.Height < 16) return;
            bool scroll = outputBox.TextLength > 0 &&
                ReplyLineCount() * UiFonts.LineHeight(outputBox) > outputBox.ClientSize.Height;
            ScrollBars style = scroll ? ScrollBars.Vertical : ScrollBars.None;
            if (outputBox.ScrollBars != style) outputBox.ScrollBars = style;
        }

        void AppendOutputText(string raw, bool keepReading = false)
        {
            if (!string.IsNullOrEmpty(raw)) ChangeReply(raw, true, true, keepReading);
        }

        void SetOutputText(string fullText, bool scrollEnd)
        {
            ChangeReply(fullText, false, scrollEnd, scrollEnd);
        }

        void ChangeReply(string text, bool append, bool scrollEnd, bool keepReading)
        {
            string next = NormalizeCrlf(text);
            string old = outputBox.Text;
            if (!append && next == old) return;
            bool canAppend = append || (old.Length > 0 && next.StartsWith(old, StringComparison.Ordinal));
            int first = 0, start = 0, length = 0;
            bool preserve = false;
            if (keepReading && old.Length > 0 && outputBox.IsHandleCreated)
            {
                first = FirstReplyLine();
                start = outputBox.SelectionStart;
                length = outputBox.SelectionLength;
                int visible = Math.Max(1, outputBox.ClientSize.Height / UiFonts.LineHeight(outputBox));
                preserve = length > 0 || first + visible < ReplyLineCount();
            }

            if (canAppend)
            {
                outputBox.AppendText(append ? next : next.Substring(old.Length));
                if (outputBox.TextLength != (append ? old.Length + next.Length : next.Length))
                    outputBox.Text = append ? old + next : next;
            }
            else outputBox.Text = next;

            SyncReplyScrollBar();
            if (preserve)
            {
                // 格式补全可能改变已显示的文字。只恢复仍匹配的选区，避免误复制。
                if (!canAppend && length > 0 && (start + length > next.Length ||
                    string.CompareOrdinal(old, start, next, start, length) != 0)) length = 0;
                outputBox.Select(Math.Min(start, outputBox.TextLength), length);
                int delta = first - FirstReplyLine();
                if (delta != 0) SendReplyMessage(outputBox.Handle, EM_LINESCROLL, IntPtr.Zero, new IntPtr(delta));
            }
            else
            {
                outputBox.Select(scrollEnd ? outputBox.TextLength : 0, 0);
                if (scrollEnd) outputBox.ScrollToCaret();
            }
        }
    }
}
