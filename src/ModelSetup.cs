using System;
using System.Drawing;
using System.Windows.Forms;

namespace CapyCursor
{
    internal sealed partial class StudioWindow
    {
        readonly PillButton btnResetModel = new PillButton();
        readonly Label lblImgKey = new UiLabel();
        readonly RoundInputBox tbImgKey = new RoundInputBox();
        readonly PillButton btnSaveVoice = new PillButton();
        readonly PillButton btnSaveImage = new PillButton();
        string voiceOrigin = "", imageOrigin = "";
        bool modelEdited, testingModel;
        bool voiceEdited, imageEdited;
        string formOrigin = "";

        void LoadExtraServices()
        {
            if (!imageEdited)
            {
                imageOrigin = tbImgUrl.RealText = settings.AiImgUrl ?? "";
                tbImgKey.RealText = settings.AiImgKey ?? "";
                tbImgModel.RealText = settings.AiImgModel ?? "Kwai-Kolors/Kolors";
            }
            if (!voiceEdited)
            {
                voiceOrigin = tbVoiceCloudUrl.RealText = settings.VoiceCloudUrl ?? "";
                tbVoiceCloudAsr.RealText = settings.VoiceCloudAsrModel ?? "FunAudioLLM/SenseVoiceSmall";
                tbVoiceCloudTts.RealText = settings.VoiceCloudTtsModel ?? "";
                tbVoiceCloudVoice.RealText = settings.VoiceCloudTtsVoice ?? "";
                tbVoiceCloudKey.RealText = settings.VoiceCloudKey ?? "";
            }
            btnSaveVoice.Enabled = voiceEdited;
            btnSaveImage.Enabled = imageEdited;
        }

        void ExtraEdited(bool voice)
        {
            string url = (voice ? tbVoiceCloudUrl : tbImgUrl).RealText.Trim();
            string prior = voice ? voiceOrigin : imageOrigin;
            if (prior != url && !AiClient.SameService(prior, url))
            {
                RoundInputBox box = voice ? tbVoiceCloudKey : tbImgKey;
                box.RealText = "";
            }
            if (voice)
            {
                voiceOrigin = url; voiceEdited = true;
                btnSaveVoice.Enabled = true;
                btnSaveVoice.Text = I18n.T("保存语音设置", "Save speech settings");
                lblVoiceCloudTitle.Text = I18n.T("云端语音 · 尚未保存", "Cloud speech · Unsaved");
                lblVoiceCloudTitle.ForeColor = pal.Accent;
            }
            else
            {
                imageOrigin = url; imageEdited = true;
                btnSaveImage.Enabled = true;
                btnSaveImage.Text = I18n.T("保存画图设置", "Save image settings");
                lblImgSection.Text = I18n.T("画图模型 · 尚未保存", "Image model · Unsaved");
                lblImgSection.ForeColor = pal.Accent;
            }
        }

