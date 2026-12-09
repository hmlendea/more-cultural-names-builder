using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using Moq;

using MoreCulturalNamesBuilder.Configuration;
using MoreCulturalNamesBuilder.DataAccess.DataObjects;
using MoreCulturalNamesBuilder.Service;
using MoreCulturalNamesBuilder.Service.ModBuilders;
using MoreCulturalNamesBuilder.Service.Models;
using MoreCulturalNamesBuilder.UnitTests.Configuration;
using MoreCulturalNamesBuilder.UnitTests.TestInfrastructure;

using NuciDAL.Repositories;

using NUnit.Framework;

namespace MoreCulturalNamesBuilder.UnitTests.Service.ModBuilders
{
    [TestFixture]
    public sealed class CK3ModBuilderTests
    {
        private Mock<ILocalisationFetcher> localisationFetcher = null!;
        private Mock<INameNormaliser> nameNormaliser = null!;
        private Mock<IFileRepository<LanguageDataObject>> languageRepository = null!;
        private Mock<IFileRepository<LocationDataObject>> locationRepository = null!;
        private TemporaryDirectory temporaryDirectory = null!;
        private CK3ModBuilder modBuilder = null!;
        private string landedTitlesFilePath = null!;

        private static string Game => "CK3";

        private static string ModId => "more-cultural-names";

        [SetUp]
        public void SetUp()
        {
            temporaryDirectory = new(nameof(CK3ModBuilderTests));
            landedTitlesFilePath = Path.Combine(temporaryDirectory.DirectoryPath, "landed_titles.txt");

            localisationFetcher = new();
            nameNormaliser = new();
            languageRepository = new();
            locationRepository = new();

            nameNormaliser
                .Setup(normaliser => normaliser.ToCK3Charset(It.IsAny<string>()))
                .Returns((string value) => value);

            LanguageDataObject romanian = ModBuilderTestDataFactory.CreateLanguage(Game, "Romanian", "romanian");
            romanian.GameIds.Add(new("CK2", "romanian"));
            LanguageDataObject english = ModBuilderTestDataFactory.CreateLanguage(Game, "English", "english");

            LocationDataObject cluj = ModBuilderTestDataFactory.CreateLocation(
                Game,
                "Cluj-Napoca",
                "c_cluj",
                "county",
                "Romanian");
            cluj.GameIds.Add(new("CK2", "c_cluj"));
            LocationDataObject oradea = ModBuilderTestDataFactory.CreateLocation(
                Game,
                "Oradea",
                "c_oradea",
                "county",
                " ");
            LocationDataObject dezmir = ModBuilderTestDataFactory.CreateLocation(
                Game,
                "Dezmir",
                "c_dezmir",
                "county",
                "English");

            ConfigureRepositories([romanian, english], [cluj, oradea, dezmir]);
            ConfigureLocalisations(new Dictionary<string, IEnumerable<Localisation>>
            {
                ["c_cluj"] =
                [
                    ModBuilderTestDataFactory.CreateLocalisation(
                        "Cluj-Napoca",
                        "c_cluj",
                        "Romanian",
                        "romanian",
                        "Cluj-Napoca",
                        "Clujean",
                        "Praise the Sun!"),
                    ModBuilderTestDataFactory.CreateLocalisation(
                        "Cluj-Napoca",
                        "c_cluj",
                        "English",
                        "english",
                        "Newport",
                        null,
                        null)
                ],
                ["c_oradea"] =
                [
                    ModBuilderTestDataFactory.CreateLocalisation(
                        "Cluj-Napoca",
                        "c_oradea",
                        "Romanian",
                        "romanian",
                        "Cluj-Napoca",
                        "Clujean",
                        "Praise the Sun!")
                ],
                ["c_dezmir"] =
                [
                    ModBuilderTestDataFactory.CreateLocalisation(
                        "Dezmir",
                        "c_dezmir",
                        "Romanian",
                        "romanian",
                        "Dezmir",
                        "Dezmirian",
                        null)
                ]
            });

            File.WriteAllText(
                landedTitlesFilePath,
                "@vassal_score = {\n" +
                "    value = 10\n" +
                "}\n" +
                "@vassal_score = {\n" +
                "    value = 20\n" +
                "}\n" +
                "scope:vassal ? = scope:target # Source comment\n" +
                "c_cluj = {\n" +
                "    name_list_romanian = original_name\n" +
                "    cultural_names = {\n" +
                "        name_list_french = old_name\n" +
                "    }\n" +
                "}\n" +
                "allow = {\n" +
                "c_oradea = {\n" +
                "}\n" +
                "c_dezmir = {\n" +
                "has_holder = yes\n" +
                "}\n" +
                "c_newport = {\n" +
                "    cultural_names = {\n" +
                "    }\n" +
                "}\n");

            modBuilder = CreateModBuilder(BuildSettings(true));
        }

