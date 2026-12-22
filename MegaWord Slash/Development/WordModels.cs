using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MegaWord_Slash.Development
{
    public class WordEntry
    {
        [JsonPropertyName("word")]
        public string Word { get; set; }

        [JsonPropertyName("translations")]
        public List<Translation> Translations { get; set; }
    }

    public class Translation
    {
        [JsonPropertyName("translation")]
        public string TranslationText { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }
    }
}