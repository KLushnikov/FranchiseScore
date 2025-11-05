namespace FranchiseScore.Core.Dtos
{
    public class FranchiseDto
    {
        public int Id { get; init; }
        public required string Name { get; init; }
        public decimal Score { get; set; }
        public ICollection<TitleDto> Titles { get; set; } = [];
    }
}
