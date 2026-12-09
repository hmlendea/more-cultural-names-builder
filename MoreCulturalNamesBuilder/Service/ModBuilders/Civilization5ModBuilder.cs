using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

using MoreCulturalNamesBuilder.Configuration;
using MoreCulturalNamesBuilder.DataAccess.DataObjects;
using MoreCulturalNamesBuilder.Service.Models;

using NuciDAL.Repositories;

namespace MoreCulturalNamesBuilder.Service.ModBuilders
{
    public sealed class Civilization5ModBuilder(
        ILocalisationFetcher localisationFetcher,
        INameNormaliser nameNormaliser,
        IFileRepository<LanguageDataObject> languageRepository,
        IFileRepository<LocationDataObject> locationRepository,
        Settings settings) : ModBuilder(languageRepository, locationRepository, settings)
    {
        // Civilization V lowercases every mod-relative path when it registers and loads
        // the files, so the directories and file names must be lowercase on disk.
        private static readonly string luaDirectoryName = "lua";
        private static readonly string xmlDirectoryName = "xml";

        // Civilization V expects a numeric mod version, so the build version is folded
        // into digits. The minor version is padded to three digits and neither the major
        // nor the patch version is padded, so 1.2.3 becomes 10023 and 26.123.0 becomes 261230.
        private static readonly string defaultModVersion = "1";
        private static readonly int paddedMinorVersionDigitCount = 3;

        private static readonly string[] localisationLocales =
        [
            "en_US",
            "DE_DE",
            "ES_ES",
            "FR_FR",
            "IT_IT",
            "JA_JP",
            "KO_KR",
            "PL_PL",
            "RU_RU",
            "ZH_Hant_HK",
        ];

        // The standard game and each scenario form an independent naming scope. A
        // location or language link that declares a scenario belongs to that scenario
        // only, while a link without one belongs to the standard game.
        private static readonly string vanillaScenarioId = "vanilla";

        // The Fall of Rome scenario reuses the Germany and Songhai engine slots for the
        // Goths and the Vandals, so its links are keyed by the reskinned civilisation.
        private static readonly string fallOfRomeScenarioId = "fallOfRome";

        private IDictionary<string, Civilization5Scope> scopes = null!;
        private byte[] luaBytes = null!;
        private byte[] localisationBytes = null!;

        private static IReadOnlyList<string> Scenarios => [vanillaScenarioId, fallOfRomeScenarioId];

        protected override void LoadData()
            => scopes = Scenarios.ToDictionary(
                scenario => scenario,
                scenario => BuildScope(scenario),
                StringComparer.Ordinal);

        private Civilization5Scope BuildScope(string scenario)
        {
            IDictionary<string, GameId> cityKeysInScope = locationGameIds
                .Where(gameId => IsInScope(gameId.Scenario, scenario))
                .GroupBy(gameId => gameId.Id, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => group.First(),
                    StringComparer.Ordinal);

            ConcurrentDictionary<string, IDictionary<string, Localisation>> concurrentLocalisations = [];

            Parallel.ForEach(cityKeysInScope.Values, gameId =>
            {
                IDictionary<string, Localisation> cityLocalisations = localisationFetcher
                    .GetGameLocationLocalisations(gameId.Id, gameId.Type, Settings.Mod.Game, scenario)
                    .ToDictionary(localisation => GetScopedCivilizationId(localisation, scenario), localisation => localisation);

                concurrentLocalisations.TryAdd(gameId.Id, cityLocalisations);
            });

            IDictionary<string, IDictionary<string, Localisation>> localisationsByCityKey =
                concurrentLocalisations.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

            return new Civilization5Scope
            {
                Scenario = scenario,
                CityKeys = [.. cityKeysInScope.Keys.OrderBy(cityKey => cityKey, StringComparer.Ordinal)],
                CivilizationIds = [.. localisationsByCityKey
                    .Values
                    .SelectMany(localisations => localisations.Keys)
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(civilizationId => civilizationId, StringComparer.Ordinal)],
                LocalisationsByCityKey = localisationsByCityKey
            };
        }

        private static bool IsInScope(string? gameIdScenario, string scenario)
        {
            string effectiveScenario = vanillaScenarioId;

            if (!string.IsNullOrWhiteSpace(gameIdScenario))
            {
                effectiveScenario = gameIdScenario;
            }

            return string.Equals(effectiveScenario, scenario, StringComparison.Ordinal);
        }

        private static string GetScopedCivilizationId(Localisation localisation, string scenario)
        {
            if (!string.Equals(scenario, fallOfRomeScenarioId, StringComparison.Ordinal))
            {
                return localisation.LanguageGameId;
            }

            return GetReskinnedCivilizationId(localisation.LanguageGameId);
        }

        private static string GetReskinnedCivilizationId(string civilizationId) => civilizationId switch
        {
            "CIVILIZATION_GERMANY" => "CIVILIZATION_GOTHS",
            "CIVILIZATION_SONGHAI" => "CIVILIZATION_VANDALS",
            _ => civilizationId
        };

        protected override void GenerateFiles()
        {
            string mainDirectoryPath = Path.Combine(OutputDirectoryPath, Settings.Mod.Id);
            string luaDirectoryPath = Path.Combine(mainDirectoryPath, luaDirectoryName);
            string xmlDirectoryPath = Path.Combine(mainDirectoryPath, xmlDirectoryName);

            Directory.CreateDirectory(mainDirectoryPath);
            Directory.CreateDirectory(luaDirectoryPath);
            Directory.CreateDirectory(xmlDirectoryPath);

            CreateLuaFile(luaDirectoryPath);
            CreateLocalisationFile(xmlDirectoryPath);
            CreateDescriptorFile(mainDirectoryPath);
        }

        private void CreateLuaFile(string luaDirectoryPath)
        {
            string filePath = Path.Combine(luaDirectoryPath, $"{GetFilePrefix()}.lua");

            // Lua source must not carry a UTF-8 byte order mark; the Civilization V Lua
            // interpreter rejects the file as unparsable when one is present.
            luaBytes = Encoding.UTF8.GetBytes(GenerateLuaContent());
            File.WriteAllBytes(filePath, luaBytes);
        }

        private void CreateLocalisationFile(string xmlDirectoryPath)
        {
            string filePath = Path.Combine(xmlDirectoryPath, $"{GetFilePrefix()}.xml");

            localisationBytes = EncodeContent(GenerateLocalisationContent());
            File.WriteAllBytes(filePath, localisationBytes);
        }

        private void CreateDescriptorFile(string mainDirectoryPath)
        {
            string filePath = Path.Combine(mainDirectoryPath, $"{Settings.Mod.Id}.modinfo");

            File.WriteAllText(filePath, GenerateDescriptorContent(), new UTF8Encoding(true));
        }

        private string GenerateLocalisationContent()
        {
            string rows = GenerateLocalisationRows();
            StringBuilder builder = new();

            builder.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            builder.Append(Environment.NewLine);
            builder.Append("<GameData>");
            builder.Append(Environment.NewLine);

            // Civilization V only reads the en_US table; copy the English rows into every
            // declared locale table so the names are also available in localised clients.
            foreach (string locale in localisationLocales)
            {
                builder.Append($"  <Language_{locale}>");
                builder.Append(Environment.NewLine);
                builder.Append(rows);

                if (!string.IsNullOrEmpty(rows))
                {
                    builder.Append(Environment.NewLine);
                }

                builder.Append($"  </Language_{locale}>");
                builder.Append(Environment.NewLine);
            }

            string updateRows = GenerateCivilizationCityNamesUpdateRows();
            builder.Append("  <Civilization_CityNames>");
            builder.Append(Environment.NewLine);
            builder.Append(updateRows);

            if (!string.IsNullOrEmpty(updateRows))
            {
                builder.Append(Environment.NewLine);
            }

            builder.Append("  </Civilization_CityNames>");
            builder.Append(Environment.NewLine);
            builder.Append("</GameData>");
            builder.Append(Environment.NewLine);

            return builder.ToString();
        }

        private string GenerateLocalisationRows()
            => string.Join(
                Environment.NewLine,
                scopes.Values
                    .SelectMany(scope => GenerateScopeLocalisationRows(scope, nameNormaliser))
                    .OrderBy(row => row, StringComparer.Ordinal));

        private static IEnumerable<string> GenerateScopeLocalisationRows(
            Civilization5Scope scope,
            INameNormaliser nameNormaliser)
        {
            List<string> rows = [];
            object rowCollectionLock = new();

            Parallel.ForEach(
                scope.CityKeys,
                List<string> () => [],
                (cityKey, _, localRows) =>
                {
                    IDictionary<string, Localisation> cityLocalisations = scope.LocalisationsByCityKey[cityKey];

                    foreach (string civilizationId in scope.CivilizationIds)
                    {
                        if (!cityLocalisations.TryGetValue(civilizationId, out Localisation? localisation) ||
                            localisation is null)
                        {
                            continue;
                        }

                        localRows.Add(GenerateLocalisationRow(cityKey, civilizationId, localisation, nameNormaliser));
                    }

                    return localRows;
                },
                localRows =>
                {
                    lock (rowCollectionLock)
                    {
                        rows.AddRange(localRows);
                    }
                });

            return rows;
        }

        private static string GenerateLocalisationRow(
            string cityKey,
            string civilizationId,
            Localisation localisation,
            INameNormaliser nameNormaliser)
        {
            string localisationKey = $"{cityKey}_{civilizationId}";
            string normalisedName = nameNormaliser.ToCivilization5Charset(localisation.Name);
            StringBuilder builder = new();

            builder.Append($"    <Row Tag=\"{Escape(localisationKey)}\">");
            builder.Append(Environment.NewLine);
            builder.Append($"      <Text>{Escape(normalisedName)}</Text>");
            builder.Append(Environment.NewLine);
            builder.Append("    </Row>");

            return builder.ToString();
        }

        private string GenerateCivilizationCityNamesUpdateRows()
            => string.Join(
                Environment.NewLine,
                scopes.Values.SelectMany(GenerateScopeCivilizationCityNamesUpdateRows).OrderBy(row => row, StringComparer.Ordinal));

        private static IEnumerable<string> GenerateScopeCivilizationCityNamesUpdateRows(Civilization5Scope scope)
        {
            List<string> rows = [];
            object rowCollectionLock = new();

            Parallel.ForEach(
                scope.CityKeys,
                List<string> () => [],
                (cityKey, _, localRows) =>
                {
                    IDictionary<string, Localisation> cityLocalisations = scope.LocalisationsByCityKey[cityKey];

                    foreach (string civilisationId in scope.CivilizationIds)
                    {
                        if (!cityLocalisations.TryGetValue(civilisationId, out Localisation? localisation) ||
                            localisation is null)
                        {
                            continue;
                        }

                        localRows.Add(GenerateCivilizationCityNamesUpdateRow(cityKey, civilisationId, localisation));
                    }

                    return localRows;
                },
                localRows =>
                {
                    lock (rowCollectionLock)
                    {
                        rows.AddRange(localRows);
                    }
                });

            return rows;
        }

        private static string GenerateCivilizationCityNamesUpdateRow(
            string cityKey,
            string civilisationId,
            Localisation localisation)
        {
            string localisationKey = $"{cityKey}_{civilisationId}";

            return
                $"    <Update>{Environment.NewLine}" +
                $"      <Where CivilizationType=\"{Escape(civilisationId)}\" CityName=\"{Escape(cityKey)}\"/>{Environment.NewLine}" +
                $"      <Set CityName=\"{Escape(localisationKey)}\"/>{Environment.NewLine}" +
                $"    </Update>";
        }

        private string GenerateLuaContent()
        {
            StringBuilder builder = new();

            builder.Append("-- ");
            builder.Append(Settings.Mod.Name);
            builder.Append(Environment.NewLine);

            if (Settings.Output.AreVerboseCommentsEnabled)
            {
                builder.Append("-- Generated by the More Cultural Names Builder.");
                builder.Append(Environment.NewLine);
                builder.Append("-- City names are keyed <city key>_<civilization type> in Language_* rows.");
                builder.Append(Environment.NewLine);
                builder.Append("-- At runtime, each city is renamed to its culture key on owner change / turn start.");
                builder.Append(Environment.NewLine);
            }

            builder.Append(Environment.NewLine);
            AppendLine(builder, "local KEY_SEPARATOR = \"_\"");
            AppendLine(builder, "local CIVILIZATION_SUFFIX_PATTERN = \"_CIVILIZATION_[A-Z0-9_]+$\"");
            builder.Append(Environment.NewLine);

            AppendLine(builder, "local function getBaseKey(nameKey)");
            AppendLine(builder, "    if nameKey == nil then");
            AppendLine(builder, "        return nil");
            AppendLine(builder, "    end");
            AppendLine(builder, string.Empty);
            AppendLine(builder, "    return string.gsub(nameKey, CIVILIZATION_SUFFIX_PATTERN, \"\")");
            AppendLine(builder, "end");
            builder.Append(Environment.NewLine);

            AppendLine(builder, "local function applyCulturalName(playerId, cityId)");
            AppendLine(builder, "    local player = Players[playerId]");
            AppendLine(builder, string.Empty);
            AppendLine(builder, "    if player == nil then");
            AppendLine(builder, "        return");
            AppendLine(builder, "    end");
            AppendLine(builder, string.Empty);
            AppendLine(builder, "    local city = player:GetCityByID(cityId)");
            AppendLine(builder, string.Empty);
            AppendLine(builder, "    if city == nil then");
            AppendLine(builder, "        return");
            AppendLine(builder, "    end");
            AppendLine(builder, string.Empty);
            AppendLine(builder, "    local baseKey = getBaseKey(city:GetNameKey())");
            AppendLine(builder, string.Empty);
            AppendLine(builder, "    if baseKey == nil or baseKey == \"\" then");
            AppendLine(builder, "        return");
            AppendLine(builder, "    end");
            AppendLine(builder, string.Empty);
            AppendLine(builder, "    local civilizationInfo = GameInfo.Civilizations[player:GetCivilizationType()]");
            AppendLine(builder, "    local nameKey = baseKey");
            AppendLine(builder, string.Empty);
            AppendLine(builder, "    if civilizationInfo ~= nil then");
            AppendLine(builder, "        local candidateKey = baseKey .. KEY_SEPARATOR .. civilizationInfo.Type");
            AppendLine(builder, string.Empty);
            AppendLine(builder, "        if Locale.HasTextKey(candidateKey) then");
            AppendLine(builder, "            nameKey = candidateKey");
            AppendLine(builder, "        end");
            AppendLine(builder, "    end");
            AppendLine(builder, string.Empty);
            AppendLine(builder, "    if city:GetNameKey() ~= nameKey then");
            AppendLine(builder, "        city:SetName(nameKey)");
            AppendLine(builder, "    end");
            AppendLine(builder, "end");
            builder.Append(Environment.NewLine);

            AppendLine(builder, "local function applyCulturalNamesToPlayer(playerId)");
            AppendLine(builder, "    local player = Players[playerId]");
            AppendLine(builder, string.Empty);
            AppendLine(builder, "    if player == nil or not player:IsAlive() then");
            AppendLine(builder, "        return");
            AppendLine(builder, "    end");
            AppendLine(builder, string.Empty);
            AppendLine(builder, "    for city in player:Cities() do");
            AppendLine(builder, "        applyCulturalName(playerId, city:GetID())");
            AppendLine(builder, "    end");
            AppendLine(builder, "end");
            builder.Append(Environment.NewLine);

            AppendLine(builder, "local function onCityCaptured(hexPosition, playerId, cityId, newPlayerId)");
            AppendLine(builder, "    applyCulturalName(newPlayerId, cityId)");
            AppendLine(builder, "end");
            builder.Append(Environment.NewLine);

            AppendLine(builder, "local function onCityCreated(hexPosition, playerId, cityId)");
            AppendLine(builder, "    applyCulturalName(playerId, cityId)");
            AppendLine(builder, "end");
            builder.Append(Environment.NewLine);

            AppendLine(builder, "local function initialize()");
            AppendLine(builder, "    GameEvents.PlayerDoTurn.Add(applyCulturalNamesToPlayer)");
            AppendLine(builder, "    Events.SerialEventCityCaptured.Add(onCityCaptured)");
            AppendLine(builder, "    Events.SerialEventCityCreated.Add(onCityCreated)");
            builder.Append(Environment.NewLine);
            AppendLine(builder, "    for playerId = 0, GameDefines.MAX_CIV_PLAYERS - 1 do");
            AppendLine(builder, "        applyCulturalNamesToPlayer(playerId)");
            AppendLine(builder, "    end");
            AppendLine(builder, "end");
            builder.Append(Environment.NewLine);

            AppendLine(builder, "Events.LoadScreenClose.Add(initialize)");
            builder.Append(Environment.NewLine);

            return builder.ToString();
        }

        private string GenerateDescriptorContent()
        {
            string filePrefix = GetFilePrefix();
            StringBuilder builder = new();

            builder.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            builder.Append(Environment.NewLine);
            builder.Append($"<!-- Version {Settings.Mod.Version} -->");
            builder.Append(Environment.NewLine);
            builder.Append($"<Mod id=\"{GenerateModIdentifier()}\" version=\"{GenerateModVersion()}\">");
            builder.Append(Environment.NewLine);
            builder.Append("  <Properties>");
            builder.Append(Environment.NewLine);
            builder.Append($"    <Name>{Escape(Settings.Mod.Name)}</Name>");
            builder.Append(Environment.NewLine);
            builder.Append($"    <Teaser>{Escape(Settings.Mod.Name)}</Teaser>");
            builder.Append(Environment.NewLine);
            builder.Append($"    <Description>{Escape(Settings.Mod.Name)}</Description>");
            builder.Append(Environment.NewLine);
            builder.Append("    <AffectsSavedGames>0</AffectsSavedGames>");
            builder.Append(Environment.NewLine);
            builder.Append("    <SupportsSinglePlayer>1</SupportsSinglePlayer>");
            builder.Append(Environment.NewLine);
            builder.Append("    <SupportsMultiplayer>1</SupportsMultiplayer>");
            builder.Append(Environment.NewLine);
            builder.Append("    <SupportsMac>1</SupportsMac>");
            builder.Append(Environment.NewLine);
            builder.Append("  </Properties>");
            builder.Append(Environment.NewLine);
            builder.Append("  <Dependencies/>");
            builder.Append(Environment.NewLine);
            builder.Append("  <References/>");
            builder.Append(Environment.NewLine);
            builder.Append("  <Blocks/>");
            builder.Append(Environment.NewLine);
            builder.Append("  <Files>");
            builder.Append(Environment.NewLine);
            builder.Append($"    <File md5=\"{GenerateContentHash(luaBytes)}\" import=\"1\">{luaDirectoryName}/{filePrefix}.lua</File>");
            builder.Append(Environment.NewLine);
            builder.Append($"    <File md5=\"{GenerateContentHash(localisationBytes)}\" import=\"0\">{xmlDirectoryName}/{filePrefix}.xml</File>");
            builder.Append(Environment.NewLine);
            builder.Append("  </Files>");
            builder.Append(Environment.NewLine);
            builder.Append("  <Actions>");
            builder.Append(Environment.NewLine);
            builder.Append("    <OnModActivated>");
            builder.Append(Environment.NewLine);
            builder.Append($"      <UpdateDatabase>{xmlDirectoryName}/{filePrefix}.xml</UpdateDatabase>");
            builder.Append(Environment.NewLine);
            builder.Append("    </OnModActivated>");
            builder.Append(Environment.NewLine);
            builder.Append("  </Actions>");
            builder.Append(Environment.NewLine);
            builder.Append("  <EntryPoints>");
            builder.Append(Environment.NewLine);
            builder.Append($"    <EntryPoint type=\"InGameUIAddin\" file=\"{luaDirectoryName}/{filePrefix}.lua\">");
            builder.Append(Environment.NewLine);
            builder.Append($"      <Name>{Escape(Settings.Mod.Name)}</Name>");
            builder.Append(Environment.NewLine);
            builder.Append($"      <Description>{Escape(Settings.Mod.Name)}</Description>");
            builder.Append(Environment.NewLine);
            builder.Append("    </EntryPoint>");
            builder.Append(Environment.NewLine);
            builder.Append("  </EntryPoints>");
            builder.Append(Environment.NewLine);
            builder.Append("</Mod>");

            return builder.ToString();
        }

        private string GenerateModIdentifier()
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(Settings.Mod.Id));

