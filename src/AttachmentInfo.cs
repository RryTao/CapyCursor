using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;

namespace CapyCursor
{
    internal enum AttachmentKind { Other, Folder, Sheet, Image, Document, Archive, Invalid }

    // 预览只读名称、大小和类型，绘制时不访问磁盘。发送时再次检查，防止选完后文件被移走。
    internal sealed class AttachmentInfo
    {
        internal string Name;
        internal AttachmentKind Kind;
        string detailZh, detailEn;
        internal string Detail
        {
            get { return IsFolder && !Invalid ? I18n.T("仅顶层清单", "Top level only") : I18n.T(detailZh, detailEn); }
        }
        internal string Group
        {
            get
            {
                switch (Kind)
                {
                    case AttachmentKind.Sheet: return I18n.T("表格", "Sheet");
                    case AttachmentKind.Image: return I18n.T("图片", "Image");
                    case AttachmentKind.Document: return I18n.T("文档", "Document");
                    case AttachmentKind.Folder: return I18n.T("文件夹", "Folder");
                    case AttachmentKind.Archive: return I18n.T("压缩包", "Archive");
                    case AttachmentKind.Invalid: return I18n.T("待检查", "Check file");
                    default: return I18n.T("其他", "Other");
                }
            }
        }
        internal bool IsFolder, Invalid;
        internal long Bytes;
        internal const string OrganizePromptZh = "请按用途整理附件，列出每份资料的文件名、关键内容和建议归类。对只有目录名或无法读取的项单独标明，不推测内容。只输出清单，不改动文件。";
        internal const string OrganizePromptEn = "Group the attachments by purpose. List file names, key points and suggested categories. Flag folders and unreadable files. Do not guess or modify any files.";
        internal static string OrganizePrompt { get { return I18n.English ? OrganizePromptEn : OrganizePromptZh; } }

        internal static AttachmentInfo Inspect(string path)
        {
            AttachmentInfo info = new AttachmentInfo { Name = I18n.T("未知文件", "Unknown file") };
            try
            {
                string title = Path.GetFileName(path.TrimEnd('\\', '/'));
                info.Name = string.IsNullOrEmpty(title) ? I18n.T("所选目录", "Folder") : title;
                if (Directory.Exists(path))
                {
                    info.IsFolder = true;
                        info.Kind = AttachmentKind.Folder;
                    return info;
                }
                FileInfo file = new FileInfo(path);
                if (!file.Exists) return info.Reject("已失效", "Missing");
                info.Bytes = file.Length;
                if (info.Bytes == 0) return info.Reject("空文件", "Empty file");
                if (info.Bytes > HiveEngineHost.MaxDropFileBytes) return info.Reject("超过 20 MB", "Over 20 MB");
                info.detailZh = info.detailEn = HiveEngineHost.FormatByteSize(info.Bytes);
                switch (file.Extension.ToLowerInvariant())
                {
                    case ".xls": case ".xlsx": case ".csv": case ".tsv": case ".ods": info.Kind = AttachmentKind.Sheet; break;
                    case ".jpg": case ".jpeg": case ".png": case ".gif": case ".webp": case ".bmp": info.Kind = AttachmentKind.Image; break;
                    case ".doc": case ".docx": case ".pdf": case ".md": case ".markdown": case ".txt":
                    case ".odt": case ".rtf": case ".ppt": case ".pptx": info.Kind = AttachmentKind.Document; break;
                    case ".zip": case ".rar": case ".7z": case ".gz": info.Kind = AttachmentKind.Archive; break;
                }
            }
            catch { return info.Reject("无法读取", "Unreadable"); }
            return info;
        }

        AttachmentInfo Reject(string zh, string en)
        {
            Invalid = true;
            Kind = AttachmentKind.Invalid;
            detailZh = zh;
            detailEn = en;
            return this;
        }

        internal static AttachmentInfo[] InspectAll(string[] paths)
        {
            return Array.ConvertAll(paths, Inspect);
        }

        internal static string FirstProblem(AttachmentInfo[] items)
        {
            foreach (AttachmentInfo item in items)
                if (item.Invalid) return I18n.T("「", "“") + item.Name + I18n.T("」", "” · ") + item.Detail + I18n.T("，请移除或重新选择", ". Remove or reselect it.");
            return "";
        }

        internal static string LocalList(string[] paths, Size picture)
        {
            SortedDictionary<string, List<string>> groups = new SortedDictionary<string, List<string>>(StringComparer.CurrentCulture);
            int count = 0;
            long bytes = 0;
            if (!picture.IsEmpty)
            {
                groups.Add(I18n.T("图片", "Image"), new List<string> { I18n.T("粘贴的图片    ", "Pasted image    ") + picture.Width + " × " + picture.Height });
                count++;
            }
            foreach (string path in paths)
            {
                AttachmentInfo item = Inspect(path);
                string line = item.Name + "    " + item.Detail;
                if (item.IsFolder)
                {
                    try { line = HiveEngineHost.BuildSafeFolderListingNote(path, 40); }
                    catch { item.Reject("无法读取目录", "Cannot read folder"); line = item.Name + "    " + item.Detail; }
                }
                if (!item.Invalid) { count++; bytes += item.Bytes; }
                List<string> entries;
                if (!groups.TryGetValue(item.Group, out entries)) groups[item.Group] = entries = new List<string>();
                entries.Add(line);
            }
            int rejected = paths.Length + (picture.IsEmpty ? 0 : 1) - count;
            StringBuilder result = new StringBuilder();
            result.Append(I18n.T("可用 ", "Ready · ")).Append(count).Append(I18n.T(" 项", count == 1 ? " item" : " items"));
            if (bytes > 0) result.Append(I18n.T("   ·   文件合计 ", "   ·   Total ")).Append(HiveEngineHost.FormatByteSize(bytes));
            if (rejected > 0) result.Append("   ·   ").Append(rejected).Append(I18n.T(" 项待检查", " to check"));
            foreach (KeyValuePair<string, List<string>> group in groups)
            {
                result.AppendLine().AppendLine().Append(I18n.T("【", "[")).Append(group.Key).Append(I18n.T("】  ", "]  ")).Append(group.Value.Count).Append(I18n.T(" 项", group.Value.Count == 1 ? " item" : " items"));
                group.Value.Sort(StringComparer.CurrentCultureIgnoreCase);
                foreach (string line in group.Value) result.AppendLine().Append("  •  ").Append(line);
            }
            return result.ToString();
        }
    }
}
