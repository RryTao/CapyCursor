using System;

namespace CapyCursor
{
    // 改键时先申请新组合。旧组合一直有效，直到新组合和设置都保存成功。
    internal sealed class HotkeyRegistration
    {
        const int Count = HotkeySet.Count;
        readonly int[] slots = new int[Count];
        readonly Func<int, HotkeyBinding, bool> register;
        readonly Action<int> release;

        internal HotkeyRegistration(Func<int, HotkeyBinding, bool> register, Action<int> release)
        {
            this.register = register;
            this.release = release;
            for (int i = 0; i < Count; i++) slots[i] = -1;
        }

        internal void Start(HotkeySet keys)
        {
            for (int i = 0; i < Count; i++)
            {
                HotkeyBinding key = keys.Bindings[i];
                slots[i] = key.IsValid && register(i, key) ? i : -1;
                keys.MarkRegistered(i, slots[i] >= 0);
            }
        }

        internal void Stop()
        {
            for (int i = 0; i < Count; i++)
            {
                if (slots[i] >= 0) release(slots[i]);
                slots[i] = -1;
            }
        }

        internal bool Active(int action) { return slots[action] >= 0; }

        internal int FindAction(int id, IntPtr message, HotkeySet keys)
        {
            if (id < 0) return -1;
            int index = Array.IndexOf(slots, id);
            return index >= 0 && keys.Bindings[index].MatchesMessage(message) ? index : -1;
        }

        internal string Apply(HotkeySet keys, HotkeyBinding[] next, int changed, Func<bool> save)
        {
            string conflict = HotkeySet.Conflict(next, changed);
            if (conflict.Length > 0) return conflict;
            int[] planned = new int[Count];
            HotkeyBinding[] old = (HotkeyBinding[])keys.Bindings.Clone();
            int free = 0;
            bool committed = false;
            for (int i = 0; i < Count; i++) planned[i] = -1;
            try
            {
                for (int i = 0; i < Count; i++)
                {
                    if (!next[i].IsValid) continue;
                    // 只改单项时，其他被外部程序占用的组合不阻塞本次操作。
                    if (i != changed && changed >= 0 && next[i].Matches(old[i]))
                    {
                        planned[i] = slots[i];
                        continue;
                    }
                    for (int j = 0; j < Count; j++)
                        if (slots[j] >= 0 && next[i].Matches(old[j])) { planned[i] = slots[j]; break; }
                    if (planned[i] >= 0) continue;
                    while (Array.IndexOf(slots, free) >= 0) free++;
                    if (!register(free, next[i]))
                        return next[i].ToDisplayString() + I18n.T(" 不可用，原快捷键已保留", " unavailable. Previous shortcut kept.");
                    planned[i] = free++;
                }
                next.CopyTo(keys.Bindings, 0);
                if (!save()) return I18n.T("未能保存，原快捷键已保留", "Could not save. Previous shortcut kept.");
                committed = true;
                for (int i = 0; i < Count; i++)
                    if (slots[i] >= 0 && Array.IndexOf(planned, slots[i]) < 0) release(slots[i]);
                planned.CopyTo(slots, 0);
                for (int i = 0; i < Count; i++) keys.MarkRegistered(i, Active(i));
                return "";
            }
            finally
            {
                if (!committed)
                {
                    old.CopyTo(keys.Bindings, 0);
                    for (int i = 0; i < Count; i++)
                        if (planned[i] >= 0 && Array.IndexOf(slots, planned[i]) < 0) release(planned[i]);
                }
            }
        }
    }
}
