namespace WebScraperForIndustriSalg.Models
{
    public class ScraperResults
    {
        public ScraperResults()
        {
            Kobout = new();
            Schaefer = new();
            Comparison = new();
        }
        public List<Dictionary<string, string>> Kobout { get; set; }
        public List<Dictionary<string, string>> Schaefer { get; set; }
        public decimal KoboutTimeTaken {  get; set; }
        public decimal SchaeferTimeTaken {  get; set; }
        public List<ComparisonModel> Comparison {  get; set; }
    }
    public class ComparisonModel
    {
        public string Property { get; set; }
        public string KoboutValue { get; set; }
        public string SchaeferValue { get; set; }
        public bool Match {  get; set; }
    }
}