            return new Guid(hash.AsSpan(0, 16)).ToString();
        }

        private string GenerateModVersion()
        {
            string version = Settings.Mod.Version;

            if (string.IsNullOrWhiteSpace(version))
            {
                return defaultModVersion;
            }

            string[] parts = version.Split('.');
            StringBuilder builder = new();

            for (int partIndex = 0; partIndex < parts.Length; partIndex += 1)
            {
                int digitIndex = 0;

                while (digitIndex < parts[partIndex].Length && char.IsAsciiDigit(parts[partIndex][digitIndex]))
                {
                    digitIndex += 1;
                }

                string digits = parts[partIndex][..digitIndex];

                if (partIndex == 1)
                {
                    builder.Append(digits.PadLeft(paddedMinorVersionDigitCount, '0'));
                }
                else
                {
                    builder.Append(digits);
                }
            }

            string modVersion = builder.ToString();

            if (modVersion.Length == 0)
            {
                return defaultModVersion;
            }

            return modVersion;
        }

        private static byte[] EncodeContent(string content) =>
            [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(content)];

        private static string GenerateContentHash(byte[] content)
            => Convert.ToHexString(MD5.HashData(content));

        private string GetFilePrefix() => Settings.Mod.Id.Replace('-', '_');

        private static void AppendLine(StringBuilder builder, string line)
        {
            builder.Append(line);
            builder.Append(Environment.NewLine);
        }

        private static string Escape(string value)
        {
            if (value is null)
            {
                return string.Empty;
            }

            return SecurityElement.Escape(value);
        }
    }
}
