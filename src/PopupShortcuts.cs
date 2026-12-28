using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed partial class AiPopupWindow
    {
        readonly PillButton copyPictureBtn = new PillButton();
        readonly PillButton savePictureBtn = new PillButton();
        readonly PillButton retakeBtn = new PillButton();
        byte[] replacingPicture;

        void CreatePictureActions()
        {
            AddPill(attachCard, pinPictureBtn, I18n.T("钉住", "Pin"), PillVariant.Secondary, delegate { PinCurrent(); });
            AddPill(attachCard, readPictureBtn, I18n.T("本机取字", "Local OCR"), PillVariant.Secondary, delegate { ReadCurrent(); });
            AddPill(attachCard, copyPictureBtn, I18n.T("复制图片", "Copy image"), PillVariant.Tag, delegate { CopyPicture(); });
            AddPill(attachCard, savePictureBtn, I18n.T("另存为", "Save as"), PillVariant.Ghost, delegate { SavePicture(); });
            AddPill(attachCard, retakeBtn, I18n.T("重新框选", "Retake"), PillVariant.Ghost, delegate { RequestRegion(null); });
        }

        int PictureActionsLeft(int width, int top)
        {
            bool picture = attachedPng != null;
            copyPictureBtn.Visible = savePictureBtn.Visible = picture;
            retakeBtn.Visible = picture && RequestScreenSnipWithPrompt != null;
            pinPictureBtn.Visible = readPictureBtn.Visible = picture;
            if (!picture) return width - (showSaveCtx ? S(218) : S(36));
            bool narrow = width < S(545);
            if (width < S(420)) retakeBtn.Visible = savePictureBtn.Visible = false;
            int edge = width - S(36);
            UpdateCopyAction();
            readPictureBtn.Text = narrow ? I18n.T("本地取字", "Local OCR") : I18n.T("本机取字", "Local OCR");
            savePictureBtn.Text = narrow ? I18n.T("保存", "Save") : I18n.T("另存为", "Save as");
            retakeBtn.Text = narrow ? I18n.T("重截", "Retake") : I18n.T("重新框选", "Retake");
            foreach (PillButton button in new[] { retakeBtn, savePictureBtn, textToolsBtn, readPictureBtn, pinPictureBtn, copyPictureBtn })
            {
                if (button == retakeBtn && (RequestScreenSnipWithPrompt == null || width < S(420)) ||
                    button == savePictureBtn && width < S(420)) continue;
                int size = button == textToolsBtn ? S(78) :
                    button == retakeBtn && I18n.English ? S(68) :
                    button == readPictureBtn ? S(I18n.English ? 89 : narrow ? 76 : 86) :
                    button == copyPictureBtn && width >= S(480) ? S(100) :
                    narrow ? S(48) : button == savePictureBtn ? S(68) : button == pinPictureBtn ? S(56) : S(84);
                edge -= size;
                button.SetBounds(edge, top, size, S(31));
                edge -= S(4);
            }
            return edge;
        }

        bool FinishAfterCopy
        {
            get { return attachCard.Width >= S(480) && inputBox.RealText.Length == 0 && outputBox.TextLength == 0 && !savingKnowledge && !openingConversation; }
        }

        void UpdateCopyAction()
        {
            copyPictureBtn.Text = FinishAfterCopy ? I18n.T("复制并收起", "Copy & hide") : attachCard.Width < S(480) ? I18n.T("复制", "Copy") : I18n.T("复制图片", "Copy image");
        }

        void CopyPicture()
        {
            if (attachedPng == null) return;
            bool ok = clipboard != null && clipboard.PutOnSystemClipboard(
                new ClipItem { IsImage = true, ImagePngBytes = attachedPng });
            if (!ok) { statusLabel.Text = I18n.T("剪贴板正忙，请重试或另存图片", "Clipboard busy. Try again or save the image."); return; }
            if (FinishAfterCopy)
            {
                // 只有明确选择「复制并收起」且没有问题和对话时才结束本次截图。
                Hide();
                statusLabel.Text = "";
                ClearAttachment();
                return;
            }
            statusLabel.Text = I18n.T("图片已复制", "Image copied.");
        }

        void SavePicture()
        {
            byte[] picture = attachedPng;
            if (picture == null) return;
            using (SaveFileDialog dialog = new SaveFileDialog {
                Title = I18n.T("保存预览图片", "Save image"), Filter = I18n.T("PNG 图片 (*.png)|*.png", "PNG images (*.png)|*.png"), DefaultExt = "png",
                FileName = I18n.T("截图-", "Snip-") + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png",
                RestoreDirectory = true, OverwritePrompt = true
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK && !IsDisposed && attachedPng == picture)
                    SavePictureTo(dialog.FileName);
            }
        }

        void SavePictureTo(string path)
        {
            if (attachedPng == null || string.IsNullOrWhiteSpace(path)) return;
            if (!string.Equals(Path.GetExtension(path), ".png", StringComparison.OrdinalIgnoreCase))
            { statusLabel.Text = I18n.T("请使用 .png 扩展名保存图片", "Save with the .png extension."); return; }
            try
            {
                AtomicFile.WriteAllBytesAtomic(path, attachedPng, false);
                statusLabel.Text = I18n.T("图片已保存到本机", "Image saved on this PC.");
            }
            catch { statusLabel.Text = I18n.T("保存失败，图片已保留，请换个位置再试", "Image kept. Try saving elsewhere."); }
        }

        // 本地组合键只在窗口有焦点时生效。图片和文件预览继续优先处理自己的按键。
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (ResizingPopup && keyData == Keys.Escape) { FinishPopupResize(false); return true; }
            if ((keyData & Keys.Modifiers) == Keys.Alt &&
                (WindowKeys.Number(keyData, 4) >= 0 || keyData == (Keys.Alt | Keys.O)))
            {
                if (!WindowKeys.Repeat(msg) && !WindowKeys.PreviewActive(this)) RunPopupShortcut(keyData);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        bool RunPopupShortcut(Keys data)
        {
            if (inputCueHelper.Composing || inputBox.IsComposing || choosingRegion) return false;
            int slot = WindowKeys.Number(data, 4);
            if (slot >= 0 && (data & Keys.Modifiers) == Keys.Alt && showAttachCard && attachedFiles == null)
            {
                if (chipBtns[slot].Visible && chipBtns[slot].Enabled && !excerptEditor.Focused)
                    RunQuickChip(slot);
                return true;
            }
            if (data == (Keys.Control | Keys.O) || data == (Keys.Alt | Keys.O)) slot = 3;
            if (slot < 0) return false;
            TriggerStarter(slot);
            return true;
        }
    }
}
