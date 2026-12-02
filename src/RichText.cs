using System;
using System.Text;

namespace BabelFish
{
    /// <summary>
    /// Splits TMP rich text into tags and translatable runs so markup like &lt;color=#fff&gt; survives
    /// translation, and leaves anything inside &lt;noparse&gt; untouched.
    /// </summary>
    internal static class RichText
    {
        internal static string Translate(string input, Func<string, string> translateRun)
        {
            if (string.IsNullOrEmpty(input)) return input;

            StringBuilder sb = new StringBuilder(input.Length + 16);
            int i = 0;
            int runStart = 0;
            bool noParse = false;

            while (i < input.Length)
            {
                if (input[i] != '<')
                {
                    i++;
                    continue;
                }
                int end = TagEnd(input, i);
                if (end < 0)
                {
                    i++;
                    continue;
                }
                string inner = input.Substring(i + 1, end - i - 1);
                if (!IsTag(inner))
                {
                    i++;
                    continue;
                }

                string run = input.Substring(runStart, i - runStart);
                sb.Append(run.Length == 0 || noParse ? run : translateRun(run));

                string lower = inner.ToLowerInvariant();
                if (lower == "noparse") noParse = true;
                else if (lower == "/noparse") noParse = false;

                sb.Append('<').Append(inner).Append('>');
                i = end + 1;
                runStart = i;
            }

            string tail = input.Substring(runStart);
            sb.Append(tail.Length == 0 || noParse ? tail : translateRun(tail));
            return sb.ToString();
        }

        private static int TagEnd(string text, int open)
        {
            int limit = Math.Min(text.Length, open + 200);
            for (int i = open + 1; i < limit; i++)
            {
                char c = text[i];
                if (c == '>') return i;
                if (c == '<') return -1;
            }
            return -1;
        }

        private static bool IsTag(string inner)
        {
            if (inner.Length == 0 || inner.Length > 128) return false;
            char first = inner[0];
            if (first != '/' && !char.IsLetter(first)) return false;
            for (int i = 0; i < inner.Length; i++)
            {
                char c = inner[i];
                if (c < 32 || c > 126) return false;
            }
            return true;
        }
    }
}
