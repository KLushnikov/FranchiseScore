namespace FranchiseScore.Data.EfCore.Tables
{
    public class Franchise
    {
        public int FranchiseId { get; set; }
        public string Name { get; set; } = null!;
        public decimal Score { get; set; }

        public ICollection<Title> Titles { get; set; } = [];
    }
}