        [TearDown]
        public void TearDown() => temporaryDirectory.Dispose();

        [Test]
        public void GivenVariedLocalisations_WhenBuilding_ThenAllCK3FilesContainTheExpectedContent()
        {
            modBuilder.Build();

            string outputDirectoryPath = Path.Combine(temporaryDirectory.DirectoryPath, Game);
            string mainDirectoryPath = Path.Combine(outputDirectoryPath, ModId);
            string mainDescriptorPath = Path.Combine(outputDirectoryPath, $"{ModId}.mod");
            string innerDescriptorPath = Path.Combine(mainDirectoryPath, "descriptor.mod");
            string landedTitlesOutputPath = Path.Combine(
                mainDirectoryPath,
                "common",
                "landed_titles",
                "00_landed_titles.txt");
            string defaultLocalisationsPath = Path.Combine(
                mainDirectoryPath,
                "localization",
                "english",
                $"{ModId}_titles_l_english.yml");
            string dynamicLocalisationsPath = Path.Combine(
                mainDirectoryPath,
                "localization",
                "english",
                $"{ModId}_titles_cultural_names_l_english.yml");

            string mainDescriptor = File.ReadAllText(mainDescriptorPath);
            string innerDescriptor = File.ReadAllText(innerDescriptorPath);
            string landedTitles = File.ReadAllText(landedTitlesOutputPath);
            string defaultLocalisations = File.ReadAllText(defaultLocalisationsPath);
            string dynamicLocalisations = File.ReadAllText(dynamicLocalisationsPath);

            Assert.Multiple(() =>
            {
                Assert.That(mainDescriptor, Does.Contain($"path=\"mod/{ModId}\""));
                Assert.That(innerDescriptor, Does.Not.Contain("path="));
                Assert.That(innerDescriptor, Does.Contain("supported_version=\"1.12.*\""));
                Assert.That(landedTitles, Does.Contain("cultural_names = {"));
                Assert.That(landedTitles, Does.Contain("name_list_romanian = cn_Cluj-Napoca_romanian # Cluj-Napoca # Language=Romanian # Praise the Sun!"));
                Assert.That(landedTitles, Does.Contain("name_list_romanian = original_name"));
                Assert.That(landedTitles.Split("@vassal_score = {").Length, Is.EqualTo(2));
                Assert.That(landedTitles, Does.Contain("@vassal_score = {\n    value = 20"));
                Assert.That(landedTitles, Does.Not.Contain("@vassal_score = {\n    value = 10"));
                Assert.That(landedTitles, Does.Contain("scope:vassal ? = scope:target # Source comment"));
                Assert.That(landedTitles.Split("cultural_names = {").Length, Is.EqualTo(4));
                Assert.That(landedTitles, Does.Contain("name_list_french = old_name"));
                Assert.That(defaultLocalisations, Does.StartWith("l_english:"));
                Assert.That(defaultLocalisations, Does.Contain(" c_cluj:0 \"Cluj-Napoca\" # Language=Romanian # Praise the Sun!"));
                Assert.That(defaultLocalisations, Does.Contain(" c_cluj_adj:0 \"Clujean\" # Language=Romanian # Praise the Sun!"));
                Assert.That(defaultLocalisations, Does.Not.Contain("c_oradea"));
                Assert.That(defaultLocalisations, Does.Not.Contain("c_dezmir"));
                Assert.That(dynamicLocalisations, Does.Contain(" cn_Cluj-Napoca_romanian:0 \"Cluj-Napoca\""));
                Assert.That(dynamicLocalisations, Does.Contain(" cn_Cluj-Napoca_romanian_adj:0 \"Clujean\""));
                Assert.That(dynamicLocalisations, Does.Contain(" cn_Dezmir_romanian_adj:0 \"Dezmirian\""));
                Assert.That(Directory.GetDirectories(Path.Combine(mainDirectoryPath, "localization")), Has.Length.EqualTo(9));
                Assert.That(Directory.GetFiles(Path.Combine(mainDirectoryPath, "localization"), "*.yml", SearchOption.AllDirectories), Has.Length.EqualTo(18));
                Assert.That(
                    dynamicLocalisations.Split("cn_Cluj-Napoca_romanian:0").Length,
                    Is.EqualTo(2));
            });
        }

