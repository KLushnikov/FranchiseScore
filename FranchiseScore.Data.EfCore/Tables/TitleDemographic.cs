namespace FranchiseScore.Data.EfCore.Tables
{
    public class TitleDemographic
    {
        public int TitleId { get; set; }
        public Title Title { get; set; } = null!;
        public int DemographicId { get; set; }
        public Demographic Demographic { get; set; } = null!;
    }
}
