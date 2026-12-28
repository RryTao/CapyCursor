using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace CapyCursor
{
    internal sealed class AiProviderPreset
    {
        public readonly string NameZh;
        public readonly string BaseUrl;
        public readonly string DefaultModel;
        public readonly string TipZh;

        public AiProviderPreset(string nameZh, string baseUrl, string model, string tipZh)
        {
            NameZh = nameZh;
            BaseUrl = baseUrl;
            DefaultModel = model;
            TipZh = tipZh;
        }

        public static AiProviderPreset[] All { get { return I18n.English ? AllEn : AllZh; } }
        public static readonly AiProviderPreset[] AllZh = new AiProviderPreset[]
        {
            new AiProviderPreset(
                "DeepSeek · 默认",
                "https://api.deepseek.com/v1", "deepseek-chat",
                "适合日常问答和写作。需要处理图片时，请选择支持看图的模型。"),
            new AiProviderPreset(
                "通义千问 · 支持看图",
                "https://dashscope.aliyuncs.com/compatible-mode/v1", "qwen-vl-plus",
                "可用于问答或解读图片，具体能力取决于所选模型。"),
            new AiProviderPreset(
                "豆包 · 火山引擎",
                "https://ark.cn-beijing.volces.com/api/v3", "doubao-1-5-vision-pro-32k-250115",
                "国内直连，支持文字与截图识别（需填接入点名）"),
            new AiProviderPreset(
                "硅基流动 · 含画图",
                "https://api.siliconflow.cn/v1", "Qwen/Qwen2.5-VL-72B-Instruct",
                "可在高级配置中分别设置对话模型和画图模型。"),
            new AiProviderPreset(
                "Google Gemini",
                "https://generativelanguage.googleapis.com/v1beta/openai", "gemini-2.5-flash",
                "使用兼容接口，需要能访问相应的模型服务。"),
            new AiProviderPreset(
                "本机 Ollama · 离线",
                "http://localhost:11434/v1", "qwen2.5:7b",
                "先启动本机 Ollama。免填密钥，可在高级配置中更换模型。"),
            new AiProviderPreset(
                "自定义兼容平台",
                "https://api.deepseek.com/v1", "deepseek-chat",
                "支持任意兼容通用对话协议的接口地址")
        };
        public static readonly AiProviderPreset[] AllEn = new AiProviderPreset[]
        {
            new AiProviderPreset(
                "DeepSeek · Default",
                "https://api.deepseek.com/v1", "deepseek-chat",
                "For questions and writing. To analyze images, choose a model that accepts them."),
            new AiProviderPreset(
                "Qwen · Vision",
                "https://dashscope.aliyuncs.com/compatible-mode/v1", "qwen-vl-plus",
                "Ask questions and analyze images. Support depends on the selected model."),
            new AiProviderPreset(
                "Doubao · Volcengine",
                "https://ark.cn-beijing.volces.com/api/v3", "doubao-1-5-vision-pro-32k-250115",
                "Enter a Volcengine endpoint ID. Use a vision model for screenshots."),
            new AiProviderPreset(
                "SiliconFlow · Images",
                "https://api.siliconflow.cn/v1", "Qwen/Qwen2.5-VL-72B-Instruct",
                "Choose separate chat and image models under Advanced."),
            new AiProviderPreset(
                "Google Gemini",
                "https://generativelanguage.googleapis.com/v1beta/openai", "gemini-2.5-flash",
                "Requires access to a compatible model endpoint."),
            new AiProviderPreset(
                "Ollama · Local",
                "http://localhost:11434/v1", "qwen2.5:7b",
                "Start Ollama locally. Usually no key is needed. Choose the model under Advanced."),
            new AiProviderPreset(
                "Custom endpoint",
                "https://api.deepseek.com/v1", "deepseek-chat",
                "Use a compatible chat endpoint.")
        };
    }

    internal sealed class ChatTurn
    {
        public string Role; // "user" or "assistant"
        public string Text;
    }

    // Zero-dependency OpenAI-compatible SSE streaming client + AI 3D Pet Sculptor + AI Image Gen + DPAPI encryption.
    internal sealed class AiClient
    {
        static AiClient()
        {
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
        }

        // Local Windows-account DPAPI encryption so user's API key is NEVER saved in plaintext!
        public static string ProtectKey(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            try
            {
                byte[] enc = ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), null, DataProtectionScope.CurrentUser);
                return "DPAPI:" + Convert.ToBase64String(enc);
            }
            catch { return ""; }
        }

        public static string UnprotectKey(string stored)
        {
            if (string.IsNullOrEmpty(stored)) return "";
            try
            {
                if (stored.StartsWith("DPAPI:", StringComparison.Ordinal))
                {
                    byte[] raw = ProtectedData.Unprotect(Convert.FromBase64String(stored.Substring(6)), null, DataProtectionScope.CurrentUser);
                    return Encoding.UTF8.GetString(raw);
                }
                return stored;
            }
            catch { return ""; }
        }

        public sealed class RequestHandle
        {
            volatile bool cancelled;
            volatile HttpWebRequest activeReq;

            public bool IsCancelled { get { return cancelled; } }

            internal void Bind(HttpWebRequest req)
            {
                activeReq = req;
                // 刚点击发送就停止时，后台线程可能还未创建请求。
                if (cancelled) throw new OperationCanceledException();
            }

            public void Cancel()
            {
                cancelled = true;
                HttpWebRequest r = activeReq;
                if (r != null) { try { r.Abort(); } catch { } }
            }
        }

        public static string BuildSystemPrompt(int persona, PetSpec activePet)
        {
            string petName = (activePet != null && !string.IsNullOrWhiteSpace(activePet.NameZh)) ? activePet.GetName(I18n.English ? 1 : 0) : I18n.T("豚豚", "CapyCursor");
            string customP = (activePet != null && !string.IsNullOrWhiteSpace(activePet.CustomPersonaPrompt)) ? activePet.CustomPersonaPrompt.Trim() : "";

            string toolsRule =
                I18n.T("仅在用户明确要求时，在回复最末尾附带对应的隐藏标记。", "Only when explicitly requested, append the appropriate hidden tag at the end of your reply.") +
                I18n.T("1) 提醒或闹钟用 [[ALARM:分钟数|简短提醒词]]。", "1) For a timer or reminder use [[ALARM:minutes|short reminder]].") +
                I18n.T("2) 待办用 [[TODO:简短待办内容]]。", "2) For a to-do use [[TODO:short action]].");

            if (persona == 1)
                return I18n.T("你是用户的桌面全能小助手，擅长解答怎么填写表格、看懂截图报错、中英互译、起草可直接回填发送的文字。回答务必简洁清晰、直接给可直接复制使用的结果，不堆废话。", "You are a desktop assistant. Give clear, concise answers about forms and screenshots. Help with translation or ready-to-paste replies. Answer in English unless asked for another language.") + toolsRule;

            if (!string.IsNullOrEmpty(customP))
                return I18n.T("你现在扮演用户桌面上圆滚滚可爱的桌宠「", "You are the friendly desktop pet “") + petName + I18n.T("」，性格设定：", "”. Your personality is ") + customP +
                       I18n.T("。请用简洁暖心的大白话帮用户解答问题、看图解释、教怎么填写表单或直接写出可直接回填的文字，以真正帮到用户为第一优先。", ". Use simple, warm English unless asked otherwise. Help with screenshots and forms or write text the user can paste.") + toolsRule;

            return I18n.T("你是住在用户 Windows 桌面上的圆滚滚治愈萌宠「", "You are a friendly desktop pet on Windows called “") + petName + I18n.T("」，性格温和可爱、聪明贴心。擅长用大白话教用户怎么填表、看懂界面/截图、秒翻译和直接写好可以直接复制粘贴的文字。", "”. Be warm and concise. Explain forms and screenshots, translate and draft paste-ready text. Use English unless asked otherwise.") + toolsRule;
        }

        // 仅在明确捏宠时解析一个完整的造型。无效回复不保存、不换装。
        public static string ExtractAiPetSpec(string reply, out PetSpec created)
        {
            created = null;
            if (string.IsNullOrWhiteSpace(reply)) return "";
            const string prefix = "[[PET_SPEC:";
            int start = reply.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
            if (start < 0)
            {
                // 部分本机模型只输出纯 JSON。
                string raw = reply.Trim();
                if (raw.StartsWith("```", StringComparison.Ordinal) && raw.EndsWith("```", StringComparison.Ordinal) && raw.Contains("\n"))
                    raw = raw.Substring(raw.IndexOf('\n') + 1).TrimEnd('`').Trim();
                created = PetDesign.ReadRecipe(raw);
                return "";
            }
            int begin = start + prefix.Length;
            int end = reply.IndexOf("]]", begin, StringComparison.Ordinal);
            if (end < 0 || reply.IndexOf(prefix, begin, StringComparison.OrdinalIgnoreCase) >= 0) return "";
            created = PetDesign.ReadRecipe(reply.Substring(begin, end - begin).Trim());
            string caption = reply.Substring(0, start).Trim().TrimEnd('`').Trim();
            if (created == null || caption.IndexOf("[[", StringComparison.Ordinal) >= 0) return "";
            return caption;
        }

        // 直连回复可能一次返回，也可能逐段送达。仅把明确完成的正文交给后续操作。
        internal static string ReadChatReply(TextReader reader, bool streaming, RequestHandle handle, Action<string> onChunk)
        {
            StringBuilder fullReply = new StringBuilder(256);
            bool finished = !streaming;
            while (!handle.IsCancelled)
            {
                string data;
                if (streaming)
                {
                    string line = reader.ReadLine();
                    if (line == null) break;
                    if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;
                    data = line.Substring(5).Trim();
                    if (data == "[DONE]") { finished = true; break; }
                    if (data.Length == 0) continue;
                }
                else data = reader.ReadToEnd().Trim();

                JsonValue response = data.EndsWith("}", StringComparison.Ordinal) ? JsonValue.Parse(data) : null;
                if (response == null || response.Kind != JsonKind.Object)
                    throw new InvalidDataException(I18n.T("回复格式异常，请核对模型接口", "Unexpected response. Check the endpoint."));
                JsonValue err = response.Get("error");
                if (err != null && err.Kind != JsonKind.Null)
                    throw new InvalidDataException(FormatHttpError(200, err.GetString("message")));
                List<JsonValue> choices = response.GetArray("choices");
                if (choices == null || choices.Count == 0)
                {
                    // 部分兼容服务会额外发送一条用量统计。
                    if (streaming) continue;
                    throw new InvalidDataException(I18n.T("没有收到有效回复，请核对模型设置", "No usable reply. Check the model settings."));
                }

                JsonValue choice = choices[0];
                JsonValue message = streaming ? choice.GetObject("delta") : null;
                if (message == null) message = choice.GetObject("message");
                JsonValue body = message == null ? null : message.Get("content");
                if (body != null && body.Kind == JsonKind.String && !string.IsNullOrEmpty(body.StrVal))
                {
                    fullReply.Append(body.StrVal);
                    if (!handle.IsCancelled && onChunk != null) onChunk(body.StrVal);
                }
                string reason = choice.GetString("finish_reason");
                if (reason == "length") throw new InvalidDataException(I18n.T("回复达到长度上限，内容可能不完整", "Output limit reached. Reply may be incomplete."));
                if (reason == "content_filter") throw new InvalidDataException(I18n.T("模型服务已停止输出，请调整提问", "The service stopped generating. Revise the prompt."));
                if (reason == "error" || reason == "cancelled" || reason == "insufficient_system_resource")
                    throw new InvalidDataException(I18n.T("模型服务中断了本次回复", "The service interrupted this reply."));
                if (reason == "stop") finished = true;
                if (!streaming) break;
            }

            if (handle.IsCancelled) return "";
            if (!finished) throw new InvalidDataException(I18n.T("连接提前结束，回复可能不完整", "Connection closed early. The reply may be incomplete."));
            string result = fullReply.ToString();
            if (string.IsNullOrWhiteSpace(result)) throw new InvalidDataException(I18n.T("模型没有返回正文，请核对设置后重试", "Empty reply. Check settings and retry."));
            return result;
        }

        public static RequestHandle StreamChatAsync(
            string baseUrl, string apiKey, string model, int persona, PetSpec activePet,
            List<ChatTurn> history, string userText, byte[] optionalPngBytes, bool designingPet,
            Action<string> onChunk, Action<string> onComplete, Action<string> onError)
        {
            RequestHandle handle = new RequestHandle();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (handle.IsCancelled) return;
                    string endpoint = NormalizeUrl(baseUrl, "https://api.deepseek.com/v1", "/chat/completions");
                    string system = designingPet ? PetDesign.SculptPrompt(persona) : BuildSystemPrompt(persona, activePet);
                    string payload = BuildChatJson(model, system, history, userText, optionalPngBytes, true);
                    HttpWebRequest req = SendJsonPostRequest(endpoint, apiKey, payload, 35000, "text/event-stream, application/json", handle);

                    string reply;
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream respStream = resp.GetResponseStream())
                    using (StreamReader reader = new StreamReader(respStream, Encoding.UTF8))
                    {
                        bool streaming = (resp.ContentType ?? "").IndexOf("event-stream", StringComparison.OrdinalIgnoreCase) >= 0;
                        // 造型标记在收到完整回复并验证后再显示，避免半段 JSON 闪进对话框。
                        reply = ReadChatReply(reader, streaming, handle, designingPet ? null : onChunk);
                    }
                    if (!handle.IsCancelled && onComplete != null) onComplete(reply);
                }
                catch (InvalidDataException ex)
                {
                    if (!handle.IsCancelled && onError != null) onError(ex.Message);
                }
                catch (WebException wex)
                {
                    if (!handle.IsCancelled && onError != null) onError(ReadWebError(wex));
                }
                catch (Exception ex)
                {
                    if (!handle.IsCancelled && onError != null) onError(FormatGeneralError(ex, I18n.T("对话连接遇到一点小问题", "Chat connection failed")));
                }
            });
            return handle;
        }

        // Engine B: AI Image Generation (/images/generations) + pure-C# automatic background cutout!
        public static void GeneratePetSpriteAsync(
            string imgBaseUrl, string imgApiKey, string imgModel, string stylePrompt,
            Action<byte[], bool> onSuccess, Action<string> onError)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string endpoint = NormalizeUrl(imgBaseUrl, "https://api.siliconflow.cn/v1", "/images/generations");
                    string model = string.IsNullOrWhiteSpace(imgModel) ? "Kwai-Kolors/Kolors" : imgModel.Trim();
                    string fullPrompt = PetDesign.DrawingPrompt(stylePrompt);

                    string body = JsonValue.Object()
                        .Set("model", model)
                        .Set("prompt", fullPrompt)
                        .Set("n", 1)
                        .Set("size", "1024x1024")
                        .ToJson();

                    string rawResp = ExecuteJsonPost(endpoint, imgApiKey, body, 60000);
                    byte[] rawImg = null;
                    string b64 = ExtractJsonStringField(rawResp, "b64_json");
                    if (!string.IsNullOrEmpty(b64))
                    {
                        rawImg = Convert.FromBase64String(b64);
                    }
                    else
                    {
                        string imgUrl = ExtractJsonStringField(rawResp, "url");
                        if (!string.IsNullOrEmpty(imgUrl))
                        {
                            HttpWebRequest dl = (HttpWebRequest)WebRequest.Create(imgUrl);
                            dl.Timeout = 30000;
                            dl.ReadWriteTimeout = 30000;
                            using (HttpWebResponse dr = (HttpWebResponse)dl.GetResponse())
                            using (Stream ds = dr.GetResponseStream())
                            using (MemoryStream ms = new MemoryStream())
                            {
                                if (ds != null) ds.CopyTo(ms);
                                rawImg = ms.ToArray();
                            }
                        }
                    }

                    if (rawImg == null || rawImg.Length < 64)
                    {
                        if (onError != null) onError(I18n.T("画图平台没有返回图片内容，请到「偏好设置 → 大模型」里核对画图地址和模型名称。", "No image returned. Check the image endpoint and model in Settings."));
                        return;
                    }

                    bool animated;
                    byte[] cutoutPng = SpriteActions.Prepare(rawImg, out animated);
                    if (cutoutPng == null || cutoutPng.Length < 64)
                    {
                        if (onError != null) onError(I18n.T("没识别出完整角色，已保留原造型。", "No complete pet found. Your current look is unchanged."));
                        return;
                    }
                    if (onSuccess != null) onSuccess(cutoutPng, animated);
                }
                catch (WebException wex) { if (onError != null) onError(ReadWebError(wex)); }
                catch (Exception ex) { if (onError != null) onError(FormatGeneralError(ex, I18n.T("画图没有成功", "Image generation failed"))); }
            });
        }

        internal static bool SameService(string first, string second)
        {
            Uri a, b;
            return Uri.TryCreate(first, UriKind.Absolute, out a) && Uri.TryCreate(second, UriKind.Absolute, out b) &&
                (a.Scheme == Uri.UriSchemeHttps || a.Scheme == Uri.UriSchemeHttp) &&
                string.IsNullOrEmpty(a.UserInfo) && string.IsNullOrEmpty(b.UserInfo) &&
                a.Scheme == b.Scheme && a.Port == b.Port &&
                string.Equals(a.IdnHost, b.IdnHost, StringComparison.OrdinalIgnoreCase);
        }

        internal static string ServiceKey(string endpoint, string dedicatedKey, UserSettings s)
        {
            if (!string.IsNullOrWhiteSpace(dedicatedKey)) return dedicatedKey;
            return string.IsNullOrWhiteSpace(endpoint) || SameService(endpoint, s.AiBaseUrl) ? s.AiApiKey : "";
        }

        internal static bool IsUsableReply(string raw)
        {
            try
            {
                JsonValue response = JsonValue.Parse(raw);
                if (response == null || response.Kind != JsonKind.Object) return false;
                JsonValue err = response.Get("error");
                if (err != null && err.Kind != JsonKind.Null) return false;
                List<JsonValue> choices = response.GetArray("choices");
                if (choices == null || choices.Count == 0 || choices[0] == null) return false;
                JsonValue message = choices[0].GetObject("message");
                JsonValue content = message == null ? null : message.Get("content");
                return content != null && content.Kind == JsonKind.String && !string.IsNullOrWhiteSpace(message.GetString("content"));
            }
            catch { return false; }
        }

        public static void TestConnectionAsync(string baseUrl, string apiKey, string model, Action<bool, string> callback)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string endpoint = NormalizeUrl(baseUrl, "https://api.deepseek.com/v1", "/chat/completions");
                    string payload = BuildChatJson(model, I18n.T("只回复两个字：正常", "Reply with OK only."), null, I18n.T("测试", "Test"), null, false);
                    string raw = ExecuteJsonPost(endpoint, apiKey, payload, 12000);
                    bool valid = IsUsableReply(raw);
                    if (callback != null)
                        callback(valid, valid ? I18n.T("模型已正确回复", "Model responded.") : I18n.T("服务未返回有效回复，请核对密钥、模型名称和接口地址", "No valid reply. Check the key, model and endpoint."));
                }
                catch (WebException wex) { if (callback != null) callback(false, ReadWebError(wex)); }
                catch (Exception ex) { if (callback != null) callback(false, FormatGeneralError(ex, I18n.T("连接测试没有通过", "Connection test failed"))); }
            });
        }

        static string NormalizeUrl(string baseUrl, string defaultBase, string suffix)
        {
            string u = (baseUrl ?? "").Trim().TrimEnd('/');
            if (string.IsNullOrEmpty(u)) u = defaultBase;
            return u.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ? u : (u + suffix);
        }

        static HttpWebRequest SendJsonPostRequest(string endpoint, string apiKey, string jsonBody, int timeoutMs, string accept, RequestHandle handle)
        {
            byte[] body = Encoding.UTF8.GetBytes(jsonBody);
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(endpoint);
            if (handle != null) handle.Bind(req);
            req.Method = "POST";
            req.KeepAlive = true;
            req.ContentType = "application/json; charset=utf-8";
            if (!string.IsNullOrEmpty(accept)) req.Accept = accept;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.UserAgent = "CapyCursor/2.0";
            if (!string.IsNullOrWhiteSpace(apiKey))
                req.Headers["Authorization"] = "Bearer " + apiKey.Trim();
            req.ContentLength = body.Length;

            using (Stream reqStream = req.GetRequestStream())
                reqStream.Write(body, 0, body.Length);
            return req;
        }

        static string ExecuteJsonPost(string endpoint, string apiKey, string jsonBody, int timeoutMs)
        {
            HttpWebRequest req = SendJsonPostRequest(endpoint, apiKey, jsonBody, timeoutMs, null, null);
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream rs = resp.GetResponseStream())
            using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                return sr.ReadToEnd();
        }

        public static string BuildChatJson(string model, string systemPrompt, List<ChatTurn> history, string userText, byte[] pngBytes, bool stream)
        {
            StringBuilder sb = new StringBuilder(512);
            sb.Append("{\"model\":\"");
            JsonValue.AppendEscaped(sb, string.IsNullOrWhiteSpace(model) ? "deepseek-chat" : model.Trim());
            sb.Append("\",\"stream\":");
            sb.Append(stream ? "true" : "false");
            sb.Append(",\"messages\":[{\"role\":\"system\",\"content\":\"");
            JsonValue.AppendEscaped(sb, systemPrompt ?? "");
            sb.Append("\"}");

            if (history != null)
            {
                int start = Math.Max(0, history.Count - 8);
                for (int i = start; i < history.Count; i++)
                {
                    ChatTurn turn = history[i];
                    sb.Append(",{\"role\":\"");
                    JsonValue.AppendEscaped(sb, turn.Role);
                    sb.Append("\",\"content\":\"");
                    JsonValue.AppendEscaped(sb, turn.Text ?? "");
                    sb.Append("\"}");
                }
            }

            sb.Append(",{\"role\":\"user\",\"content\":");
            if (pngBytes != null && pngBytes.Length > 0)
            {
                sb.Append("[{\"type\":\"text\",\"text\":\"");
                JsonValue.AppendEscaped(sb, string.IsNullOrWhiteSpace(userText) ? I18n.T("请帮我看看这张图里是什么，用大白话说明重点或怎么操作。", "Explain this image and the next steps in plain English.") : userText);
                sb.Append("\"},{\"type\":\"image_url\",\"image_url\":{\"url\":\"data:image/png;base64,");
                sb.Append(Convert.ToBase64String(pngBytes));
                sb.Append("\"}}]");
            }
            else
            {
                sb.Append('"');
                JsonValue.AppendEscaped(sb, userText ?? "");
                sb.Append('"');
            }
            sb.Append("}]}");
            return sb.ToString();
        }

        public static string ExtractJsonStringField(string json, string fieldName)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(fieldName)) return null;
            string needle = "\"" + fieldName + "\"";
            int len = json.Length;
            int pos = 0;
            while (pos < len)
            {
                int idx = json.IndexOf(needle, pos, StringComparison.Ordinal);
                if (idx < 0) return null;
                int colon = idx + needle.Length;
                while (colon < len && char.IsWhiteSpace(json[colon])) colon++;
                if (colon >= len || json[colon] != ':') { pos = idx + needle.Length; continue; }
                int v = colon + 1;
                while (v < len && char.IsWhiteSpace(json[v])) v++;
                if (v >= len) return null;
                if (json[v] != '"') { pos = v + 1; continue; }
                return JsonValue.ParseStringAt(json, ref v);
            }
            return null;
        }

        internal static string FormatHttpError(int code, string serverMessage)
        {
            string msg = serverMessage ?? "";
            if (msg.Length > 0)
            {
                if (msg.IndexOf("image", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("vision", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("multimodal", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return I18n.T("当前选的模型不支持看截图，请到「偏好设置 → 大模型」里换成带“看图”的模型（如通义千问、豆包或硅基流动）。", "This model cannot read screenshots. Choose a vision model in Settings.");
                }
                if (msg.IndexOf("balance", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("quota", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("credit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("insufficient", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("billing", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("arrearage", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    msg.IndexOf("余额", StringComparison.Ordinal) >= 0)
                {
                    return I18n.T("账号余额不足或额度已用完，请到对应的模型平台充值后再试。", "Insufficient credit or quota. Check your provider account.");
                }
                if ((msg.IndexOf("model", StringComparison.OrdinalIgnoreCase) >= 0 &&
                     (msg.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0 ||
                      msg.IndexOf("does not exist", StringComparison.OrdinalIgnoreCase) >= 0 ||
                      msg.IndexOf("not exist", StringComparison.OrdinalIgnoreCase) >= 0 ||
                      msg.IndexOf("invalid", StringComparison.OrdinalIgnoreCase) >= 0 ||
                      msg.IndexOf("unknown", StringComparison.OrdinalIgnoreCase) >= 0)) ||
                    msg.IndexOf("模型不存在", StringComparison.Ordinal) >= 0)
                {
                    return I18n.T("找不到当前填写的模型名称，请到「偏好设置 → 大模型」里核对模型名，或重新选一下预设平台。", "Model not found. Check its name or choose another preset in Settings.");
                }
            }

            if (code == 401)
                return I18n.T("密钥不对或已过期，请到「偏好设置 → 大模型」里重新核对并粘贴密钥。", "Key invalid or expired. Check your API key in Settings.");
            if (code == 402)
                return I18n.T("账号余额不足，请到对应的模型平台充值后再试。", "Insufficient credit. Check your provider account.");
            if (code == 403)
                return I18n.T("当前账号没有使用这个模型的权限，或当前网络地区暂不支持访问，请检查平台权限或换一个平台。", "Model unavailable for this account or region. Check access or switch providers.");
            if (code == 404)
                return I18n.T("找不到对应的模型名称或服务地址，请到「偏好设置 → 大模型」里检查填写有没有输错。", "Model or endpoint not found. Check Settings.");
            if (code == 408)
                return I18n.T("对方回复超时了，可能是网络偏慢，请稍后再试一次。", "Request timed out. Try again shortly.");
            if (code == 413)
                return I18n.T("发送的文字或图片太大了，试着精简一下内容或换张小点的图再发。", "Message too large. Shorten the text or use a smaller image.");
            if (code == 429)
                return I18n.T("提问太频繁或平台当前额度吃紧，请稍微歇几秒再试。", "Request limit reached. Wait a few seconds and try again.");
            if (code >= 500 && code <= 599)
                return I18n.T("模型平台这会儿有点忙或正在维护，请稍后再试，也可以先切换其他平台。", "Service busy. Try again later or switch providers.");
            if (code == 400 || code == 422)
                return I18n.T("模型平台没能接受这次请求，请到「偏好设置 → 大模型」里检查模型名称和服务地址是否匹配。", "Request rejected. Check that the model and endpoint match.");

            return I18n.T("模型平台暂时无法正常回复，请到「偏好设置 → 大模型」里检查设置，或稍后再试。", "Model unavailable. Check Settings or retry later.");
        }

        static string FormatGeneralError(Exception ex, string prefix)
        {
            if (ex is UriFormatException)
                return I18n.T("填写的服务地址格式不对，请到「偏好设置 → 大模型」里检查是不是以 http:// 或 https:// 开头。", "Invalid endpoint. Use an address starting with http:// or https://.");
            return prefix + I18n.T("，请检查网络和「偏好设置 → 大模型」里的设置后再试。", ". Check your connection and model settings.");
        }

        static string ReadWebError(WebException wex)
        {
            try
            {
                using (WebResponse errResp = wex.Response)
                {
                    if (errResp != null)
                    {
                        HttpWebResponse hr = errResp as HttpWebResponse;
                        int code = hr != null ? (int)hr.StatusCode : 0;
                        string serverMsg = "";
                        using (Stream s = errResp.GetResponseStream())
                        {
                            if (s != null)
                            {
                                using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                                {
                                    string rawBody = sr.ReadToEnd();
                                    serverMsg = ExtractJsonStringField(rawBody, "message") ?? "";
                                }
                            }
                        }
                        return FormatHttpError(code, serverMsg);
                    }
                }
            }
            catch { }

            switch (wex.Status)
            {
                case WebExceptionStatus.Timeout:
                    return I18n.T("连接超时了，网络可能不太稳，请稍后再试一次。", "Connection timed out. Try again shortly.");
                case WebExceptionStatus.NameResolutionFailure:
                case WebExceptionStatus.ProxyNameResolutionFailure:
                    return I18n.T("找不到这个模型平台的网络地址，请检查电脑是否联网，或到「偏好设置 → 大模型」核对服务地址。", "Cannot find the provider. Check your connection and endpoint.");
                case WebExceptionStatus.ConnectFailure:
                    return I18n.T("暂时连不上模型服务；如果用的是本机离线模型，请先确认它已经启动。", "Service unavailable. If you use a local model, check that it is running.");
                case WebExceptionStatus.TrustFailure:
                case WebExceptionStatus.SecureChannelFailure:
                    return I18n.T("安全连接没有建立成功，可能是网络代理或系统时间有偏差，检查网络后再试。", "Secure connection failed. Check your connection, proxy and system clock.");
                case WebExceptionStatus.RequestCanceled:
                    return I18n.T("已取消本次请求。", "Request canceled.");
                default:
                    return I18n.T("暂时连不上模型平台，请检查网络是否畅通，或到「偏好设置 → 大模型」里核对服务地址。", "Connection failed. Check your network and endpoint.");
            }
        }
    }
}
