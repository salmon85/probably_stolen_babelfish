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
            Check("Target(el) == Greek", ScriptDetect.Target("el") == Script.Greek);
            Check("Target(th) == Thai", ScriptDetect.Target("th") == Script.Thai);
            Check("Target(hi) == Devanagari", ScriptDetect.Target("hi") == Script.Devanagari);
            Check("Target(ar) == Arabic", ScriptDetect.Target("ar") == Script.Arabic);
            Check("Target(he) == Hebrew", ScriptDetect.Target("he") == Script.Hebrew);
            Check("Target(ka) == Georgian", ScriptDetect.Target("ka") == Script.Georgian);
            Check("Target(my) == Myanmar", ScriptDetect.Target("my") == Script.Myanmar);
            Check("Target(km) == Khmer", ScriptDetect.Target("km") == Script.Khmer);
            Check("Target(si) == Sinhala", ScriptDetect.Target("si") == Script.Sinhala);
            Check("Target(ta) == Tamil", ScriptDetect.Target("ta") == Script.Tamil);
            Check("Target(hy) == Armenian", ScriptDetect.Target("hy") == Script.Armenian);
            Check("Target(am) == Ethiopic", ScriptDetect.Target("am") == Script.Ethiopic);
            Check("Target(es-419) == Latin", ScriptDetect.Target("es-419") == Script.Latin);

            Check("english is not foreign", !ScriptDetect.MightBeForeign("Item Details", Script.Latin));
            Check("chinese is foreign", ScriptDetect.MightBeForeign("模组堆叠升级", Script.Latin));
            Check("mixed name is foreign", ScriptDetect.MightBeForeign("模组堆叠升级 Module Stack Upgrade", Script.Latin));
            Check("numbers are not foreign", !ScriptDetect.MightBeForeign("Lv.3 - 1200g", Script.Latin));
            Check("english is foreign for Han", ScriptDetect.MightBeForeign("Item Details", Script.Han));
            Check("chinese is not foreign for Han", !ScriptDetect.MightBeForeign("物品详情", Script.Han));

            // every script the mod recognises: text already in the target script must not be re-sent
            Check("greek is not foreign for Greek", !ScriptDetect.MightBeForeign("Αναβάθμιση στοίβας", Script.Greek));
            Check("greek is foreign for Latin", ScriptDetect.MightBeForeign("Αναβάθμιση στοίβας", Script.Latin));
            Check("thai is not foreign for Thai", !ScriptDetect.MightBeForeign("การอัพเกรดสแต็ก", Script.Thai));
            Check("thai is foreign for Latin", ScriptDetect.MightBeForeign("การอัพเกรดสแต็ก", Script.Latin));
            Check("devanagari is not foreign for Devanagari", !ScriptDetect.MightBeForeign("मॉड्यूल स्टैक", Script.Devanagari));
            Check("bengali is not foreign for Bengali", !ScriptDetect.MightBeForeign("মডিউল স্ট্যাক", Script.Bengali));
            Check("tamil is not foreign for Tamil", !ScriptDetect.MightBeForeign("தொகுதி அடுக்கு", Script.Tamil));
            Check("arabic is not foreign for Arabic", !ScriptDetect.MightBeForeign("ترقية حزمة", Script.Arabic));
            Check("hebrew is not foreign for Hebrew", !ScriptDetect.MightBeForeign("שדרוג ערימה", Script.Hebrew));
            Check("armenian is not foreign for Armenian", !ScriptDetect.MightBeForeign("մոդուլի կույտ", Script.Armenian));
            Check("georgian is not foreign for Georgian", !ScriptDetect.MightBeForeign("მოდულის განახლება", Script.Georgian));
            Check("khmer is not foreign for Khmer", !ScriptDetect.MightBeForeign("ការធ្វើឱ្យប្រសើរ", Script.Khmer));
            Check("ethiopic is not foreign for Ethiopic", !ScriptDetect.MightBeForeign("ሞጁል ማሻሻያ", Script.Ethiopic));
            Check("thai+digits is not foreign for Thai", !ScriptDetect.MightBeForeign("15 บาท", Script.Thai));
            Check("english is foreign for Thai", ScriptDetect.MightBeForeign("Module stack upgrade", Script.Thai));
            Check("NeedsTranslation(thai, Thai) false", !ScriptDetect.NeedsTranslation("การอัพเกรดสแต็ก", Script.Thai));
            Check("NeedsTranslation(thai, Latin) true", ScriptDetect.NeedsTranslation("การอัพเกรดสแต็ก", Script.Latin));
            Check("NeedsTranslation(english, Thai) true", ScriptDetect.NeedsTranslation("Module stack upgrade", Script.Thai));
            Check("NeedsTranslation(greek, Greek) false", !ScriptDetect.NeedsTranslation("Αναβάθμιση", Script.Greek));
            Check("NeedsTranslation(greek, Cyrillic) true", ScriptDetect.NeedsTranslation("Αναβάθμιση", Script.Cyrillic));

            Check("key-like: mod id", ScriptDetect.IsKeyLike("readable_mod_menu"));
            Check("key-like: dotted key", ScriptDetect.IsKeyLike("local.moduleforge"));
            Check("key-like: version", ScriptDetect.IsKeyLike("v1.0.5"));
            Check("not key-like: prose", !ScriptDetect.IsKeyLike("Module Stack Upgrade"));
            Check("not key-like: bare word", !ScriptDetect.IsKeyLike("OK"));
            Check("not key-like: cjk", !ScriptDetect.IsKeyLike("模组"));
            Check("not key-like: sentence with a name", !ScriptDetect.IsKeyLike("Traded with 黛西."));

            // ---- paths and URLs are copied, not translated ----
            Check("windows path", ScriptDetect.LooksLikePath(@"C:\Users\steamuser\design.json"));
            Check("windows path with forward slashes", ScriptDetect.LooksLikePath("S:/steamapps/workshop/content/4348910"));
            Check("UNC path", ScriptDetect.LooksLikePath(@"\\nas\share\export.txt"));
            Check("unix path", ScriptDetect.LooksLikePath("/home/salmon/Documents/notes.md"));
            Check("bare file name", ScriptDetect.LooksLikePath("design.json"));
            Check("bare image name", ScriptDetect.LooksLikePath("preview.png"));
            Check("url", ScriptDetect.LooksLikePath("https://translate.googleapis.com/translate_a/t"));
            Check("path with trailing zero-width space", ScriptDetect.LooksLikePath("export\\design.json\u200b"));
            Check("prose with slash is not a path", !ScriptDetect.LooksLikePath("空间站经济 / Station Economy"));
            Check("measurement is not a path", !ScriptDetect.LooksLikePath("Lv.3 - 1200g"));
            Check("name with a dot is not a path", !ScriptDetect.LooksLikePath("Mr. Smith"));
            Check("slash with spaces is not a path", !ScriptDetect.LooksLikePath("/ 描述"));
            Check("short ratio is not a path", !ScriptDetect.LooksLikePath("a/b"));
            Check("decimal is not a path", !ScriptDetect.LooksLikePath("3.5 秒"));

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

            // ---- TMP SetText(string, float…) format tokens ----
            Func<string, string> map = s => s.Replace("个模块", "modules").Replace("金币", "gold");

            string token = FormatTokens.Translate("{0} 个模块", map);
            Check("format token kept verbatim", token == "{0} modules", token);

            string twoTokens = FormatTokens.Translate("{0}/{1}", map);
            Check("two format tokens kept", twoTokens == "{0}/{1}", twoTokens);

            string precision = FormatTokens.Translate("{0.00} 金币", map);
            Check("precision token kept", precision == "{0.00} gold", precision);

            string unclosed = FormatTokens.Translate("{0 个模块", map);
            Check("unclosed brace is not a token",
                unclosed == "\uFF5B0 modules", unclosed);

            string bracesInTranslation = FormatTokens.Translate("剩余 {0}", s => "x{y}");
            Check("brace from the translator is escaped",
                bracesInTranslation == "x\uFF5By\uFF5D{0}", bracesInTranslation);

            string unchangedRun = FormatTokens.Translate("a{b 个模块", s => s);
            Check("untouched run keeps its brace", unchangedRun == "a{b 个模块", unchangedRun);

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
