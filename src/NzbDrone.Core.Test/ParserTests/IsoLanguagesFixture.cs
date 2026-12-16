using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class IsoLanguagesFixture : CoreTest
    {
        private static readonly string[] CatalogSubtitleLanguages = Language.All
            .Where(language => IsoLanguages.Get(language) != null)
            .Select(language => language.Name)
            .ToArray();

        [TestCase("Portuguese", "pt")]
        [TestCase("Portuguese (Brazil)", "pt-BR")]
        [TestCase("Spanish", "es")]
        [TestCase("Spanish (Latino)", "es-MX")]
        [TestCase("French", "fr")]
        [TestCase("German", "de")]
        [TestCase("Chinese", "zh")]
        [TestCase("Norwegian", "no")]
        public void should_format_subtitle_code_using_region_only_to_distinguish_catalog_variants(string languageName, string code)
        {
            IsoLanguages.GetSubtitleCode((Language)languageName).Should().Be(code);
        }

        [TestCase("pt-BR", "Portuguese (Brazil)")]
        [TestCase("ES-mx", "Spanish (Latino)")]
        [TestCase("pt-PT", "Portuguese")]
        [TestCase("fr-FR", "French")]
        [TestCase("de-DE", "German")]
        [TestCase("zh-CN", "Chinese")]
        [TestCase("en-GB", "English")]
        [TestCase("es-ES", "Spanish")]
        [TestCase("th-TH", "Thai")]
        [TestCase("sv-SE", "Swedish")]
        [TestCase("it-IT", "Italian")]
        [TestCase("ja-JP", "Japanese")]
        public void should_resolve_regional_iso_codes(string code, string languageName)
        {
            IsoLanguages.FindRegionalSubtitleLanguage(code)?.Language.Should().Be((Language)languageName);
        }

        [TestCaseSource(nameof(CatalogSubtitleLanguages))]
        public void should_round_trip_catalog_language_through_subtitle_filename(string languageName)
        {
            var language = (Language)languageName;
            var code = IsoLanguages.GetSubtitleCode(language);

            IsoLanguages.Find(code)?.Language.Should().Be(language);
            LanguageParser.ParseSubtitleLanguage($"Episode.{code}.srt").Should().Be(language);
            LanguageParser.ParseSubtitleLanguage($"Episode.{code.ToUpperInvariant()}.forced.ass").Should().Be(language);
        }

        [TestCase("en")]
        [TestCase("eng")]
        [TestCase("en-US")]
        [TestCase("en-GB")]
        public void should_return_iso_language_for_English(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.English);
        }

        [TestCase("enus")]
        [TestCase("enusa")]
        [TestCase("wo")]
        [TestCase("fr-CA")]
        public void unknown_or_invalid_code_should_return_null(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Should().Be(null);
        }

        [TestCase("pt")]
        [TestCase("por")]
        [TestCase("pt-PT")]
        public void should_return_portuguese(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.Portuguese);
        }

        [TestCase("de-AU")]
        public void should_not_return_portuguese(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Should().Be(null);
        }

        [TestCase("te")]
        [TestCase("tel")]
        [TestCase("te-IN")]
        public void should_return_telugu(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.Telugu);
        }

        [TestCase("af")]
        [TestCase("afr")]
        [TestCase("af-ZA")]
        public void should_return_afrikaans(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.Afrikaans);
        }

        [TestCase("mr")]
        [TestCase("mar")]
        [TestCase("mr-IN")]
        public void should_return_marathi(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.Marathi);
        }

        [TestCase("tl")]
        [TestCase("tgl")]
        [TestCase("tl-PH")]
        public void should_return_tagalog(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.Tagalog);
        }

        [TestCase("ur")]
        [TestCase("urd")]
        [TestCase("ur-PK")]
        public void should_return_urdu(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.Urdu);
        }

        [TestCase("rm")]
        [TestCase("roh")]
        [TestCase("rm-CH")]
        public void should_return_romansh(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.Romansh);
        }

        [TestCase("mn")]
        [TestCase("mon")]
        [TestCase("khk")]
        [TestCase("mvf")]
        [TestCase("mn-Cyrl")]
        public void should_return_mongolian(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.Mongolian);
        }

        [TestCase("bn")]
        [TestCase("ben")]
        [TestCase("bn-BD")]
        [TestCase("bn-IN")]
        public void should_return_bengali(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.Bengali);
        }

        [TestCase("ka")]
        [TestCase("geo")]
        [TestCase("kat")]
        [TestCase("ka-GE")]
        public void should_return_georgian(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.Georgian);
        }

        [TestCase("ga")]
        [TestCase("gle")]
        [TestCase("ga-IE")]
        public void should_return_irish(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.Irish);
        }

        [TestCase("ro")]
        [TestCase("rum")]
        [TestCase("ro-RO")]
        [TestCase("mo")]
        [TestCase("mol")]
        public void should_return_romanian(string isoCode)
        {
            var result = IsoLanguages.Find(isoCode);
            result.Language.Should().Be(Language.Romanian);
        }
    }
}
