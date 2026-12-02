using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json.Linq;

namespace BabelFish
{
    /// <summary>
    /// The same public Google endpoint the "Mod Menu Fixes and Translation" mod uses:
    /// https://translate.googleapis.com/translate_a/t?client=dict-chrome-ex&amp;sl=auto&amp;tl=..&amp;q=..&amp;q=..
    /// Answers [["translation","src"],["translation","src"],...].
    /// </summary>
    internal static class GoogleClient
    {
        internal const string Endpoint = "https://translate.googleapis.com/translate_a/t";

        internal static string Language(string locale)
        {
            string code = (locale ?? "en").Trim().ToLowerInvariant().Replace('_', '-');
            switch (code)
            {
                case "pt-br":
                case "ptbr":
                    return "pt";
                case "zh-cn":
                case "zh-hans":
                case "zh":
                    return "zh-CN";
                case "zh-tw":
                case "zh-hant":
                    return "zh-TW";
            }
            int dash = code.IndexOf('-');
            if (dash > 0) code = code.Substring(0, dash);
            return code.Length == 0 ? "en" : code;
        }

        internal static string Url(string language, IEnumerable<string> texts)
        {
            StringBuilder sb = new StringBuilder(Endpoint.Length + 64);
            sb.Append(Endpoint).Append("?client=dict-chrome-ex&sl=auto&tl=").Append(Uri.EscapeDataString(language ?? "en"));
            foreach (string text in texts)
            {
                sb.Append("&q=").Append(Uri.EscapeDataString(text ?? string.Empty));
            }
            return sb.ToString();
        }

        internal static string[] Parse(string json, int count)
        {
            if (count <= 0) throw new FormatException("empty translation batch");
            JToken root = JToken.Parse(json);
            JArray array = root as JArray;
            if (array == null || array.Count != count)
            {
                throw new FormatException("unexpected translation response shape");
            }
            string[] result = new string[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = Extract(array[i]);
                if (string.IsNullOrWhiteSpace(result[i]))
                {
                    throw new FormatException("translation response item " + i + " is empty");
                }
            }
            return result;
        }

        private static string Extract(JToken token)
        {
            JValue value = token as JValue;
            if (value != null)
            {
                return value.Type == JTokenType.String ? ((string)value).Trim() : null;
            }
            JArray array = token as JArray;
            if (array != null && array.Count > 0)
            {
                return Extract(array[0]);
            }
            return null;
        }
    }
}
