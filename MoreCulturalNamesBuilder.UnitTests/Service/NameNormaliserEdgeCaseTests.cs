using System.Linq;

using Moq;

using MoreCulturalNamesBuilder.Service;

using NuciText.Conversion;

using NUnit.Framework;

namespace MoreCulturalNamesBuilder.UnitTests.Service
{
    [TestFixture]
    public sealed class NameNormaliserEdgeCaseTests
    {
        private NameNormaliser nameNormaliser = null!;

        [SetUp]
        public void SetUp() => nameNormaliser = new(new NuciTextConverter());

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("\t")]
        [TestCase("\r")]
        [TestCase("\n")]
        [TestCase("\r\n")]
        [TestCase(" \t\r\n ")]
        public void GivenAnEmptyName_WhenNormalisingForCK3_ThenAnEmptyNameIsReturned(string name)
            => Assert.That(nameNormaliser.ToCK3Charset(name), Is.Empty);

        [Test]
        public void GivenAPreviouslyNormalisedName_WhenNormalisingForCK3_ThenTheCachedNameIsReturned()
        {
            string firstResult = nameNormaliser.ToCK3Charset("Cluj-Napoca");

            string secondResult = nameNormaliser.ToCK3Charset("Cluj-Napoca");

            Assert.That(secondResult, Is.SameAs(firstResult));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("\t")]
        [TestCase("\r")]
        [TestCase("\n")]
        [TestCase("\r\n")]
        [TestCase(" \t\r\n ")]
        public void GivenAnEmptyName_WhenNormalisingForAHOI4City_ThenAnEmptyNameIsReturned(string name)
            => Assert.That(nameNormaliser.ToHOI4CityCharset(name), Is.Empty);

        [Test]
        public void GivenAPreviouslyNormalisedName_WhenNormalisingForAHOI4City_ThenTheCachedNameIsReturned()
        {
            string firstResult = nameNormaliser.ToHOI4CityCharset("Cluj-Napoca");

            string secondResult = nameNormaliser.ToHOI4CityCharset("Cluj-Napoca");

            Assert.That(secondResult, Is.SameAs(firstResult));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("\t")]
        [TestCase("\r")]
        [TestCase("\n")]
        [TestCase("\r\n")]
        [TestCase(" \t\r\n ")]
        public void GivenAnEmptyName_WhenNormalisingForAHOI4State_ThenAnEmptyNameIsReturned(string name)
            => Assert.That(nameNormaliser.ToHOI4StateCharset(name), Is.Empty);

        [TestCase("Romania", "Romania")]
        [TestCase("Ġhana", "Ghana")]
        [TestCase("ġhana", "ghana")]
        [TestCase("Ġana", "Ghana")]
        [TestCase("ġana", "ghana")]
        [TestCase("iīẗ", "iyyah")]
        [TestCase("īẗ", "iyah")]
        [TestCase("Ġhana ġhana Ġana ġana iīẗ īẗ", "Ghana ghana Ghana ghana iyyah iyah")]
        public void GivenAStateName_WhenNormalisingForAHOI4State_ThenTheExpectedNameIsReturned(
            string name,
            string expectedName)
            => Assert.That(nameNormaliser.ToHOI4StateCharset(name), Is.EqualTo(expectedName));

        [Test]
        public void GivenAPreviouslyNormalisedName_WhenNormalisingForAHOI4State_ThenTheCachedNameIsReturned()
        {
            string firstResult = nameNormaliser.ToHOI4StateCharset("Romania");

            string secondResult = nameNormaliser.ToHOI4StateCharset("Romania");

            Assert.That(secondResult, Is.SameAs(firstResult));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("\t")]
        [TestCase("\r")]
        [TestCase("\n")]
        [TestCase("\r\n")]
        [TestCase(" \t\r\n ")]
        public void GivenAnEmptyName_WhenNormalisingForImperatorRome_ThenAnEmptyNameIsReturned(string name)
            => Assert.That(nameNormaliser.ToImperatorRomeCharset(name), Is.Empty);

