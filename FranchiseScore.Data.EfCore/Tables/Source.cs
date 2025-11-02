namespace FranchiseScore.Data.EfCore.Tables
{
    public class Source
    {
        public int SourceId { get; set; }
        public string Name { get; set; } = null!;
        public ICollection<Title> Titles { get; set; } = [];
    }
}
