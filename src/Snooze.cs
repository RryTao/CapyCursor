using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;

namespace CapyCursor
{
    internal sealed partial class ReminderEngine
    {
        // 只有用户点选的「稍后」持久化，临时口令和聊天产生的提醒仍随程序退出。
        static string SnoozePath { get { return Path.Combine(PrivateNotes.Root, "later.dat"); } }
        bool snoozeReadFailed;
        internal ReminderItem Snooze(DateTime due, string text, string bot, InboxNote note)
        {
            if (snoozeReadFailed || due <= DateTime.Now || string.IsNullOrWhiteSpace(text)) return null;
            if (string.IsNullOrEmpty(bot) && ResolveOwnerBotId != null) bot = ResolveOwnerBotId();
            string label = text.Trim().Replace('\r', ' ').Replace('\n', ' ');
            if (label.Length > 48) label = label.Substring(0, char.IsHighSurrogate(label[46]) ? 46 : 47) + "…";
            return AddAt(due, label, new ReminderItem {
                Label = label, FireAt = due, Persistent = true, Owner = bot ?? "",
                Details = note == null ? text : "", NoteId = note == null ? "" : note.Id,
                NoteDay = note == null ? DateTime.MinValue : note.Created.Date
            });
        }
        void RestoreSnoozes()
        {
            try
            {
                if (!File.Exists(SnoozePath)) return;
                List<ReminderItem> saved = new List<ReminderItem>();
                foreach (JsonValue v in PrivateNotes.ReadArray(SnoozePath).ArrVal)
                {
                    Guid id;
                    long ticks;
                    string label = v.GetString("text");
                    if (!Guid.TryParseExact(v.GetString("id"), "N", out id) || string.IsNullOrWhiteSpace(label) ||
                        !long.TryParse(v.GetString("time"), NumberStyles.None, CultureInfo.InvariantCulture, out ticks))
                        throw new InvalidDataException();
                    long day;
                    long.TryParse(v.GetString("day"), NumberStyles.None, CultureInfo.InvariantCulture, out day);
                    saved.Add(new ReminderItem { Id = id.ToString("N"), Label = label,
                        NoteId = v.GetString("note"), Owner = v.GetString("owner"), Details = v.GetString("details", label),
                        NoteDay = new DateTime(day, DateTimeKind.Local),
                        FireAt = new DateTime(ticks, DateTimeKind.Local), Persistent = true });
                }
                saved.Sort((a,b) => a.FireAt.CompareTo(b.FireAt));
                active.AddRange(saved);
                RescheduleTimer();
            }
            catch { snoozeReadFailed = true; }
        }

        bool SaveSnoozes(string except, ReminderItem extra, bool empty)
        {
            if (snoozeReadFailed) return false;
            try
            {
                JsonValue items = JsonValue.Array();
                if (!empty)
                {
                    foreach (ReminderItem r in active)
                        if (r.Persistent && r.Id != except) items.Add(SnoozeRecord(r));
                    if (extra != null) items.Add(SnoozeRecord(extra));
                }
                PrivateNotes.SaveArray(SnoozePath, items);
                return true;
            }
            catch
            {
                if (TodoSaveFailed != null) TodoSaveFailed(I18n.T("提醒更改未保存，请检查本机存储", "Could not save reminder changes. Check storage."));
                return false;
            }
        }

        static JsonValue SnoozeRecord(ReminderItem item)
        {
            return JsonValue.Object().Set("id", item.Id).Set("text", item.Label)
                .Set("time", item.FireAt.Ticks.ToString(CultureInfo.InvariantCulture))
                .Set("details", item.Details).Set("owner", item.Owner).Set("note", item.NoteId)
                .Set("day", item.NoteDay.Ticks.ToString(CultureInfo.InvariantCulture));
        }
    }
}