        [Test]
        public void GivenAPreviouslyNormalisedName_WhenNormalisingForImperatorRome_ThenTheCachedNameIsReturned()
        {
            string firstResult = nameNormaliser.ToImperatorRomeCharset("Cluj-Napoca");

            string secondResult = nameNormaliser.ToImperatorRomeCharset("Cluj-Napoca");

            Assert.That(secondResult, Is.SameAs(firstResult));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("\t")]
        [TestCase("\r")]
        [TestCase("\n")]
        [TestCase("\r\n")]
        [TestCase(" \t\r\n ")]
        public void GivenAnEmptyName_WhenNormalisingForVictoria3_ThenAnEmptyNameIsReturned(string name)
            => Assert.That(nameNormaliser.ToVictoria3Charset(name), Is.Empty);

        [TestCase("Cluj-Napoca")]
        [TestCase("Florești")]
        public void GivenAPreviouslyNormalisedName_WhenNormalisingForVictoria3_ThenTheCachedCK3ResultIsReturned(
            string name)
        {
            string ck3Result = nameNormaliser.ToCK3Charset(name);

            string victoria3Result = nameNormaliser.ToVictoria3Charset(name);

            Assert.That(victoria3Result, Is.SameAs(ck3Result));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("\t")]
        [TestCase("\r")]
        [TestCase("\n")]
        [TestCase("\r\n")]
        [TestCase(" \t\r\n ")]
        public void GivenAnEmptyName_WhenNormalisingForEuropaUniversalis5_ThenAnEmptyNameIsReturned(string name)
            => Assert.That(nameNormaliser.ToEuropaUniversalis5Charset(name), Is.Empty);

        [TestCase("Cluj-Napoca")]
        [TestCase("Florești")]
        public void GivenAPreviouslyNormalisedName_WhenNormalisingForEuropaUniversalis5_ThenTheCachedCK3ResultIsReturned(
            string name)
        {
            string ck3Result = nameNormaliser.ToCK3Charset(name);

            string europaUniversalis5Result = nameNormaliser.ToEuropaUniversalis5Charset(name);

            Assert.That(europaUniversalis5Result, Is.SameAs(ck3Result));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("\t")]
        [TestCase("\r")]
        [TestCase("\n")]
        [TestCase("\r\n")]
        [TestCase(" \t\r\n ")]
        public void GivenAnEmptyName_WhenNormalisingForCivilization5_ThenAnEmptyNameIsReturned(string name)
            => Assert.That(nameNormaliser.ToCivilization5Charset(name), Is.Empty);

        [TestCase("Cluj-Napoca", "Cluj-Napoca")]
        [TestCase("Florești", "Floresti")]
        [TestCase("Łódź", "Lódz")]
        [TestCase("Ālborg", "Alborg")]
        public void GivenAName_WhenNormalisingForCivilization5_ThenTheResultOnlyContainsSupportedCharacters(
            string name,
            string expectedResult)
        {
            string civilization5Result = nameNormaliser.ToCivilization5Charset(name);

            Assert.Multiple(() =>
            {
                Assert.That(civilization5Result, Is.EqualTo(expectedResult));
                Assert.That(civilization5Result.All(IsSupportedCivilization5Character), Is.True);
            });
        }

        [Test]
        public void GivenAName_WhenNormalisingForWindows1252_ThenTheTextConverterResultIsReturned()
        {
            Mock<INuciTextConverter> textConverter = new();
            textConverter
                .Setup(converter => converter.ToWindows1252("Cluj-Napoca"))
                .Returns("Newport");
            nameNormaliser = new(textConverter.Object);

            string result = nameNormaliser.ToWindows1252("Cluj-Napoca");

            Assert.That(result, Is.EqualTo("Newport"));
        }

        private static bool IsSupportedCivilization5Character(char character) =>
            character is >= (char)0x20 and <= (char)0x7E ||
            character is >= (char)0xA0 and <= (char)0xFF ||
            character is (char)0x152 or (char)0x153 or (char)0x141 or (char)0x142;
    }
}
