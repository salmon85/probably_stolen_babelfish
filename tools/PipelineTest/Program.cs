using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using BabelFish;

namespace BabelFishTests
{
    internal static class Program
    {
        private static int failures;

        private static void Check(string name, bool condition, string detail = null)
        {
            if (condition)
            {
                Console.WriteLine("ok   " + name);
            }
            else
            {
                failures++;
                Console.WriteLine("FAIL " + name + (detail == null ? "" : "  -> " + detail));
            }
        }

        private static int Main()
        {
            // ---- script detection ----
            Check("Target(en) == Latin", ScriptDetect.Target("en") == Script.Latin);
            Check("Target(zh-CN) == Han", ScriptDetect.Target("zh-CN") == Script.Han);
            Check("Target(ja_JP) == Japanese", ScriptDetect.Target("ja_JP") == Script.Japanese);
            Check("Target(ru) == Cyrillic", ScriptDetect.Target("ru") == Script.Cyrillic);

            Check("english is not foreign", !ScriptDetect.MightBeForeign("Item Details", Script.Latin));
            Check("chinese is foreign", ScriptDetect.MightBeForeign("模组堆叠升级", Script.Latin));
            Check("mixed name is foreign", ScriptDetect.MightBeForeign("模组堆叠升级 Module Stack Upgrade", Script.Latin));
            Check("numbers are not foreign", !ScriptDetect.MightBeForeign("Lv.3 - 1200g", Script.Latin));
            Check("english is foreign for Han", ScriptDetect.MightBeForeign("Item Details", Script.Han));
            Check("chinese is not foreign for Han", !ScriptDetect.MightBeForeign("物品详情", Script.Han));

            Check("NeedsTranslation(模组)", ScriptDetect.NeedsTranslation("模组", Script.Latin));
            Check("NeedsTranslation(ab) false", !ScriptDetect.NeedsTranslation("ab", Script.Latin));
            Check("NeedsTranslation(single han) false", !ScriptDetect.NeedsTranslation("金", Script.Latin));
            Check("NeedsTranslation(1234%) false", !ScriptDetect.NeedsTranslation("1234%", Script.Latin));

            // ---- rich text splitter ----
            Func<string, string> fake = s => "[" + s + "]";
            Check("plain run translated",
                RichText.Translate("abc", fake) == "[abc]",
                RichText.Translate("abc", fake));

            string tagged = RichText.Translate("<color=#E8BA69>模组</color>", fake);
            Check("tags preserved around translated run",
                tagged == "<color=#E8BA69>[模组]</color>", tagged);

            string noparse = RichText.Translate("<noparse>模组</noparse>", fake);
            Check("noparse content untouched",
                noparse == "<noparse>模组</noparse>", noparse);

            string notATag = RichText.Translate("a < b > c", fake);
            Check("stray angle brackets treated as text",
                notATag == "[a < b > c]", notATag);

            string mixed = RichText.Translate("Steam: <b>模组</b> / 描述", fake);
            Check("multiple runs and tags",
                mixed == "[Steam: ]<b>[模组]</b>[ / 描述]", mixed);

            // ---- long run chunking ----
            string longText = string.Concat(Enumerable.Repeat("这是一个很长的中文描述。", 200));
            List<string> pieces = TextChunks.Split(longText, 900);
            Check("chunks respect the limit", pieces.All(p => p.Length <= 900), string.Join(",", pieces.Select(p => p.Length)));
            Check("chunks rejoin to the original", string.Concat(pieces) == longText);

            // ---- cache behaviour ----
            TranslationCache cache = new TranslationCache { Language = "en" };
            Check("miss before fill", cache.Get("en", "模组") == null);
            cache.Enqueue("en", "模组");
            TranslationBatch batch = cache.Take();
            Check("batch taken", batch != null && batch.Sources.Count == 1);
            cache.Complete(batch, new[] { "Modules" });
            Check("hit after complete", cache.Get("en", "模组") == "Modules");
            Check("other language is a separate key", cache.Get("fr", "模组") == null);

            string saved = cache.Save();
            TranslationCache reloaded = new TranslationCache();
            reloaded.Load(saved);
            Check("cache round-trips through JSON", reloaded.Get("en", "模组") == "Modules", saved);

            TranslationCache big = new TranslationCache { Language = "en" };
            for (int i = 0; i < TranslationCache.MaxEntries + 200; i++)
            {
                TranslationBatch b = new TranslationBatch { Language = "en" };
                b.Sources.Add("source " + i);
                big.Complete(b, new[] { "translated " + i });
            }
            Check("cache is bounded", big.Count <= TranslationCache.MaxEntries, big.Count.ToString());
            int last = TranslationCache.MaxEntries + 199;
            Check("newest entry survives eviction",
                big.Get("en", "source " + last) == "translated " + last,
                "count=" + big.Count);

            TranslationCache retries = new TranslationCache { Language = "en" };
            for (int i = 0; i < 4; i++)
            {
                retries.Enqueue("en", "boom");
                TranslationBatch b = retries.Take();
                if (b != null) retries.Failed(b);
            }
            retries.Enqueue("en", "boom");
            Check("failing string stops being retried after 3 attempts", retries.Take() == null);

            // ---- live call through the same code the mod uses ----
            try
            {
                string[] sources = { "模组堆叠升级", "客户需求高亮" };
                string url = GoogleClient.Url("en", sources);
                Console.WriteLine("url  " + url);
                using HttpClient http = new HttpClient();
                http.Timeout = TimeSpan.FromSeconds(20);
                http.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0");
                string json = http.GetStringAsync(url).GetAwaiter().GetResult();
                Console.WriteLine("resp " + json);
                string[] translated = GoogleClient.Parse(json, sources.Length);
                Check("live translation parsed", translated.Length == 2 && !string.IsNullOrWhiteSpace(translated[0]), string.Join(" | ", translated));
                Console.WriteLine("     -> " + string.Join(" | ", translated));
            }
            catch (Exception ex)
            {
                failures++;
                Console.WriteLine("FAIL live translation call -> " + ex.Message);
            }

            Console.WriteLine(failures == 0 ? "ALL PASSED" : failures + " FAILURE(S)");
            return failures == 0 ? 0 : 1;
        }
    }
}
