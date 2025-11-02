namespace FranchiseScore.Data.EfCore.Tables
{
    public class Theme
    {
        public int ThemeId { get; set; }
        public string Name { get; set; } = null!;
        public ICollection<TitleTheme> TitleThemes { get; set; } = [];
    }
}
