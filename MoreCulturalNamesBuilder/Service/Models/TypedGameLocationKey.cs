using System;

namespace MoreCulturalNamesBuilder.Service.Models
{
    public sealed class TypedGameLocationKey : IEquatable<TypedGameLocationKey>
    {
        public string Game { get; set; }

        public string Id { get; set; }

        public string? Type { get; set; }

        public string? Scenario { get; set; }

        public TypedGameLocationKey(string game, string id, string? type)
            : this(game, id, type, null)
        {
        }

        public TypedGameLocationKey(string game, string id, string? type, string? scenario)
        {
            Game = game;
            Id = id;
            Type = type;
            Scenario = scenario;
        }

        public bool Equals(TypedGameLocationKey? other) =>
            other is not null &&
            string.Equals(Game, other.Game, StringComparison.Ordinal) &&
            string.Equals(Id, other.Id, StringComparison.Ordinal) &&
            string.Equals(Type, other.Type, StringComparison.Ordinal) &&
            string.Equals(Scenario, other.Scenario, StringComparison.Ordinal);

        public override bool Equals(object? other) => Equals(other as TypedGameLocationKey);

        public override int GetHashCode() => HashCode.Combine(Game, Id, Type, Scenario);
    }
}