        [Test]
        public void GivenNonVerboseLocalisationsWithoutComments_WhenBuilding_ThenNoCommentsAreGenerated()
        {
            LanguageDataObject romanian = ModBuilderTestDataFactory.CreateLanguage(Game, "Romanian", "romanian");
            LocationDataObject cluj = ModBuilderTestDataFactory.CreateLocation(
                Game,
                "Cluj-Napoca",
                "c_cluj",
                "county",
                "Romanian");
            ConfigureRepositories([romanian], [cluj]);
            ConfigureLocalisations(new Dictionary<string, IEnumerable<Localisation>>
            {
                ["c_cluj"] =
                [
                    ModBuilderTestDataFactory.CreateLocalisation(
                        "Cluj-Napoca",
                        "c_cluj",
                        "Romanian",
                        "romanian",
                        "Cluj-Napoca",
                        null,
                        null)
                ]
            });
            File.WriteAllText(landedTitlesFilePath, "c_cluj = {\n}\n");
            modBuilder = CreateModBuilder(BuildSettings(false));

            modBuilder.Build();

            string mainDirectoryPath = Path.Combine(temporaryDirectory.DirectoryPath, Game, ModId);
            string landedTitles = File.ReadAllText(Path.Combine(
                mainDirectoryPath,
                "common",
                "landed_titles",
                "00_landed_titles.txt"));
            string defaultLocalisations = File.ReadAllText(Path.Combine(
                mainDirectoryPath,
                "localization",
                "english",
                $"{ModId}_titles_l_english.yml"));

            Assert.Multiple(() =>
            {
                Assert.That(landedTitles, Does.Contain("# Cluj-Napoca"));
                Assert.That(landedTitles, Does.Not.Contain("Language="));
                Assert.That(defaultLocalisations, Does.Contain(" c_cluj:0 \"Cluj-Napoca\""));
                Assert.That(defaultLocalisations, Does.Not.Contain("#"));
                Assert.That(defaultLocalisations, Does.Not.Contain("c_cluj_adj"));
            });
        }

        [Test]
        public void GivenManyLocalisations_WhenBuilding_ThenNameNormalisationIsInvokedLinearly()
        {
            int locationCount = 20;
            int languageCount = 10;
            int normalisationCount = 0;
            object normalisationLock = new();
            List<LanguageDataObject> languages = [];
            List<LocationDataObject> locations = [];
            Dictionary<string, IEnumerable<Localisation>> localisations = [];
            StringBuilder landedTitlesBuilder = new();

            for (int languageIndex = 0; languageIndex < languageCount; languageIndex += 1)
            {
                languages.Add(ModBuilderTestDataFactory.CreateLanguage(
                    Game,
                    $"Language{languageIndex}",
                    $"language_{languageIndex}"));
            }

            for (int locationIndex = 0; locationIndex < locationCount; locationIndex += 1)
            {
                string locationGameId = $"c_location_{locationIndex}";
                List<Localisation> locationLocalisations = [];

                locations.Add(ModBuilderTestDataFactory.CreateLocation(
                    Game,
                    $"Location{locationIndex}",
                    locationGameId,
                    "county",
                    "Language0"));

                landedTitlesBuilder.Append($"{locationGameId} = {{\n");
                landedTitlesBuilder.Append("    cultural_names = {\n");

                for (int languageIndex = 0; languageIndex < languageCount; languageIndex += 1)
                {
                    locationLocalisations.Add(ModBuilderTestDataFactory.CreateLocalisation(
                        $"Location{locationIndex}",
                        locationGameId,
                        $"Language{languageIndex}",
                        $"language_{languageIndex}",
                        $"Location{locationIndex}",
                        null,
                        null));

                    landedTitlesBuilder.Append($"        name_list_language_{languageIndex} = original_name\n");
                }

                landedTitlesBuilder.Append("    }\n");
                landedTitlesBuilder.Append("}\n");

                localisations[locationGameId] = locationLocalisations;
            }

            nameNormaliser
                .Setup(normaliser => normaliser.ToCK3Charset(It.IsAny<string>()))
                .Returns((string value) =>
                {
                    lock (normalisationLock)
                    {
                        normalisationCount += 1;
                    }

                    return value;
                });

            ConfigureRepositories(languages, locations);
            ConfigureLocalisations(localisations);
            File.WriteAllText(landedTitlesFilePath, landedTitlesBuilder.ToString());
            modBuilder = CreateModBuilder(BuildSettings(false));

            modBuilder.Build();

            Assert.Multiple(() =>
            {
                Assert.That(normalisationCount, Is.GreaterThanOrEqualTo(locationCount * languageCount));
                Assert.That(normalisationCount, Is.LessThanOrEqualTo(locationCount * languageCount * 8));
            });
        }

