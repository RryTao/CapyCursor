using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;

namespace CapyCursor
{
    internal static partial class DayInbox
    {
        static string ImagePath(InboxNote note)
        {
            Guid id;
            if (note.Kind != "image" || !Guid.TryParseExact(note.Id, "N", out id)) throw new InvalidDataException();
            return Path.Combine(PrivateNotes.Root, id.ToString("N") + ".picture");
        }

        internal static bool AddPicture(string bot, byte[] png)
        {
            InboxNote item;
            return AddPicture(bot, png, out item);
        }

        internal static bool AddPicture(string bot, byte[] png, out InboxNote stored)
        {
            if (png == null || png.Length < 24 || png.Length > 20 * 1024 * 1024 ||
                png[0] != 137 || png[1] != 80 || png[2] != 78 || png[3] != 71)
                throw new InvalidDataException(I18n.T("图片格式不支持或超过 20 MB", "Unsupported image or over 20 MB."));
            string digest;
            using (SHA256 sha = SHA256.Create()) digest = Convert.ToBase64String(sha.ComputeHash(png));
            InboxNote item = new InboxNote { Id = Guid.NewGuid().ToString("N"), Owner = bot ?? "", Text = "",
                Created = DateTime.Now, Kind = "image", ImageKey = digest };
            lock (gate)
            {
                List<InboxNote> notes = Load(item.Created);
                stored = notes.Find(n => n.Owner == item.Owner && n.ImageKey == digest && File.Exists(ImagePath(n)));
                if (stored != null) return false;
                stored = item;
                string path = ImagePath(item);
                PrivateNotes.Save(path, png);
                try
                {
                    notes.Insert(0, item);
                    Save(item.Created, notes);
                }
                catch { try { File.Delete(path); } catch { } throw; }
                return true;
            }
        }

        internal static byte[] Picture(InboxNote note)
        {
            lock (gate)
            {
                Check(Load(note.Created), note);
                return PrivateNotes.Load(ImagePath(note));
            }
        }

        internal static List<DateTime> Dates()
        {
            var dates = new List<DateTime> { DateTime.Today };
            if (Directory.Exists(PrivateNotes.Root))
                foreach (string file in Directory.EnumerateFiles(PrivateNotes.Root, "*.notes"))
                {
                    DateTime date;
                    if (DateTime.TryParseExact(Path.GetFileNameWithoutExtension(file), "yyyyMMdd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out date) && date != DateTime.Today) dates.Add(date);
                }
            dates.Sort((a,b) => b.CompareTo(a));
            return dates;
        }

        static InboxNote Check(List<InboxNote> notes, InboxNote before)
        {
            InboxNote item = notes.Find(n => n.Owner == before.Owner && n.Id == before.Id && n.Created == before.Created);
            if (item == null || item.Kind != before.Kind || item.Include != before.Include || item.Text != before.Text)
                throw new InvalidOperationException(I18n.T("记录已经变化，请刷新后重试", "Note changed. Refresh to check."));
            return item;
        }

        internal static void Change(InboxNote before, string text, bool include)
        {
            text = (text ?? "").Trim();
            if (text.Length > Limit) throw new InvalidOperationException(I18n.T("请将这条记录精简到 16000 字以内", "Shorten this note to 16,000 characters."));
            if (text.Length == 0 && (before.Kind != "image" || include))
                throw new InvalidOperationException(I18n.T("请先添加要使用的文字", "Add some text first."));
            lock (gate)
            {
                List<InboxNote> notes = Load(before.Created);
                InboxNote item = Check(notes, before);
                item.Text = text;
                item.Include = include;
                if (item.Kind != "image") item.Kind = TextKind(text);
                Save(before.Created, notes);
            }
        }

        internal static void Remove(InboxNote before)
        {
            lock (gate)
            {
                List<InboxNote> notes = Load(before.Created);
                InboxNote item = Check(notes, before);
                int position = notes.IndexOf(item);
                notes.Remove(item);
                Save(before.Created, notes);
                if (item.Kind == "image")
                {
                    try { File.Delete(ImagePath(item)); }
                    catch
                    {
                        notes.Insert(position, item);
                        Save(before.Created, notes);
                        throw;
                    }
                }
            }
        }

        static string TextKind(string text)
        {
            Uri uri;
            return Uri.TryCreate(text, UriKind.Absolute, out uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
                text.IndexOfAny(new[] { '\r', '\n', ' ' }) < 0 ? "link" : "text";
        }
    }
}