        void SaveExtraService(bool voice)
        {
            Label status = voice ? lblVoiceCloudTitle : lblImgSection;
            string url = (voice ? voiceOrigin : imageOrigin).TrimEnd('/');
            string key = (voice ? tbVoiceCloudKey : tbImgKey).RealText.Trim();
            string error = "";
            Uri parsed;
            if (url.Length > 0 && (!Uri.TryCreate(url, UriKind.Absolute, out parsed) ||
                !AiClient.SameService(url, url) || parsed.Query.Length > 0 || parsed.Fragment.Length > 0))
                error = I18n.T("请核对服务地址", "Check the endpoint.");
            else if (url.Length > 0 && string.IsNullOrEmpty(AiClient.ServiceKey(url, key, settings)))
                error = I18n.T("请为此地址单独填写密钥", "Enter a separate key for this endpoint.");
            else if (voice && url.Length == 0 && key.Length > 0)
                error = I18n.T("请填写语音地址，或清空语音密钥以使用本机语音", "Enter a speech endpoint or clear the key for offline speech.");
            if (error.Length > 0)
            {
                status.Text = error;
                status.ForeColor = pal.Danger;
                return;
            }
            settings.ReplaceLockedKey(voice ? "voiceCloudKey" : "aiImgKey");
            if (voice)
            {
                settings.VoiceCloudUrl = url;
                settings.VoiceCloudKey = key;
                settings.VoiceCloudAsrModel = tbVoiceCloudAsr.RealText.Trim();
                settings.VoiceCloudTtsModel = tbVoiceCloudTts.RealText.Trim();
                settings.VoiceCloudTtsVoice = tbVoiceCloudVoice.RealText.Trim();
                voiceEdited = false;
                status.Text = url.Length == 0 ? I18n.T("已使用本机语音", "Using offline speech.") : I18n.T("已保存云端语音配置", "Cloud speech settings saved.");
            }
            else
            {
                settings.AiImgUrl = key.Length > 0 && url.Length == 0 ? settings.AiBaseUrl : url;
                settings.AiImgKey = key;
                settings.AiImgModel = tbImgModel.RealText.Trim();
                imageEdited = false;
                status.Text = I18n.T("已保存画图配置", "Image settings saved.");
            }
            status.ForeColor = pal.Success;
            LoadExtraServices();
            NotifyChanged();
            if (settings.LastSaveFailed) { status.Text = I18n.T("仅本次生效，未能写入设置", "Applies this session only. Settings could not be saved."); status.ForeColor = pal.Danger; }
        }

        void MaskKey()
        {
            showApiKeyPlain = false;
            tbKey.UsePasswordChar = true;
            btnToggleKeyVis.Text = I18n.T("显示", "Show");
        }

        void LoadModelForm()
        {
            if (modelEdited || testingModel) return;
            int idx = (int)MathUtil.Clamp(settings.AiProviderIndex, 0, AiProviderPreset.All.Length - 1);
            cbProvider.SetSelectedIndexSilent(idx);
            formOrigin = tbUrl.RealText = settings.AiBaseUrl ?? "";
            tbModel.RealText = settings.AiModel ?? "";
            tbKey.RealText = settings.AiApiKey ?? "";
            lblAiTip.Text = AiProviderPreset.All[idx].TipZh;
            MaskKey();
            UpdateModelLabels();
        }

        void UpdateModelLabels()
        {
            bool local = HiveEngineHost.IsLocalModel(cbProvider.SelectedIndex, tbUrl.RealText.Trim());
            lblKeyFoot.Text = (local && string.IsNullOrWhiteSpace(tbKey.RealText))
                ? I18n.T("留空并启用会移除原兼容平台的对话密钥。测试通过后，所有助手共用本机模型。", "Leaving this blank removes your previous key. All assistants switch to the local model after a successful test.")
                : I18n.T("测试会向所选服务商发送一条简短请求，可能消耗少量额度。启用后，所有助手共用此模型。", "Testing sends a short request and may use credits. All assistants share this model.");
            if (settings.ModelKeyLocked && !modelEdited)
                lblKeyFoot.Text = I18n.T("当前 Windows 帐户无法读取原密钥。原密钥已保留，重新启用会替换它。", "This Windows account cannot read the saved key. Reconnecting replaces it.");
            lblKey.Text = local ? I18n.T("本机模型密钥（通常留空）", "Local API key (usually blank)") : I18n.T("个人密钥", "API key");
            btnResetModel.Text = modelEdited ? I18n.T("撤销编辑", "Undo edits") : I18n.T("断开模型", "Disconnect");
            btnResetModel.Enabled = !testingModel && (modelEdited || HiveEngineHost.IsLocalModel(settings.AiProviderIndex, settings.AiBaseUrl) ||
                !string.IsNullOrWhiteSpace(settings.AiApiKey));
            btnResetModel.Visible = modelEdited || btnResetModel.Enabled;
        }