        [Test]
        public void GivenNestedTitles_WhenBuilding_ThenNestedTitleCulturalNamesArePreserved()
        {
            LanguageDataObject romanian = ModBuilderTestDataFactory.CreateLanguage(Game, "Romanian", "romanian");
            LocationDataObject dezmir = ModBuilderTestDataFactory.CreateLocation(
                Game,
                "Dezmir",
                "c_dezmir",
                "county",
                "Romanian");
            ConfigureRepositories([romanian], [dezmir]);
            ConfigureLocalisations(new Dictionary<string, IEnumerable<Localisation>>
            {
                ["c_dezmir"] =
                [
                    ModBuilderTestDataFactory.CreateLocalisation(
                        "Dezmir",
                        "c_dezmir",
                        "Romanian",
                        "romanian",
                        "Dezmir",
                        null,
                        null)
                ]
            });
            File.WriteAllText(
                landedTitlesFilePath,
                "e_test = {\n" +
                "    d_test = {\n" +
                "        c_test = {\n" +
                "            b_test = {\n" +
                "                name_list_english = cn_barony\n" +
                "                cultural_names = {\n" +
                "                    name_list_romanian = cn_barony_romanian\n" +
                "                }\n" +
                "            }\n" +
                "        }\n" +
                "    }\n" +
                "}\n");
            modBuilder = CreateModBuilder(BuildSettings(false));

            modBuilder.Build();

            string landedTitles = File.ReadAllText(Path.Combine(
                temporaryDirectory.DirectoryPath,
                Game,
                ModId,
                "common",
                "landed_titles",
                "00_landed_titles.txt"));

            Assert.Multiple(() =>
            {
                Assert.That(landedTitles, Does.Contain("name_list_english = cn_barony"));
                Assert.That(
                    landedTitles.IndexOf("name_list_romanian = cn_barony_romanian", StringComparison.Ordinal),
                    Is.GreaterThan(landedTitles.IndexOf("b_test = {", StringComparison.Ordinal)));
            });
        }

        [Test]
        public void GivenNestedTitles_WhenBuilding_ThenOuterTitleKeepsOnlyItsOwnDirectCulturalNames()
        {
            LanguageDataObject romanian = ModBuilderTestDataFactory.CreateLanguage(Game, "Romanian", "romanian");
            LocationDataObject dezmir = ModBuilderTestDataFactory.CreateLocation(
                Game,
                "Dezmir",
                "c_dezmir",
                "county",
                "Romanian");
            ConfigureRepositories([romanian], [dezmir]);
            ConfigureLocalisations(new Dictionary<string, IEnumerable<Localisation>>
            {
                ["c_dezmir"] =
                [
                    ModBuilderTestDataFactory.CreateLocalisation(
                        "Dezmir",
                        "c_dezmir",
                        "Romanian",
                        "romanian",
                        "Dezmir",
                        null,
                        null)
                ]
            });
            File.WriteAllText(
                landedTitlesFilePath,
                "e_test = {\n" +
                "    cultural_names = {\n" +
                "        name_list_english = cn_outer\n" +
                "    }\n" +
                "    d_test = {\n" +
                "        cultural_names = {\n" +
                "            name_list_romanian = cn_inner\n" +
                "        }\n" +
                "    }\n" +
                "}\n");
            modBuilder = CreateModBuilder(BuildSettings(false));

            modBuilder.Build();

            string landedTitles = File.ReadAllText(Path.Combine(
                temporaryDirectory.DirectoryPath,
                Game,
                ModId,
                "common",
                "landed_titles",
                "00_landed_titles.txt"));

            int outerBlockStartIndex = landedTitles.IndexOf("e_test = {", StringComparison.Ordinal);
            int nestedBlockStartIndex = landedTitles.IndexOf("d_test = {", StringComparison.Ordinal);
            int outerNameIndex = landedTitles.IndexOf("name_list_english = cn_outer", StringComparison.Ordinal);
            int innerNameIndex = landedTitles.IndexOf("name_list_romanian = cn_inner", StringComparison.Ordinal);

            Assert.Multiple(() =>
            {
                Assert.That(nestedBlockStartIndex, Is.GreaterThan(outerBlockStartIndex));
                Assert.That(outerNameIndex, Is.GreaterThan(outerBlockStartIndex));
                Assert.That(outerNameIndex, Is.LessThan(nestedBlockStartIndex));
                Assert.That(innerNameIndex, Is.GreaterThan(nestedBlockStartIndex));
            });
        }

