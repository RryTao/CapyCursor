using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace CapyCursor
{
    // 用同一个真实的本地引擎验证跨界面、跨存储的结果。
    internal static partial class WorkflowChecks
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        static T Field<T>(object owner, string name)
        {
            return (T)owner.GetType().GetField(name, Hidden).GetValue(owner);
        }

        static object Call(object owner, string name, params object[] args)
        {
            return owner.GetType().GetMethod(name, Hidden).Invoke(owner, args);
        }

        public static void ModelSettings()
        {
            if (AiClient.IsUsableReply("{\"error\":{\"message\":\"failed\"}}") ||
                AiClient.IsUsableReply("{\"content\":\"not a chat completion\"}") ||
                AiClient.IsUsableReply("{\"choices\":[]}") || AiClient.IsUsableReply("<html>service unavailable</html>") ||
                !AiClient.IsUsableReply("{\"choices\":[{\"message\":{\"content\":\"ok\"}}]}"))
                throw new Exception("测试连接误判了模型返回值");
            UserSettings test = new UserSettings { AiBaseUrl = "https://one.invalid/v1", AiApiKey = "only-for-test" };
            if (AiClient.ServiceKey("https://other.invalid", "", test) != "" ||
                AiClient.ServiceKey("https://one.invalid:8080/v1", "", test) != "" ||
                AiClient.ServiceKey("http://one.invalid/v1", "", test) != "" ||
                AiClient.ServiceKey("https://one.invalid/voice", "", test) != test.AiApiKey)
                throw new Exception("扩展服务密钥复用范围有误");

            if (!HiveEngineHost.IsLocalModel(6, "http://127.0.0.1:11434/v1") ||
                HiveEngineHost.IsLocalModel(6, "http://localhost.invalid") || HiveEngineHost.IsLocalModel(1, "http://localhost"))
                throw new Exception("本机兼容接口识别错误");
            string file = UserSettings.FilePath;
            if (!file.StartsWith(VerificationSession.Root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new Exception("自检目录未隔离");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            const string locked = "DPAPI:invalid-test-ciphertext";
            File.WriteAllLines(file, new[] { "activePet=bee_hivenex", "aiKey=" + locked, "voiceCloudKey=" + locked });
            UserSettings old = UserSettings.Load();
            if (old.PetSizeAdjust != 0 || old.BubbleSizeAdjust != 0 || old.PlacedSize100 != 0)
                throw new Exception("旧设置未使用新的桌宠大小默认值");
            old.PetSizeAdjust = -17;
            old.BubbleSizeAdjust = 29;
            old.PlacedSize100 = PetSizing.PlacedSizeFor(176, 1.5f, old.PetSizeAdjust);
            old.ThemeMode = 1;
            old.Save();
            UserSettings reloadedSize = UserSettings.Load();
            if (reloadedSize.PetSizeAdjust != -17 || reloadedSize.BubbleSizeAdjust != 29 || reloadedSize.PlacedSize100 != old.PlacedSize100)
                throw new Exception("重启后桌宠、气泡或拖放尺寸丢失");
            if (!old.ModelKeyLocked || old.LastSaveFailed || old.AiApiKey.Length > 0 ||
                !File.ReadAllText(file).Contains("aiKey=" + locked) || !File.ReadAllText(file).Contains("voiceCloudKey=" + locked))
                throw new Exception("普通设置覆盖了原有的受保护配置");
            old.ReplaceLockedKey("aiKey");
            old.Save();
            if (File.ReadAllText(file).Contains("aiKey=" + locked) || !File.ReadAllText(file).Contains("voiceCloudKey=" + locked))
                throw new Exception("显式替换的密钥范围有误");
            File.Delete(file);
            File.Delete(file + ".bak");

            using (Form frame = new Form { ShowInTaskbar = false, Opacity = 0.01 })
            {
                RoundInputBox box = new RoundInputBox { UsePasswordChar = true, PlaceholderText = "密钥", Width = 184, Height = 38 };
                TextBox other = new TextBox { Top = 60 };
                frame.Controls.Add(other);
                frame.Controls.Add(box);
                frame.Show();
                IntPtr id = box.Inner.Handle;
                for (int i = 0; i < 40; i++)
                {
                    box.FocusEnd();
                    box.Inner.Text = "dummy";
                    if (id != box.Inner.Handle || box.Inner.PasswordChar == '\0' || box.RealText != "dummy")
                        throw new Exception("切换焦点时密钥输入框重建或掩码失效");
                    box.Inner.Text = "";
                    other.Focus();
                    if (box.RealText != "" || box.Inner.Handle != id) throw new Exception("密钥占位文字被当成了输入");
                }
                PillButton button = new PillButton { Top = 110, Text = "键盘测试" };
                frame.Controls.Add(button);
                int clicks = 0;
                button.Click += delegate { clicks++; };
                button.Focus();
                foreach (Keys key in new[] { Keys.Space, Keys.Enter })
                {
                    Call(button, "OnKeyDown", new KeyEventArgs(key));
                    Call(button, "OnKeyDown", new KeyEventArgs(key));
                    Call(button, "OnKeyUp", new KeyEventArgs(key));
                }
                Call(button, "OnClick", new MouseEventArgs(MouseButtons.Right, 1, 4, 4, 0));
                if (clicks != 2) throw new Exception("键盘按钮重复执行或右键误触发");
                CheckPetSizeSlider(frame);
                frame.Close();
            }
            Console.WriteLine("[PASS] 连接测试与异站密钥隔离、保留原密文、焦点切换 40 次及键盘按钮");
        }

        public static void DecisionRouting()
        {
            foreach (bool acceptedFirst in new[] { true, false })
            {
                MessageDispatch request = new MessageDispatch();
                int stops = 0;
                Action stop = delegate { stops++; };
                if (acceptedFirst) request.OnAccepted(stop);
                request.RequestStop();
                request.RequestStop();
                if (!acceptedFirst)
                {
                    if (stops != 0) throw new Exception("消息未接收就发出了停止指令");
                    bool cancelled = false;
                    try { request.CheckPending(); } catch (OperationCanceledException) { cancelled = true; }
                    if (!cancelled) throw new Exception("取消后仍可提交新消息");
                    request.OnAccepted(stop);
                }
                if (stops != 1) throw new Exception("停止指令遗漏或重复");
            }
            using (HiveEngineHost host = new HiveEngineHost())
            {
                JsonValue task = JsonValue.Object().Set("id", "test-child-1")
                    .Set("status", "awaiting_acceptance").Set("toBeeId", "test-helper");
                Call(host, "HandleTaskUpserted", JsonValue.Object().Set("task", task));
                if (Field<Dictionary<string, string>>(host, "surfacedAcceptanceStatus").ContainsKey("test-child-1"))
                    throw new Exception("把等待上级助理验收的分工错误地交给用户决定");

                SwarmStatusSnapshot latest = null;
                host.SwarmStatusChanged += delegate(SwarmStatusSnapshot snap) { latest = snap; };
                JsonValue work = JsonValue.Object().Set("workRootId", "work").Set("status", "running");
                JsonValue owners = JsonValue.Array().Add(JsonValue.Object().Set("botId", "lead"));
                work.Set("owners", owners);
                Call(host, "HandleWorkUpdated", JsonValue.Object().Set("work", work));
                if (latest != null && latest.ActiveHelperCount != 0) throw new Exception("单人对话错误显示帮手");
                owners.Add(JsonValue.Object().Set("botId", "helper"));
                Call(host, "HandleWorkUpdated", JsonValue.Object().Set("work", work));
                if (latest == null || latest.ActiveHelperCount != 1) throw new Exception("协作状态未显示帮手");
                work.Set("status", "completed");
                Call(host, "HandleWorkUpdated", JsonValue.Object().Set("work", work));
                if (latest == null || latest.ActiveHelperCount != 0 || latest.HelperSummary.Length > 0)
                    throw new Exception("任务结束后仍显示帮手在忙");

                JsonValue message = JsonValue.Object().Set("role", "assistant").Set("id", "last")
                    .Set("status", "done").Set("parts", JsonValue.Array()
                        .Add(JsonValue.Object().Set("type", "reasoning").Set("text", "仅内部使用"))
                        .Add(JsonValue.Object().Set("type", "text").Set("text", "已整理"))
                        .Add(JsonValue.Object().Set("type", "note").Set("tone", "warning").Set("text", "附件尚未读取"))
                        .Add(JsonValue.Object().Set("type", "note").Set("tone", "info").Set("text", "两条建议")));
                AssistantMessageView parsed = HiveEngineHost.ParseMessage("example", message);
                if (!parsed.Text.Contains("附件尚未读取") || !parsed.Text.Contains("两条建议") || parsed.Text.Contains("仅内部使用"))
                    throw new Exception("回复漏掉用户提示，或泄露了内部内容");
                JsonValue ev = JsonValue.Object().Set("message", message).Set("conversationId", "example")
                    .Set("messageId", "last").Set("status", "done");
                Call(host, "HandleMessageUpserted", ev);
                Call(host, "HandleTurnFinished", ev);
                if (latest.Emotion == "done") throw new Exception("附有警告的消息被当作完全成功");

                Call(host, "HandleTurnStarted", ev);
                Call(host, "HandleMessageUpserted", ev);
                if (!host.IsConversationBusy("", "example") || host.IsConversationBusy("", "different"))
                    throw new Exception("同一轮中间消息错误地结束了对话，或阻塞了其他对话");
                Call(host, "HandleTurnFinished", ev);
                if (host.IsConversationBusy("", "example")) throw new Exception("回复结束后仍然拦截新消息");
                string spoken = ConversationAnswer.ReadTurn(new List<AssistantMessageView> {
                    new AssistantMessageView { Id = "earlier", ConversationId = "example", Text = "更早的回答" },
                    new AssistantMessageView { Id = "ask", Role = "user", ConversationId = "example", Text = "新问题" },
                    new AssistantMessageView { Id = "first", ConversationId = "example", Text = "第一部分" }, parsed
                }, "last");
                if (spoken.Contains("更早的回答") || spoken.Contains("新问题") ||
                    !spoken.Contains("第一部分") || !spoken.Contains("附件尚未读取"))
                    throw new Exception("朗读的内容遗漏本轮答复或误含上轮消息");

                MethodInfo parse = typeof(HiveEngineHost).GetMethod("ParseBrowserStatus", BindingFlags.Static | BindingFlags.NonPublic);
                JsonValue session = JsonValue.Object().Set("botId", "test-a").Set("state", "login_required").Set("sessionId", "first");
                JsonValue state = JsonValue.Object().Set("sessions", JsonValue.Array().Add(session));
                BrowserStatusDto other = (BrowserStatusDto)parse.Invoke(null, new object[] { "test-b", state });
                if (other.NeedsTakeover) throw new Exception("接管卡片误用了另一位助理的浏览器");
                BrowserStatusDto own = (BrowserStatusDto)parse.Invoke(null, new object[] { "test-a", state });
                if (!HiveEngineHost.SameBrowserRequest(own, "", "first", "request") ||
                    HiveEngineHost.SameBrowserRequest(own, "", "later", "request") ||
                    HiveEngineHost.SameBrowserRequest(own, "", "first", "resume") ||
                    HiveEngineHost.SameBrowserRequest(own, "expired.invalid", "", ""))
                    throw new Exception("旧网页请求仍能提交");
                int count = 0;
                host.BrowserGateRequested += delegate { count++; };
                Call(host, "MaybeEmitBrowserGate", own);
                Call(host, "MaybeEmitBrowserGate", own);
                session.Set("state", "manual_takeover");
                own = (BrowserStatusDto)parse.Invoke(null, new object[] { "test-a", state });
                Call(host, "MaybeEmitBrowserGate", own);
                if (count != 2) throw new Exception("登录失效和人工已接管没有按阶段分别提示");
            }
            Console.WriteLine("[PASS] 内部分工验收和用户确认分开，接管请求按助理与阶段去重");
        }

        public static void ClipboardHistory(string path)
        {
            ClipboardManager history = new ClipboardManager();
            history.AddTextItem("保留项目");
            history.TogglePin(history.Items[0].Id);
            history.AddTextItem("只用一次");
            history.ClearUnpinned();
            File.WriteAllText(path, "");
            history.Load();
            if (history.Items.Count != 1 || !history.Items[0].Pinned)
                throw new Exception("清理后从备份恢复出了已删除的文本");
            history.AddTextItem("移除项目");
            history.Remove(history.Items[1].Id);
            history.AddTextItem("临时项目");
            history.Save(true);
            File.WriteAllText(path, "");
            history.Load();
            if (history.Items.Count != 1 || history.Items[0].Text != "保留项目")
                throw new Exception("退出清理或单项移除未同步备份");
            history.ClearAll();
            File.WriteAllText(path, "");
            history.Load();
            if (history.Items.Count != 0) throw new Exception("清空历史后仍恢复出了旧文本");
            using (Bitmap b = new Bitmap(1600, 900))
            {
                history.AddImageItem(b);
                using (MemoryStream ms = new MemoryStream(history.Items[0].ImagePngBytes))
                using (Image x = Image.FromStream(ms))
                    if (x.Size != b.Size) throw new Exception("剪贴板粘贴使用了缩略图");
            }
            Clipboard.SetText(new string('甲', 24001));
            history.OnClipboardUpdated();
            if (history.Items[0].Text != Clipboard.GetText()) throw new Exception("长文本被静默截断");
            history.ChangeRecording(false, false);
            Clipboard.SetText("暂停期间复制");
            history.OnClipboardUpdated();
            if (history.Search("暂停期间").Count != 0) throw new Exception("暂停记录后仍在采集");
            history.ChangeRecording(true, false);
            DataObject sensitive = new DataObject();
            sensitive.SetText("跳过历史");
            sensitive.SetData("CanIncludeInClipboardHistory", false, new MemoryStream(new byte[4]));
            Clipboard.SetDataObject(sensitive, true);
            history.OnClipboardUpdated();
            if (history.Search("跳过历史").Count != 0) throw new Exception("错误记录了禁止进入历史的数据");
            using (ClipboardManager.SelectionSnapshot skip = new ClipboardManager.SelectionSnapshot())
                if (skip.Capture()) throw new Exception("特殊格式剪贴板应跳过划词");
            using (Bitmap image = new Bitmap(80, 60)) Clipboard.SetImage(image);
            using (ClipboardManager.SelectionSnapshot prior = new ClipboardManager.SelectionSnapshot())
            {
                if (!prior.Capture()) throw new Exception("无法暂存划词前的图片");
                Clipboard.SetText("模拟划词");
                if (!prior.HasChanged) throw new Exception("未检测到新复制的内容");
                prior.Restore();
                using (Image restored = Clipboard.GetImage())
                    if (restored == null || restored.Size != new Size(80, 60)) throw new Exception("划词丢失原图片");
            }
            DataObject rich = new DataObject();
            rich.SetData(DataFormats.UnicodeText, false, "划词前的文本");
            rich.SetData(DataFormats.Rtf, false, @"{\rtf1 测试}");
            Clipboard.SetDataObject(rich, true);
            using (ClipboardManager.SelectionSnapshot prior = new ClipboardManager.SelectionSnapshot())
            {
                if (!prior.Capture()) throw new Exception("无法暂存带格式的剪贴板");
                Clipboard.SetText("模拟划词");
                prior.Restore();
                if (Clipboard.GetText() != "划词前的文本" ||
                    (string)Clipboard.GetDataObject().GetData(DataFormats.Rtf, false) != @"{\rtf1 测试}")
                    throw new Exception("划词后丢失了原文或格式");
            }
            Clipboard.Clear();
            history.ClearAll();
            history.AddTextItem("想置顶的内容");
            history.AddTextItem("新内容");
            using (Icon icon = DesktopPet.CreateCapybaraIcon())
            using (ClipboardWindow window = new ClipboardWindow(history, icon))
            {
                window.ShowAtCursor();
                typeof(ClipboardWindow).GetField("selectedIndex", Hidden).SetValue(window, 1);
                string id = Field<List<ClipItem>>(window, "filtered")[1].Id;
                history.TogglePin(id);
                if (Field<List<ClipItem>>(window, "filtered")[Field<int>(window, "selectedIndex")].Id != id)
                    throw new Exception("置顶重排后选中了其他内容");
                window.Hide();
            }
            history.ClearAll();
            Console.WriteLine("[PASS] 清理备份、置顶选择、长文本、原尺寸图片和划词格式还原");
        }

        public static void Composer(HiveEngineHost host, PetLibrary pets, string second, string path, string oldId, string newId)
        {
            string first = host.GetLeaders().Find(delegate(LeaderBotView bot) { return bot.Id != second; }).Id;
            using (AudioEngine audio = new AudioEngine(true))
            using (ReminderEngine reminders = new ReminderEngine())
            using (Icon icon = DesktopPet.CreateCapybaraIcon())
            using (StudioWindow sw = new StudioWindow(new UserSettings(), pets, audio, reminders, host, null, icon))
            {
                UserSettings prefs = Field<UserSettings>(sw, "settings");
                string primary = host.ActiveBotId;
                string otherId = primary == first ? second : first;
                prefs.ActivePetId = "bee_hivenex";
                prefs.BindPetToLeader(primary, "bee_hivenex");
                FieldInfo designTarget = typeof(StudioWindow).GetField("dressTargetLeaderId", Hidden);
                designTarget.SetValue(sw, otherId);
                using (var popup = new AiPopupWindow(prefs, reminders, new ClipboardManager(), host, null, icon))
                {
                    sw.RequestOpenPetChat += popup.OpenForPetDesign;
                    try
                    {
                        typeof(Control).GetMethod("OnClick", Hidden).Invoke(Field<Control>(sw, "btnWsOpenChat"), new object[] { EventArgs.Empty });
                        if (popup.TargetBotId != otherId || host.ActiveBotId != primary)
                            throw new Exception("聊天捏宠没有打开当前装扮对象");
                    }
                    finally { sw.RequestOpenPetChat -= popup.OpenForPetDesign; }
                }
                designTarget.SetValue(sw, primary);
                PetSpec generated = PetSpec.FromSpriteImage("样例", "延迟完成", "", "");
                using (Bitmap b = new Bitmap(48, 48))
                using (MemoryStream ms = new MemoryStream())
                {
                    b.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    Call(sw, "SaveAndDressSprite", generated, ms.ToArray(), otherId);
                }
                if (prefs.GetPetForLeader(otherId, 1) != generated.Id || prefs.ActivePetId != "bee_hivenex")
                    throw new Exception("画图期间切换助手造成换装错位");
                using (File.Open(generated.SpritePath, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    if (pets.RemoveCustom(generated.Id) || pets.FindById(generated.Id) != generated ||
                        !File.Exists(Path.ChangeExtension(generated.SpritePath, "pet")))
                        throw new Exception("删除失败却移除了造型配置");
                }
                if (!pets.RemoveCustom(generated.Id) || File.Exists(generated.SpritePath))
                    throw new Exception("释放占用后无法删除测试造型");

                Control input = Field<Control>(sw, "chatInput");
                List<string> files = Field<List<string>>(sw, "pendingAttachments");
                Call(sw, "SelectLeaderById", first);
                input.Text = "待办：正在选字";
                input.GetType().GetField("imeComposing", Hidden).SetValue(input, true);
                Call(sw, "OnChatInputKeyDown", input, new KeyEventArgs(Keys.Enter));
                input.GetType().GetField("imeComposing", Hidden).SetValue(input, false);
                if (input.Text != "待办：正在选字") throw new Exception("工作台在输入法选字时发送了消息");
                input.Text = "这是给第一位的草稿";
                Call(sw, "AddPendingAttachments", (object)new string[] { path });
                Call(sw, "SelectLeaderById", second);
                if (files.Count != 0 || input.Text != "") throw new Exception("上一位助理的文字或附件带到了新对话");
                input.Text = "第二条";
                Call(sw, "SelectLeaderById", first);
                if (files.Count != 1 || files[0] != path || input.Text != "这是给第一位的草稿")
                    throw new Exception("切回原对话没有恢复文字与附件");
                if (sw.A2AUnreadCount != 0 || Field<bool>(sw, "a2aLanListening"))
                    throw new Exception("真实助理显示了预览用的好友未读数或局域网状态");
                if ((bool)Call(sw, "IsNameInRoster", "简报总管的同名新助手"))
                    throw new Exception("市场不应当把名称相似的助理标为已加入");
                if (!host.GetChats(second).Exists(delegate(ConversationEntry c) { return c.Id == oldId; }) ||
                    host.SelectChat(first, oldId) || !host.SelectChat(second, oldId))
                    throw new Exception("历史不完整或允许打开其他助手的会话");
                Call(sw, "SelectLeaderById", second);
                if (input.Text != "" || Field<string>(sw, "selectedConvId") != oldId)
                    throw new Exception("历史对话误用了另一段会话的草稿");
                input.Text = "历史草稿";
                if (!host.SelectChat(second, newId)) throw new Exception("新会话丢失");
                Call(sw, "SelectLeaderById", second);
                if (input.Text != "第二条") throw new Exception("回到新会话没有找回输入");
                if (!host.SelectChat(second, oldId)) throw new Exception("切回历史失败");
                Call(sw, "SelectLeaderById", second);
                if (input.Text != "历史草稿") throw new Exception("历史对话未能独立保存草稿");
                Call(sw, "SelectLeaderById", first);
                if (files.Count != 1 || files[0] != path) throw new Exception("切换对话后其他助手的附件丢失");
                using (AiPopupWindow quick = new AiPopupWindow(new UserSettings(), reminders, new ClipboardManager(), host, null, icon))
                {
                    Call(quick, "ChoosePopupTarget", second);
                    RoundInputBox quickInput = Field<RoundInputBox>(quick, "inputBox");
                    quickInput.RealText = "待办：正在选字";
                    object cue = Field<object>(quick, "inputCueHelper");
                    cue.GetType().GetField("imeComposing", Hidden).SetValue(cue, true);
                    Call(quick, "OnInputKeyDown", quickInput.Inner, new KeyEventArgs(Keys.Enter));
                    cue.GetType().GetField("imeComposing", Hidden).SetValue(cue, false);
                    if (quickInput.RealText != "待办：正在选字") throw new Exception("快捷窗口在输入法选字时发送了消息");
                    quickInput.RealText = "保留原文";
                    Call(quick, "TriggerStarter", 2);
                    if (!quickInput.RealText.EndsWith("保留原文")) throw new Exception("翻译入口清空了输入");
                    string draftText = quickInput.RealText;
                    string other = path + ".other";
                    File.WriteAllText(other, "另一份附件");
                    quick.OpenWithDroppedFiles(second, new[] { path });
                    quick.OpenWithDroppedFiles(second, new[] { path, other });
                    quickInput.RealText = "第一行\r\n第二行\r\n第三行";
                    if (quickInput.Inner.ClientSize.Height < 3 * quickInput.Inner.Font.Height)
                        throw new Exception("快捷输入框没有随多行文字展开");
                    quickInput.RealText = draftText;
                    if (Field<string[]>(quick, "attachedFiles").Length != 2) throw new Exception("连续添加附件未追加去重");
                    if (!host.SelectChat(second, newId)) throw new Exception("无法切换到其他对话");
                    quick.RefreshSwarmHeader();
                    if (quickInput.RealText != "" || Field<string[]>(quick, "attachedFiles") != null)
                        throw new Exception("快捷窗口草稿进入了错误的历史对话");
                    host.SelectChat(second, oldId);
                    quick.RefreshSwarmHeader();
                    if (quickInput.RealText != draftText || Field<string[]>(quick, "attachedFiles").Length != 2)
                        throw new Exception("快捷窗口未恢复当前历史的草稿");
                    Call(quick, "RemoveFile", path);
                    if (Field<string[]>(quick, "attachedFiles")[0] != other || !File.Exists(path))
                        throw new Exception("移除附件误删了文件或其他附件");
                    // 直接调用接收事件，避免用真实的云端模型验证多段答复。
                    typeof(AiPopupWindow).GetField("hiveBusy", Hidden).SetValue(quick, true);
                    typeof(AiPopupWindow).GetField("currentTurnConvId", Hidden).SetValue(quick, oldId);
                    Call(quick, "OnHiveMessageUpdated", new AssistantMessageView { Id = "part1", ConversationId = oldId, Text = "第一段" });
                    Call(quick, "OnHiveMessageUpdated", new AssistantMessageView { Id = "part2", ConversationId = oldId, Text = "第二段" });
                    Call(quick, "OnHiveTurnFinished", oldId, "part2", "done");
                    Application.DoEvents();
                    string reply = Field<string>(quick, "lastAssistantReply");
                    if (!reply.Contains("第一段") || !reply.Contains("第二段")) throw new Exception("多段答复的复制内容不完整");
                    object original = Call(quick, "CapturePopupDraft");
                    Call(quick, "ClearAttachment");
                    quickInput.RealText = "新草稿";
                    Call(quick, "RecoverPopupDraft", original, "模拟失败");
                    if (quickInput.RealText != "新草稿") throw new Exception("失败覆盖了下一条草稿");
                    host.SelectChat(second, newId);
                    quick.RefreshSwarmHeader();
                    Call(quick, "SwapFailedPopupDraft");
                    if (quickInput.RealText == draftText || Field<string[]>(quick, "attachedFiles") != null)
                        throw new Exception("另一对话能恢复失败附件");
                    host.SelectChat(second, oldId);
                    quick.RefreshSwarmHeader();
                    Call(quick, "SwapFailedPopupDraft");
                    if (quickInput.RealText != draftText || Field<string[]>(quick, "attachedFiles")[0] != other)
                        throw new Exception("原消息和附件丢失");
                    Call(quick, "SwapFailedPopupDraft");
                    if (quickInput.RealText != "新草稿") throw new Exception("新草稿未保留");
                    CheckFrequentComposer(sw, quick, first, second, path, other);
                    CheckLockedBatch(host, first, other);
                    quick.CloseForQuit();
                    File.Delete(other);
                }
                sw.ReleaseCachedResources();
                sw.CloseForQuit();
            }
            using (ManualResetEvent done = new ManualResetEvent(false))
            {
                string error = "";
                host.SendMessageToLeaderAsync(second, "不可单独发送", new string[] { path, path + ".missing" },
                    delegate(string cid) { done.Set(); }, delegate(string message) { error = message; done.Set(); });
                if (!done.WaitOne(12000) || string.IsNullOrWhiteSpace(error))
                    throw new Exception("附件不完整时仍然发送了部分内容");
            }
            Console.WriteLine("[PASS] 工作台及快捷窗口隔离助手与历史草稿，追加附件、去重、移除与缺件阻止发送");
        }

        public static void LocalActions()
        {
            EnglishActions();
            BilingualWindows();
            TaskRequests();
            DailyTools();
            DailyWindows();
            PeekInPlace();
            DropTools();
            SelectionNotes();
            DictationTools();
            DailyScope();
            InboxItems();
            SnoozedItems();
            InboxWindows();
            CheckFollowSize();
            CheckScreenCorners();
            CheckPointerStop();
            CheckDragWatch();
            CheckPetDesign();
            CheckSteadyHover();
            CheckDirectReply();
            CheckReplyWindows();
            CheckHotkeyChanges();
            CheckSingleShortcut();
            CheckTextLayout();
            CheckDrawerNavigation();
            CheckAnimatedSurfaces();
            CheckPetInteractions();
            CheckDailyRequests();
            double seconds;
            string label, todo;
            if (ReminderEngine.TryParseOfflineReminder("帮我总结这半小时的会议内容", out seconds, out label) ||
                ReminderEngine.TryParseOfflineReminder("帮我写一篇十五分钟的讲话稿", out seconds, out label) ||
                ReminderEngine.TryParseOfflineReminder("帮我写一篇关于3分钟后会发生什么的短文", out seconds, out label))
                throw new Exception("普通聊天被当成了闹钟");
            if (!ReminderEngine.TryParseOfflineReminder("半个小时后提醒我喝水", out seconds, out label) ||
                seconds != 1800 || label != "喝水") throw new Exception("半个小时的提醒丢失了内容");
            if (!ReminderEngine.TryParseOfflineReminder("1小时30分钟后提醒我交稿", out seconds, out label) ||
                seconds != 5400 || label != "交稿") throw new Exception("组合时长或提醒内容错误");
            if (!ReminderEngine.TryParseOfflineReminder("十五分钟后提醒我检查三份文件", out seconds, out label) ||
                seconds != 900 || label != "检查三份文件" ||
                !ReminderEngine.TryParseOfflineReminder("一个半小时后叫我开会", out seconds, out label) ||
                seconds != 5400 || label != "开会" ||
                !ReminderEngine.TryParseOfflineReminder("两小时二十五分钟后提醒我后台上线", out seconds, out label) ||
                seconds != 8700 || label != "后台上线") throw new Exception("中文时长或提醒正文处理错误");
            if (ReminderEngine.TryParseOfflineTodo("待办事项有哪些？", out todo) ||
                ReminderEngine.TryParseOfflineTodo("todoist 的用法", out todo))
                throw new Exception("待办查询被识别为新增任务");
            using (ReminderEngine re = new ReminderEngine())
            {
                ReminderItem far = re.AddAfterSeconds(172800, "交稿");
                if (Math.Abs((far.FireAt - DateTime.Now).TotalSeconds - 172800) > 2)
                    throw new Exception("两天后的提醒被提前到了一天后");
                re.ClearAll();
                List<TodoItem> created = new List<TodoItem>();
                TodoItem first = re.AddTodo("最早的未完成任务");
                created.Add(first);
                string reply;
                bool applied;
                if (!re.TryHandleLocalMessage("待办：", null, out reply, out applied) || applied ||
                    !reply.Contains("补充")) throw new Exception("空白待办不应提交或发给模型");
                using (File.Open(ReminderEngine.TodoFilePath, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    int count = re.Todos.Count;
                    if (!re.TryHandleLocalMessage("待办：先保留草稿", null, out reply, out applied) ||
                        applied || reply != ReminderEngine.TodoWriteError || re.Todos.Count != count)
                        throw new Exception("待办写入失败仍报告已保存");
                    re.ToggleTodo(first.Id);
                    if (first.Done) throw new Exception("待办更新失败时状态未恢复");
                    re.RemoveTodo(first.Id);
                    if (!re.Todos.Contains(first)) throw new Exception("待办删除失败时状态未恢复");
                }
                for (int i = 0; i < 30; i++) created.Add(re.AddTodo("未完成任务 " + i));
                if (!re.Todos.Contains(first)) throw new Exception("新增待办不应挤掉最早的一项");
                foreach (TodoItem item in created) re.RemoveTodo(item.Id);
            }
            Console.WriteLine("[PASS] 本地提醒意图、组合时长、长时提醒、待办不丢失");
        }

        static List<string> ReadSegment(HiveEngineHost host, string id, string key)
        {
            JsonValue memory = host.InvokeSync("memory.get", JsonValue.Object().Set("botId", id), 10000);
            foreach (JsonValue segment in memory.GetArray("segments"))
                if (segment.GetString("key") == key) return segment.GetStringList("lines");
            return new List<string>();
        }

        public static void Handbook(HiveEngineHost host, string id, string path, string text)
        {
            const string note = "守则导出后新增的资料";
            JsonValue lines = JsonValue.Array().Add(JsonValue.FromString(note));
            host.InvokeSync("memory.set", JsonValue.Object().Set("botId", id)
                .Set("segments", JsonValue.Object().Set("context", lines)), 10000);
            string next = text.Replace("季度经营复盘", "季度收支复核");
            File.WriteAllText(path, next, new UTF8Encoding(true));
            string error;
            if (!host.SyncLeaderHandbookFromFile(path, out error)) throw new Exception(error);
            if (!ReadSegment(host, id, "context").Contains(note))
                throw new Exception("仅修改岗位时，工作守则覆盖了刚更新的项目背景");
            string conflicting = next.Replace("重点跟进四季度乌龙茶与桂花奶盖销量台账", "本地另一个版本");
            File.WriteAllText(path, conflicting, new UTF8Encoding(true));
            if (host.SyncLeaderHandbookFromFile(path, out error) || string.IsNullOrEmpty(error) ||
                !ReadSegment(host, id, "context").Contains(note) || !File.ReadAllText(path).Contains("本地另一个版本"))
                throw new Exception("同一段在两处修改，应同时保留文件与引擎内容并提示冲突");
            File.WriteAllText(path, next, new UTF8Encoding(true));
            Console.WriteLine("[PASS] 守则只更新有改动的段落，同段冲突保留两版");
        }
    }
}
