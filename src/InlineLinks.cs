using System;

namespace CapyCursor
{
    // 每段文字用一个读取器，从左到右调用。普通的编号、数组括号不应扩大链接范围。
    internal struct InlineLinks
    {
        int opening, separator, closing;

        public bool TryRead(string text, int start, out int middle, out int end)
        {
            middle = end = -1;
            if (start < opening) return false;
            if (start >= separator)
            {
                separator = text.IndexOf("](", start + 1, StringComparison.Ordinal);
                if (separator < 0) { opening = text.Length; return false; }

                // 从 ]( 往回配对，允许标题里含 [版本号]，只扫描到本次候选的起点。
                opening = separator;
                int nested = 0;
                for (int k = separator - 1; k >= start; k--)
                {
                    if (text[k] == ']') nested++;
                    else if (text[k] == '[')
                    {
                        if (nested == 0) { opening = k; break; }
                        nested--;
                    }
                }
            }
            if (opening != start) return false;
            if (closing < separator + 2) closing = text.IndexOf(')', separator + 2);
            if (closing < 0) { opening = text.Length; return false; }
            middle = separator;
            end = closing;
            return end > middle + 2;
        }
    }
}
