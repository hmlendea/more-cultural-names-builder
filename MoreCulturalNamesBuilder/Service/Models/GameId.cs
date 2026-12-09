namespace MoreCulturalNamesBuilder.Service.Models
{
    public sealed class GameId
    {
        public string Game { get; set; } = null!;

        public string? Type { get; set; }

        public string? Parent { get; set; }

        public string? DefaultNameLanguageId { get; set; }

        public string? Scenario { get; set; }

        public string Id { get; set; } = null!;
    }
}
