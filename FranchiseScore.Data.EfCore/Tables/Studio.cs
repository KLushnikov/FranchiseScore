namespace FranchiseScore.Data.EfCore.Tables
{
    public class Studio
    {
        public int StudioId { get; set; }
        public string Name { get; set; } = null!;
        public ICollection<TitleStudio> TitleStudios { get; set; } = [];
    }
}
