using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Organizer;

namespace NzbDrone.Core.Parser
{
    public static class IsoLanguages
    {
        private static readonly HashSet<IsoLanguage> All = new HashSet<IsoLanguage>
                                                           {
                                                               new IsoLanguage("en", "", "eng", "English", Language.English),
                                                               new IsoLanguage("fr", "fr", "fra", "French", Language.French),
                                                               new IsoLanguage("es", "", "spa", "Spanish", Language.Spanish),
                                                               new IsoLanguage("de", "de", "deu", "German", Language.German),
                                                               new IsoLanguage("it", "", "ita", "Italian", Language.Italian),
                                                               new IsoLanguage("da", "", "dan", "Danish", Language.Danish),
                                                               new IsoLanguage("nl", "", "nld", "Dutch", Language.Dutch),
                                                               new IsoLanguage("ja", "", "jpn", "Japanese", Language.Japanese),
                                                               new IsoLanguage("is", "", "isl", "Icelandic", Language.Icelandic),
                                                               new IsoLanguage("zh", "cn", "zho", "Chinese", Language.Chinese),
                                                               new IsoLanguage("ru", "", "rus", "Russian", Language.Russian),
                                                               new IsoLanguage("pl", "", "pol", "Polish", Language.Polish),
                                                               new IsoLanguage("vi", "", "vie", "Vietnamese", Language.Vietnamese),
                                                               new IsoLanguage("sv", "", "swe", "Swedish", Language.Swedish),
                                                               new IsoLanguage("no", "", "nor", "Norwegian", Language.Norwegian),
                                                               new IsoLanguage("nb", "", "nob", "Norwegian Bokmal", Language.Norwegian),
                                                               new IsoLanguage("nn", "", "nno", "Norwegian Nynorsk", Language.Norwegian),
                                                               new IsoLanguage("fi", "", "fin", "Finnish", Language.Finnish),
                                                               new IsoLanguage("tr", "", "tur", "Turkish", Language.Turkish),
                                                               new IsoLanguage("pt", "pt", "por", "Portuguese", Language.Portuguese),
                                                               new IsoLanguage("el", "", "ell", "Greek", Language.Greek),
                                                               new IsoLanguage("ko", "", "kor", "Korean", Language.Korean),
                                                               new IsoLanguage("hu", "", "hun", "Hungarian", Language.Hungarian),
                                                               new IsoLanguage("he", "", "heb", "Hebrew", Language.Hebrew),
                                                               new IsoLanguage("cs", "", "ces", "Czech", Language.Czech),
                                                               new IsoLanguage("hi", "", "hin", "Hindi", Language.Hindi),
                                                               new IsoLanguage("th", "", "tha", "Thai", Language.Thai),
                                                               new IsoLanguage("bg", "", "bul", "Bulgarian", Language.Bulgarian),
                                                               new IsoLanguage("ro", "", "ron", "Romanian", Language.Romanian),
                                                               new IsoLanguage("pt", "br", "", "Portuguese (Brazil)", Language.PortugueseBR),
                                                               new IsoLanguage("ar", "", "ara", "Arabic", Language.Arabic),
                                                               new IsoLanguage("uk", "", "ukr", "Ukrainian", Language.Ukrainian),
                                                               new IsoLanguage("fa", "", "fas", "Persian", Language.Persian),
                                                               new IsoLanguage("bn", "", "ben", "Bengali", Language.Bengali),
                                                               new IsoLanguage("lt", "", "lit", "Lithuanian", Language.Lithuanian),
                                                               new IsoLanguage("sk", "", "slk", "Slovak", Language.Slovak),
                                                               new IsoLanguage("lv", "", "lav", "Latvian", Language.Latvian),
                                                               new IsoLanguage("es", "mx", "spa", "Spanish (Latino)", Language.SpanishLatino),
                                                               new IsoLanguage("ca", "", "cat", "Catalan", Language.Catalan),
                                                               new IsoLanguage("hr", "", "hrv", "Croatian", Language.Croatian),
                                                               new IsoLanguage("sr", "", "srp", "Serbian", Language.Serbian),
                                                               new IsoLanguage("bs", "", "bos", "Bosnian", Language.Bosnian),
                                                               new IsoLanguage("et", "", "est", "Estonian", Language.Estonian),
                                                               new IsoLanguage("ta", "", "tam", "Tamil", Language.Tamil),
                                                               new IsoLanguage("id", "", "ind", "Indonesian", Language.Indonesian),
                                                               new IsoLanguage("te", "", "tel", "Telugu", Language.Telugu),
                                                               new IsoLanguage("mk", "", "mkd", "Macedonian", Language.Macedonian),
                                                               new IsoLanguage("sl", "", "slv", "Slovenian", Language.Slovenian),
                                                               new IsoLanguage("ml", "", "mal", "Malayalam", Language.Malayalam),
                                                               new IsoLanguage("kn", "", "kan", "Kannada", Language.Kannada),
                                                               new IsoLanguage("sq", "", "sqi", "Albanian", Language.Albanian),
                                                               new IsoLanguage("af", "", "afr", "Afrikaans", Language.Afrikaans),
                                                               new IsoLanguage("mr", "", "mar", "Marathi", Language.Marathi),
                                                               new IsoLanguage("tl", "", "tgl", "Tagalog", Language.Tagalog),
                                                               new IsoLanguage("ur", "", "urd", "Urdu", Language.Urdu),
                                                               new IsoLanguage("rm", "", "roh", "Romansh", Language.Romansh),
                                                               new IsoLanguage("mn", "", "mon", "Mongolian", Language.Mongolian),
                                                               new IsoLanguage("ka", "", "kat", "Georgian", Language.Georgian),
                                                               new IsoLanguage("ga", "", "gle", "Irish", Language.Irish)
                                                           };

