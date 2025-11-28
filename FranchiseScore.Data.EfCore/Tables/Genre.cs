namespace FranchiseScore.Data.EfCore.Tables
{
    public class Genre
    {
        public int GenreId { get; set; }
        public string Name { get; set; } = null!;
        public ICollection<TitleGenre> TitleGenres { get; set; } = [];
    }
}
