using System;

namespace MoreCulturalNamesBuilder.Service.Models
{
    public sealed class GameLocationKey : IEquatable<GameLocationKey>
    {
        public string Game { get; set; }

        public string Id { get; set; }

        public string? Scenario { get; set; }

        public GameLocationKey(string game, string id)
            : this(game, id, null)
        {
        }

        public GameLocationKey(string game, string id, string? scenario)
        {
            Game = game;
            Id = id;
            Scenario = scenario;
        }

        public bool Equals(GameLocationKey? other)
            => other is not null &&
            string.Equals(Game, other.Game, StringComparison.Ordinal) &&
            string.Equals(Id, other.Id, StringComparison.Ordinal) &&
            string.Equals(Scenario, other.Scenario, StringComparison.Ordinal);

        public override bool Equals(object? other) => Equals(other as GameLocationKey);

        public override int GetHashCode() => HashCode.Combine(Game, Id, Scenario);
    }
}
