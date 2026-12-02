namespace BabelFish
{
    internal sealed class TranslationEntry
    {
        public string Language;

        public string Source;

        public string Text;

        /// <summary>Unix seconds when this entry was last shown; informational.</summary>
        public long Seen;

        /// <summary>Monotonic use counter; oldest counter value is evicted first.</summary>
        public long Seq;
    }
}
