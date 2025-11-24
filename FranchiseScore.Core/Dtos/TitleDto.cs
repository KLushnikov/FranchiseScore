using FranchiseScore.Core.Enums;

namespace FranchiseScore.Core.Dtos
{
    public class TitleDto
    {
        public int Id { get; init; }
        public required string Name { get; init; }
        public required string Url { get; init; } 
        public string? OriginalName { get; set; }
        public string? EnglishName { get; set; }
        public decimal Score { get; set; }
        public int ScoredUsersCount { get; set; }
        public TitleTypeEnum Type { get; set; }
        public int Episodes { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public IReadOnlyList<IdNameDto>? Studios { get; set; }
        public IReadOnlyList<IdNameDto>? Genres { get; set; }
        public IReadOnlyList<IdNameDto>? Themes { get; set; }
        public IReadOnlyList<IdNameDto>? Demographics { get; set; }
        public IdNameDto? Source { get; set; }
        public FranchiseDto? Franchise { get; set; }
    }
}
