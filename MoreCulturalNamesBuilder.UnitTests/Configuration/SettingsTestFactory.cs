using System.Collections.Generic;

using MoreCulturalNamesBuilder.Configuration;

namespace MoreCulturalNamesBuilder.UnitTests.Configuration
{
    internal static class SettingsTestFactory
    {
        internal static Settings Create(string game, string outputDirectoryPath)
            => Create(game, outputDirectoryPath, null, null, false, null);

        internal static Settings Create(
            string game,
            string outputDirectoryPath,
            string? landedTitlesFilePath,
            string? landedTitlesFileName,
            bool areVerboseCommentsEnabled,
            string? dependency)
            => Create(
                game,
                outputDirectoryPath,
                landedTitlesFilePath,
                landedTitlesFileName,
                areVerboseCommentsEnabled,
                dependency,
                "1.12.*");

        internal static Settings Create(
            string game,
            string outputDirectoryPath,
            string? landedTitlesFilePath,
            string? landedTitlesFileName,
            bool areVerboseCommentsEnabled,
            string? dependency,
            string gameVersion)
        {
            List<string> arguments = CreateBaseArguments(
                game,
                outputDirectoryPath,
                areVerboseCommentsEnabled,
                gameVersion,
                "1.0.0");

            AddOptional(arguments, "--landed-titles", landedTitlesFilePath);
            AddOptional(arguments, "--landed-titles-name", landedTitlesFileName);
            AddOptional(arguments, "--dependency", dependency);

            return new([.. arguments]);
        }

        internal static Settings CreateWithVersion(
            string game,
            string outputDirectoryPath,
            string version,
            string gameVersion)
        {
            List<string> arguments = CreateBaseArguments(
                game,
                outputDirectoryPath,
                true,
                gameVersion,
                version);

            return new([.. arguments]);
        }

        private static List<string> CreateBaseArguments(
            string game,
            string outputDirectoryPath,
            bool areVerboseCommentsEnabled,
            string gameVersion,
            string version)
            =>
            [
                "--lang", "languages.xml",
                "--loc", "locations.xml",
                "--output", outputDirectoryPath,
                "--id", "more-cultural-names",
                "--name", "More Cultural Names",
                "--version", version,
                "--game", game,
                "--game-version", gameVersion,
                "--verbose", areVerboseCommentsEnabled.ToString().ToLowerInvariant()
            ];

        private static void AddOptional(
            ICollection<string> arguments,
            string argumentName,
            string? argumentValue)
        {
            if (string.IsNullOrWhiteSpace(argumentValue))
            {
                return;
            }

            arguments.Add(argumentName);
            arguments.Add(argumentValue);
        }
    }
}
