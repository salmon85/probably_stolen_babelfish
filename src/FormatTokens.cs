using System;
using System.Text;

namespace BabelFish
{
    /// <summary>
    /// TMP_Text.SetText(string, float…) does its own token substitution while it copies the format
    /// string into its backing array — every `{0}` … `{8}`, with optional `.00` precision — so the
    /// tokens have to come back byte-identical from the translator, and a brace that the translator
    /// produced must never reach that scanner looking like a token. Rich text markup is untouched
    /// here; callers run this per rich-text run.
    /// </summary>
    internal static class FormatTokens
    {
        internal static string Translate(string input, Func<string, string> translateRun)
        {
            if (string.IsNullOrEmpty(input)) return input;
            if (input.IndexOf('{') < 0)
            {
                string whole = translateRun(input);
                return whole == input ? whole : EscapeBraces(whole);
            }

            StringBuilder sb = new StringBuilder(input.Length + 16);
            int i = 0;
            int runStart = 0;

            while (i < input.Length)
            {
                if (input[i] != '{')
                {
                    i++;
                    continue;
                }
                int end = TokenEnd(input, i);
                if (end < 0)
                {
                    i++;
                    continue;
                }

                AppendRun(sb, input.Substring(runStart, i - runStart), translateRun);
                sb.Append(input, i, end - i + 1);
                i = end + 1;
                runStart = i;
            }

            AppendRun(sb, input.Substring(runStart), translateRun);
            return sb.ToString();
        }

        private static void AppendRun(StringBuilder sb, string run, Func<string, string> translateRun)
        {
            if (run.Length == 0) return;
            string translated = translateRun(run);
            // Only text the translator actually changed is brace-escaped; a brace that came from the
            // source string is left exactly as the caller wrote it.
            sb.Append(translated == run ? translated : EscapeBraces(translated));
        }

        /// <summary>A brace coming from the translator is made fullwidth so TMP's formatter ignores it.</summary>
        internal static string EscapeBraces(string text)
        {
            if (text == null) return null;
            if (text.IndexOf('{') < 0 && text.IndexOf('}') < 0) return text;
            return text.Replace('{', '\uFF5B').Replace('}', '\uFF5D');
        }

        /// <summary>Index of the closing brace of a `{n}` / `{n.00}` token that starts at open, or -1.</summary>
        private static int TokenEnd(string text, int open)
        {
            int limit = Math.Min(text.Length, open + 18);
            int i = open + 1;
            if (i >= limit || text[i] < '0' || text[i] > '9') return -1;
            i++;
            while (i < limit && text[i] >= '0' && text[i] <= '9') i++;
            if (i < limit && text[i] == '.')
            {
                i++;
                while (i < limit && text[i] >= '0' && text[i] <= '9') i++;
            }
            return i < limit && text[i] == '}' ? i : -1;
        }
    }
}
