namespace FranchiseScore.Data.EfCore.Tables
{
    public class Demographic
    {
        public int DemographicId { get; set; }
        public string Name { get; set; } = null!;
        public ICollection<TitleDemographic> TitleDemographics { get; set; } = [];
    }
}
