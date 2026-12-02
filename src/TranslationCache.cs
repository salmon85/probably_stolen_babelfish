using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace BabelFish
{
    /// <summary>
    /// In-memory translation store with a pending queue, per-item failure counting and JSON persistence.
    /// Entries are keyed by (target language, source text), so text that changes in a mod update is simply a
    /// new key: the old entry is never served again and ages out of the store, while unchanged strings are
    /// never sent to Google a second time.
    /// </summary>
    internal sealed class TranslationCache
    {
        internal const int MaxEntries = 8192;
        private const int EvictTo = 6144;
        private const int MaxSourceLength = 2000;
        private const int MaxUrlLength = 6000;
        private const int MaxBatch = 8;

        private readonly Dictionary<string, TranslationEntry> entries =
            new Dictionary<string, TranslationEntry>(StringComparer.Ordinal);

        private readonly LinkedList<string> pending = new LinkedList<string>();

        private readonly HashSet<string> queued = new HashSet<string>(StringComparer.Ordinal);

        private readonly Dictionary<string, int> failures = new Dictionary<string, int>(StringComparer.Ordinal);

        internal string Language = "en";

        private long sequence;

        internal int Count => entries.Count;

        internal int PendingCount => queued.Count;

        private static string Key(string language, string source)
        {
            return language + "\n" + source;
        }

        internal void SetLanguage(string language)
        {
            if (Language == language) return;
            Language = language;
            ClearPending();
        }

        internal void ClearPending()
        {
            pending.Clear();
            queued.Clear();
            failures.Clear();
        }

        internal string Get(string language, string source)
        {
            if (string.IsNullOrEmpty(source)) return null;
            TranslationEntry entry;
            if (entries.TryGetValue(Key(language, source), out entry))
            {
                entry.Seen = Now();
                entry.Seq = NextSeq();
                return entry.Text;
            }
            return null;
        }

        private long NextSeq()
        {
            return ++sequence;
        }

        internal void Enqueue(string language, string source)
        {
            if (string.IsNullOrEmpty(source) || source.Length > MaxSourceLength) return;
            string key = Key(language, source);
            int count;
            if (failures.TryGetValue(key, out count) && count >= 3) return;
            if (queued.Add(source))
            {
                pending.AddLast(source);
            }
        }

        internal TranslationBatch Take()
        {
            if (pending.Count == 0) return null;

            TranslationBatch batch = new TranslationBatch { Language = Language };
            while (pending.Count > 0 && batch.Sources.Count < MaxBatch)
            {
                string next = pending.First.Value;
                bool tooLong = GoogleClient.Url(Language, batch.Sources.Concat(new[] { next })).Length > MaxUrlLength;
                pending.RemoveFirst();
                if (tooLong)
                {
                    if (batch.Sources.Count == 0)
                    {
                        queued.Remove(next);
                        CountFailure(Key(Language, next));
                    }
                    else
                    {
                        pending.AddFirst(next);
                    }
                    break;
                }
                batch.Sources.Add(next);
            }
            if (batch.Sources.Count == 0) return null;
            return batch;
        }

        internal void Complete(TranslationBatch batch, string[] translations)
        {
            if (batch == null || translations == null) return;
            if (translations.Length != batch.Sources.Count)
            {
                throw new FormatException("incomplete translation batch");
            }
            if (entries.Count >= MaxEntries) Evict();
            long now = Now();
            for (int i = 0; i < translations.Length; i++)
            {
                string source = batch.Sources[i];
                string text = translations[i];
                if (string.IsNullOrWhiteSpace(text)) continue;
                string key = Key(batch.Language, source);
                entries[key] = new TranslationEntry
                {
                    Language = batch.Language,
                    Source = source,
                    Text = text,
                    Seen = now,
                    Seq = NextSeq()
                };
                queued.Remove(source);
                failures.Remove(key);
            }
        }

        internal void Failed(TranslationBatch batch)
        {
            if (batch == null) return;
            foreach (string source in batch.Sources)
            {
                queued.Remove(source);
                CountFailure(Key(batch.Language, source));
            }
        }

        private void CountFailure(string key)
        {
            int count;
            failures.TryGetValue(key, out count);
            failures[key] = count + 1;
        }

        private void Evict()
        {
            List<TranslationEntry> ordered = entries.Values.ToList();
            ordered.Sort((a, b) => a.Seq.CompareTo(b.Seq));
            int drop = entries.Count - EvictTo;
            for (int i = 0; i < drop && i < ordered.Count; i++)
            {
                entries.Remove(Key(ordered[i].Language, ordered[i].Source));
            }
        }

        internal string Save()
        {
            return JsonConvert.SerializeObject(entries.Values.ToArray());
        }

        internal void Load(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            if (json.Length > 16 * 1024 * 1024)
            {
                throw new FormatException("translation cache is too large");
            }
            TranslationEntry[] loaded = JsonConvert.DeserializeObject<TranslationEntry[]>(json);
            if (loaded == null) return;
            foreach (TranslationEntry entry in loaded)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.Language) || string.IsNullOrEmpty(entry.Source)) continue;
                if (entry.Source.Length > MaxSourceLength || string.IsNullOrWhiteSpace(entry.Text)) continue;
                entries[Key(entry.Language, entry.Source)] = entry;
                if (entry.Seq > sequence) sequence = entry.Seq;
            }
            if (entries.Count > MaxEntries) Evict();
        }

        private static long Now()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
}