        // Keep the existing short code for the default language. Add a region only
        // when a different language in the catalog would otherwise use the same code.
        private static readonly IReadOnlyDictionary<Language, string> RegionalSubtitleCodes = All
            .GroupBy(language => language.TwoLetterCode)
            .SelectMany(group => group.Skip(1).Where(language => language.Language != group.First().Language &&
                                                               !string.IsNullOrEmpty(language.CountryCode)))
            .ToDictionary(language => language.Language,
                          language => $"{language.TwoLetterCode}-{language.CountryCode.ToUpperInvariant()}");

        private static readonly HashSet<string> SubtitleCultures = CultureInfo.GetCultures(CultureTypes.SpecificCultures)
            .Select(culture => culture.Name)
            .Concat(RegionalSubtitleCodes.Values)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, Language> AlternateIsoCodeMappings = new(StringComparer.OrdinalIgnoreCase)
        {
            { "cn", Language.Chinese },
            { "mo", Language.Romanian },
        };

        public static string GetSubtitleCode(Language language)
        {
            if (language == null)
            {
                return null;
            }

            return RegionalSubtitleCodes.TryGetValue(language, out var code) ? code : Get(language)?.TwoLetterCode;
        }

        public static IsoLanguage Find(string isoCode)
        {
            var isoArray = isoCode.Split('-');
            var langCode = CultureInfo.InvariantCulture.TextInfo.ToLower(isoArray[0]);

            if (AlternateIsoCodeMappings.TryGetValue(isoCode, out var alternateLanguage))
            {
                return Get(alternateLanguage);
            }
            else if (langCode.Length == 2)
            {
                // Lookup ISO639-1 code
                var isoLanguages = All.Where(l => l.TwoLetterCode == langCode).ToList();

                if (isoArray.Length > 1)
                {
                    isoLanguages = isoLanguages.Any(l => string.Equals(l.CountryCode, isoArray[1], StringComparison.OrdinalIgnoreCase)) ?
                        isoLanguages.Where(l => string.Equals(l.CountryCode, isoArray[1], StringComparison.OrdinalIgnoreCase)).ToList() :
                        isoLanguages.Where(l => string.IsNullOrEmpty(l.CountryCode)).ToList();
                }

                return isoLanguages.FirstOrDefault();
            }
            else if (langCode.Length == 3)
            {
                // Lookup ISO639-2T code
                if (FileNameBuilder.Iso639BTMap.TryGetValue(langCode, out var mapped))
                {
                    langCode = mapped;
                }

                return All.FirstOrDefault(l => l.ThreeLetterCode == langCode);
            }

            return null;
        }

        public static IsoLanguage Get(Language language)
        {
            return All.FirstOrDefault(l => l.Language == language);
        }

        public static IsoLanguage FindByName(string name)
        {
            return All.FirstOrDefault(l => l.EnglishName.Equals(name.Trim(), StringComparison.InvariantCultureIgnoreCase));
        }

        // Resolve an explicit locale separately from the default code used to write a language.
        internal static IsoLanguage FindRegionalSubtitleLanguage(string code)
        {
            var canonicalCode = GetCanonicalRegionalSubtitleCode(code);
            return canonicalCode == null ? null : Find(canonicalCode) ?? Find(canonicalCode[..2]);
        }

        internal static string GetCanonicalRegionalSubtitleCode(string code)
        {
            if (SubtitleCultures.TryGetValue(code, out var canonicalCode))
            {
                return canonicalCode;
            }

            if (code.Length is not (5 or 6) || code[2] != '-')
            {
                return null;
            }

            // Minimal ICU installations can have region data without the corresponding culture.
            var regionCode = code[3..];
            try
            {
                var region = new RegionInfo(regionCode);
                if (string.Equals(regionCode, region.TwoLetterISORegionName, StringComparison.OrdinalIgnoreCase))
                {
                    return $"{CultureInfo.InvariantCulture.TextInfo.ToLower(code[..2])}-{region.TwoLetterISORegionName}";
                }
            }
            catch (ArgumentException)
            {
                // An unrecognized region is not a regional subtitle suffix.
            }

            return null;
        }
    }
}
