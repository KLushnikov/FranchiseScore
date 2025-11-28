namespace FranchiseScore.Data.EfCore.Tables
{
    public class TitleStudio
    {
        public int TitleId { get; set; }
        public Title Title { get; set; } = null!;
        public int StudioId { get; set; }
        public Studio Studio { get; set; } = null!;
    }
}
