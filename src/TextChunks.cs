using System.Collections.Generic;

namespace BabelFish
{
    /// <summary>Breaks an over-long run into pieces the translation URL can carry.</summary>
    internal static class TextChunks
    {
        internal static List<string> Split(string text, int limit)
        {
            List<string> pieces = new List<string>();
            if (string.IsNullOrEmpty(text))
            {
                return pieces;
            }
            if (text.Length <= limit)
            {
                pieces.Add(text);
                return pieces;
            }
            int start = 0;
            while (start < text.Length)
            {
                int take = System.Math.Min(limit, text.Length - start);
                if (start + take < text.Length)
                {
                    int cut = -1;
                    for (int i = start + take - 1; i > start + take / 2; i--)
                    {
                        char c = text[i];
                        if (c == ' ' || c == '\n' || c == '\t' || c == '\u3002' || c == '\uFF0C')
                        {
                            cut = i + 1;
                            break;
                        }
                    }
                    if (cut > start) take = cut - start;
                    if (take > 0 && char.IsHighSurrogate(text[start + take - 1])) take--;
                }
                pieces.Add(text.Substring(start, take));
                start += take;
            }
            return pieces;
        }
    }
}
