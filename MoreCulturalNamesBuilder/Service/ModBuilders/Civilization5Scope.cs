using System.Collections.Generic;

using MoreCulturalNamesBuilder.Service.Models;

namespace MoreCulturalNamesBuilder.Service.ModBuilders
{
    internal sealed class Civilization5Scope
    {
        internal string? Scenario { get; set; }

        internal IList<string> CityKeys { get; set; } = null!;

        internal IList<string> CivilizationIds { get; set; } = null!;

        internal IDictionary<string, IDictionary<string, Localisation>> LocalisationsByCityKey { get; set; } = null!;
    }
}