        void ChangeProvider()
        {
            if (syncingInputs || testingModel) return;
            int idx = cbProvider.SelectedIndex;
            if (idx < 0 || idx >= AiProviderPreset.All.Length) return;
            AiProviderPreset pr = AiProviderPreset.All[idx];
            syncingInputs = true;
            bool existing = idx == settings.AiProviderIndex;
            bool custom = idx == AiProviderPreset.All.Length - 1;
            formOrigin = tbUrl.RealText = existing ? settings.AiBaseUrl : custom ? "" : pr.BaseUrl;
            tbModel.RealText = existing ? settings.AiModel : custom ? "" : pr.DefaultModel;
            tbKey.RealText = existing ? settings.AiApiKey : "";
            MaskKey();
            syncingInputs = false;
            lblAiTip.Text = pr.TipZh;
            if (custom || idx == 2 || idx == 5) SetPrefsAdvancedExpanded(true);
            MarkModelEdited();
        }

        void MarkModelEdited()
        {
            if (syncingInputs) return;
            string url = tbUrl.RealText.Trim();
            if (url != formOrigin && !AiClient.SameService(formOrigin, url))
            {
                syncingInputs = true;
                tbKey.RealText = "";
                MaskKey();
                syncingInputs = false;
            }
            formOrigin = url;
            modelEdited = true;
            lblTestStatus.Text = I18n.T("尚未应用。测试成功后才会切换模型。", "Changes apply only after a successful test.");
            lblTestStatus.ForeColor = pal.SubText;
            UpdateModelLabels();
        }

        void SetModelBusy(bool busy, string text, Color color)
        {
            testingModel = busy;
            lblTestStatus.Text = text;
            lblTestStatus.ForeColor = color;
            cbProvider.Enabled = tbUrl.Enabled = tbModel.Enabled = tbKey.Enabled =
                btnToggleKeyVis.Enabled = btnTestAi.Enabled = !busy;
            btnTestAi.Text = busy ? I18n.T("请稍候…", "Please wait…") : I18n.T("测试并启用", "Test & use");
            UpdateModelLabels();
        }

        void ResetOrDisconnect()
        {
            if (testingModel) return;
            if (modelEdited)
            {
                modelEdited = false;
                syncingInputs = true;
                LoadModelForm();
                syncingInputs = false;
                SetModelBusy(false, I18n.T("已恢复当前配置", "Current settings restored."), pal.SubText);
                return;
            }
            if (hiveEngine == null || !hiveEngine.IsReady)
            { SetModelBusy(false, I18n.T("请等助手启动后再断开", "Wait for startup to finish before disconnecting."), pal.Danger); return; }
            if (!TactileDialog.ShowConfirm(this, pal, uiScale, I18n.T("断开当前模型", "Disconnect model"),
                I18n.T("将恢复演示模式并移除当前服务的对话密钥，重新连接时需要再次填写。聊天记录和本地待办都会保留。", "Returns to demo mode and removes the current chat key. Enter it again to reconnect. Your chat history and local to-dos stay."),
                I18n.T("断开模型", "Disconnect"), I18n.T("保持连接", "Stay connected"), true)) return;
            UserSettings empty = new UserSettings();
            // 本机模型没有密钥也可使用，断开时恢复默认的未连接状态。
            if (!HiveEngineHost.IsLocalModel(settings.AiProviderIndex, settings.AiBaseUrl))
            {
                empty.AiProviderIndex = settings.AiProviderIndex;
                empty.AiBaseUrl = settings.AiBaseUrl;
                empty.AiModel = settings.AiModel;
            }
            CommitModel(empty, true);
        }

