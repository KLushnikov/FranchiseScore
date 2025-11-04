using FranchiseScore.Core.Enums;

namespace FranchiseScore.Data.EfCore.Tables
{
    public sealed class Title
    {
        public int TitleId { get; set; }
        public string Name { get; set; } = null!;
        public string JapaneseName { get; set; } = null!;
        public string EnglishName { get; set; } = null!;

        public decimal Score { get; set; }
        public int ScoredUsersCount { get; set; }

        public TitleTypeEnum Type { get; set; }
        public int Episodes { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public ICollection<TitleStudio> TitleStudios { get; set; } = [];
        public ICollection<TitleGenre> TitleGenres { get; set; } = [];
        public ICollection<TitleTheme> TitleThemes { get; set; } = [];
        public ICollection<TitleDemographic> TitleDemographics { get; set; } = [];

        public int SourceId { get; set; }
        public Source Source { get; set; } = null!;

        public int FranchiseId { get; set; }
        public Franchise Franchise { get; set; } = null!;
    }
}
