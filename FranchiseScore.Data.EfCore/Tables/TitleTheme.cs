namespace FranchiseScore.Data.EfCore.Tables
{
    public class TitleTheme
    {
        public int TitleId { get; set; }
        public Title Title { get; set; } = null!;
        public int ThemeId { get; set; }
        public Theme Theme { get; set; } = null!;
    }
}
