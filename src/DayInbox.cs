using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace CapyCursor
{
    // 只在用户收集、查看或对应任务实际运行时读取。文件名中不含用户文字或助手名。
    internal static class PrivateNotes
    {
        internal static readonly string Root = Path.Combine(AppStorage.LocalRoot, "CapyCursor", "inbox");
        internal static void Save(string path, byte[] raw)
        {
            byte[] data = ProtectedData.Protect(raw, null, DataProtectionScope.CurrentUser);
            AtomicFile.WriteAllBytesAtomic(path, data, false);
        }
        internal static byte[] Load(string path)
        {
            if (new FileInfo(path).Length > 24 * 1024 * 1024) throw new InvalidDataException();
            return ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
        }
        internal static JsonValue ReadArray(string path)
        {
            if (!File.Exists(path)) return JsonValue.Array();
            JsonValue value = JsonValue.Parse(Encoding.UTF8.GetString(Load(path)));
            if (value == null || value.ArrVal == null) throw new InvalidDataException();
            return value;
        }
        internal static void SaveArray(string path, JsonValue array)
        {
            byte[] raw = Encoding.UTF8.GetBytes(array.ToJson());
            if (raw.Length > 16 * 1024 * 1024) throw new InvalidDataException();
            Save(path, raw);
        }
    }

    internal sealed class InboxNote
    {
        public string Id, Owner, Text, Kind, ImageKey;
        public bool Include;
        public DateTime Created;
    }

    internal static partial class DayInbox
    {
        static readonly object gate = new object();
        internal const int Limit = 16000;
        internal static string Index(DateTime day)
        {
            return Path.Combine(PrivateNotes.Root, day.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".notes");
        }

        static List<InboxNote> Load(DateTime day)
        {
            List<InboxNote> notes = new List<InboxNote>();
            foreach (JsonValue v in PrivateNotes.ReadArray(Index(day)).ArrVal)
            {
                Guid id;
                long ticks;
                if (!Guid.TryParseExact(v.GetString("id"), "N", out id) ||
                    !long.TryParse(v.GetString("at"), NumberStyles.None, CultureInfo.InvariantCulture, out ticks) ||
                    new DateTime(ticks).Date != day.Date) throw new InvalidDataException();
                notes.Add(new InboxNote { Id = id.ToString("N"), Owner = v.GetString("owner"), Text = v.GetString("text"),
                    Kind = v.GetString("kind"), ImageKey = v.GetString("image"), Include = v.GetBool("include", false), Created = new DateTime(ticks, DateTimeKind.Local) });
            }
            return notes;
        }

        static void Save(DateTime day, List<InboxNote> notes)
        {
            JsonValue array = JsonValue.Array();
            foreach (InboxNote n in notes)
                array.Add(JsonValue.Object().Set("id", n.Id).Set("owner", n.Owner).Set("text", n.Text).Set("kind", n.Kind)
                    .Set("include", n.Include).Set("image", n.ImageKey).Set("at", n.Created.Ticks.ToString(CultureInfo.InvariantCulture)));
            PrivateNotes.SaveArray(Index(day), array);
        }

        internal static List<InboxNote> List(string bot, DateTime day)
        {
            lock (gate) return Load(day).FindAll(n => n.Owner == (bot ?? ""));
        }

        internal static bool Add(string bot, string text, bool include)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0 || text.Length > Limit) throw new ArgumentException();
            string owner = bot ?? "";
            DateTime now = DateTime.Now;
            lock (gate)
            {
                List<InboxNote> items = Load(now);
                InboxNote existing = items.Find(n => n.Owner == owner && n.Text == text && n.Kind != "image");
                if (existing != null)
                {
                    if (!include || existing.Include) return false;
                    existing.Include = true;
                }
                else
                {
                    items.Insert(0, new InboxNote { Id = Guid.NewGuid().ToString("N"), Owner = owner, Text = text,
                        Include = include, Created = now, Kind = TextKind(text) });
                }
                Save(now, items);
                return true;
            }
        }
    }

    internal static class QuickNote
    {
        internal static string Schedule(ReminderEngine reminders, string text, DateTime due, string owner = "", InboxNote note = null)
        {
            if (string.IsNullOrWhiteSpace(text)) return I18n.T("请先写下要提醒的内容", "Enter a reminder first.");
            if (text.Length > DayInbox.Limit) return I18n.T("稍后提醒最多保留 16000 字，可在预览里精简", "Shorten the reminder to 16,000 characters.");
            if (due <= DateTime.Now) return I18n.T("该时间已过，请重新选择", "Time has passed. Choose a new time.");
            if (reminders == null || reminders.Snooze(due, text, owner, note) == null) return I18n.T("提醒未保存，请检查本机存储", "Reminder not saved. Check storage.");
            return I18n.T("将在", "Reminder · ") + ReminderEngine.DescribeTime(due) + I18n.T("提醒你", ". ");
        }

        internal static DateTime Due(DateTime now, int option)
        {
            if (option == 0) return now.AddMinutes(10);
            if (option == 2) return now.Date.AddDays(1).AddHours(9);
            DateTime off = now.Date.AddHours(17.5);
            return now < off ? off : off.AddDays(1);
        }

        internal static List<TactileMenuItem> Later(Action<DateTime> select)
        {
            DateTime now = DateTime.Now;
            DateTime off = Due(now, 1), morning = Due(now, 2);
            return new List<TactileMenuItem> {
                TactileMenuItem.Action(I18n.T("10 分钟后", "In 10 minutes"), delegate { select(Due(DateTime.Now, 0)); }),
                TactileMenuItem.Action(off.Date == now.Date ? I18n.T("下班前", "Before work ends") : I18n.T("明天下班前", "Tomorrow evening"), delegate { select(off); }, rightHint: "17:30"),
                TactileMenuItem.Action(I18n.T("明天上午", "Tomorrow morning"), delegate { select(morning); }, rightHint: "09:00")
            };
        }
    }
}