        [TestCase("h_test")]
        [TestCase("e_test")]
        [TestCase("k_test")]
        [TestCase("d_test")]
        [TestCase("c_test")]
        [TestCase("b_test")]
        public void GivenLandedTitlePrefixes_WhenBuilding_ThenCulturalNamesAreInjected(string titleId)
        {
            LanguageDataObject romanian = ModBuilderTestDataFactory.CreateLanguage(Game, "Romanian", "romanian");
            LocationDataObject cluj = ModBuilderTestDataFactory.CreateLocation(
                Game,
                "Cluj-Napoca",
                titleId,
                "county",
                "Romanian");
            ConfigureRepositories([romanian], [cluj]);
            ConfigureLocalisations(new Dictionary<string, IEnumerable<Localisation>>
            {
                [titleId] =
                [
                    ModBuilderTestDataFactory.CreateLocalisation(
                        "Cluj-Napoca",
                        titleId,
                        "Romanian",
                        "romanian",
                        "Cluj-Napoca",
                        null,
                        null)
                ]
            });
            File.WriteAllText(landedTitlesFilePath, $"{titleId} = {{\n}}\n");
            modBuilder = CreateModBuilder(BuildSettings(false));

            modBuilder.Build();

            string landedTitles = File.ReadAllText(Path.Combine(
                temporaryDirectory.DirectoryPath,
                Game,
                ModId,
                "common",
                "landed_titles",
                "00_landed_titles.txt"));

            Assert.Multiple(() =>
            {
                Assert.That(landedTitles, Does.Contain("cultural_names = {"));
                Assert.That(
                    landedTitles,
                    Does.Contain("name_list_romanian = cn_Cluj-Napoca_romanian # Cluj-Napoca"));
            });
        }

        [TestCase("h_test")]
        [TestCase("e_test")]
        public void GivenTitlesWithRepeatedCulturalNameBlocks_WhenBuilding_ThenBlocksAreMergedForEveryTier(string titleId)
        {
            LanguageDataObject romanian = ModBuilderTestDataFactory.CreateLanguage(Game, "Romanian", "romanian");
            LocationDataObject dezmir = ModBuilderTestDataFactory.CreateLocation(
                Game,
                "Dezmir",
                "c_dezmir",
                "county",
                "Romanian");
            ConfigureRepositories([romanian], [dezmir]);
            ConfigureLocalisations(new Dictionary<string, IEnumerable<Localisation>>
            {
                ["c_dezmir"] =
                [
                    ModBuilderTestDataFactory.CreateLocalisation(
                        "Dezmir",
                        "c_dezmir",
                        "Romanian",
                        "romanian",
                        "Dezmir",
                        null,
                        null)
                ]
            });
            File.WriteAllText(
                landedTitlesFilePath,
                $"{titleId} = {{\n" +
                "    cultural_names = {\n" +
                "        name_list_english = cn_first\n" +
                "    }\n" +
                "    cultural_names = {\n" +
                "        name_list_romanian = cn_second\n" +
                "    }\n" +
                "}\n");
            modBuilder = CreateModBuilder(BuildSettings(false));

            modBuilder.Build();

            string landedTitles = File.ReadAllText(Path.Combine(
                temporaryDirectory.DirectoryPath,
                Game,
                ModId,
                "common",
                "landed_titles",
                "00_landed_titles.txt"));

            Assert.Multiple(() =>
            {
                Assert.That(landedTitles.Split("cultural_names = {").Length, Is.EqualTo(2));
                Assert.That(landedTitles, Does.Contain("name_list_english = cn_first"));
                Assert.That(landedTitles, Does.Contain("name_list_romanian = cn_second"));
            });
        }

        private void ConfigureRepositories(
            IEnumerable<LanguageDataObject> languages,
            IEnumerable<LocationDataObject> locations)
        {
            languageRepository.Setup(repository => repository.GetAll()).Returns(languages);
            locationRepository.Setup(repository => repository.GetAll()).Returns(locations);
        }

        private void ConfigureLocalisations(
            IDictionary<string, IEnumerable<Localisation>> localisations)
            => localisationFetcher
                .Setup(fetcher => fetcher.GetGameLocationLocalisations(It.IsAny<string>(), Game))
                .Returns((string locationGameId, string game) => localisations[locationGameId]);

        private Settings BuildSettings(bool areVerboseCommentsEnabled)
            => SettingsTestFactory.Create(
                Game,
                temporaryDirectory.DirectoryPath,
                landedTitlesFilePath,
                "00_landed_titles.txt",
                areVerboseCommentsEnabled,
                null);

        private CK3ModBuilder CreateModBuilder(Settings settings)
            => new(
                localisationFetcher.Object,
                nameNormaliser.Object,
                languageRepository.Object,
                locationRepository.Object,
                settings);
    }
}
