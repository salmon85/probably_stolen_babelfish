using System.Collections.Generic;

namespace BabelFish
{
    internal sealed class TranslationBatch
    {
        internal string Language;

        internal readonly List<string> Sources = new List<string>(8);
    }
}