        void TestAndApply()
        {
            if (testingModel) return;
            UserSettings candidate = new UserSettings {
                AiProviderIndex = cbProvider.SelectedIndex, AiBaseUrl = tbUrl.RealText.Trim().TrimEnd('/'),
                AiApiKey = tbKey.RealText.Trim(), AiModel = tbModel.RealText.Trim()
            };
            Uri url;
            if (!Uri.TryCreate(candidate.AiBaseUrl, UriKind.Absolute, out url) ||
                !AiClient.SameService(candidate.AiBaseUrl, candidate.AiBaseUrl) ||
                url.Query.Length > 0 || url.Fragment.Length > 0 || string.IsNullOrWhiteSpace(candidate.AiModel))
            {
                SetPrefsAdvancedExpanded(true);
                SetModelBusy(false, I18n.T("请在高级配置中核对接口地址和模型名称", "Check the endpoint and model name under Advanced."), pal.Danger);
                return;
            }
            if (candidate.AiApiKey.Length == 0 && !HiveEngineHost.IsLocalModel(candidate.AiProviderIndex, candidate.AiBaseUrl))
            { SetModelBusy(false, I18n.T("请填写这个服务商提供的密钥", "Enter your provider's API key."), pal.Danger); tbKey.FocusEnd(); return; }
            if (hiveEngine == null || !hiveEngine.IsReady)
            { SetModelBusy(false, I18n.T("助手还未就绪，配置未变更", "Assistant unavailable. Settings unchanged."), pal.Danger); return; }
            SetModelBusy(true, I18n.T("正在向 ", "Testing ") + url.Host + I18n.T(" 发送测试请求…", "…"), pal.SubText);
            AiClient.TestConnectionAsync(candidate.AiBaseUrl, candidate.AiApiKey, candidate.AiModel, delegate(bool ok, string msg)
            {
                RunOnUi(delegate
                {
                    if (!ok) { SetModelBusy(false, msg, pal.Danger); return; }
                    CommitModel(candidate, false);
                });
            });
        }

        void CommitModel(UserSettings candidate, bool disconnect)
        {
            MaskKey();
            SetModelBusy(true, disconnect ? I18n.T("正在断开…", "Disconnecting…") : I18n.T("模型已回复，正在同步到本机助手…", "Model replied. Syncing…"), pal.SubText);
            Action<bool, string> completed = delegate(bool ok, string msg)
            {
                RunOnUi(delegate
                {
                    if (!ok || (!disconnect && !hiveEngine.IsProviderReady))
                    {
                        SetModelBusy(false, (disconnect ? I18n.T("未能断开", "Disconnect failed") : I18n.T("同步未完成", "Sync incomplete")) + I18n.T("，请检查助手状态后重试", ". Check the assistant and retry."), pal.Danger);
                        RefreshAssistantStatus();
                        return;
                    }
                    // 已有独立密钥且旧版省略地址时，保留它原来所属的站点。
                    if (!string.IsNullOrEmpty(settings.AiVisionKey) && string.IsNullOrWhiteSpace(settings.AiVisionUrl))
                        settings.AiVisionUrl = settings.AiBaseUrl;
                    if (!string.IsNullOrEmpty(settings.AiImgKey) && string.IsNullOrWhiteSpace(settings.AiImgUrl))
                        settings.AiImgUrl = settings.AiBaseUrl;
                    settings.AiProviderIndex = candidate.AiProviderIndex;
                    settings.AiBaseUrl = candidate.AiBaseUrl;
                    settings.AiModel = candidate.AiModel;
                    settings.ReplaceLockedKey("aiKey");
                    settings.AiApiKey = candidate.AiApiKey;
                    modelEdited = false;
                    SetModelBusy(false, disconnect ? I18n.T("已断开，当前使用演示模式", "Disconnected. Demo mode active.") : I18n.T("已连接并启用 ", "Connected to ") + settings.AiModel, pal.Success);
                    syncingInputs = true;
                    LoadModelForm();
                    syncingInputs = false;
                    NotifyChanged();
                    if (settings.LastSaveFailed) SetModelBusy(false, I18n.T("本机设置保存失败，请检查磁盘，重启前请重试", "Could not save settings. Check storage and retry before restarting."), pal.Danger);
                    RefreshAssistantStatus();
                    Invalidate();
                });
            };
            if (disconnect) hiveEngine.DisconnectModelAsync(settings.AiProviderIndex, completed);
            else hiveEngine.SyncSettingsFromPetAsync(candidate, completed);
        }
    }
}
