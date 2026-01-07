using System.ComponentModel.DataAnnotations;

namespace WebScraperForIndustriSalg.Models
{
    public class ScraperModel
    {
        [Required(ErrorMessage = "DIN Number is required")]
        [MaxLength(50)]
        public string DINNumber {  get; set; }
        public decimal Diameter {  get; set; }
        public string? Surface {  get; set; }
        public string? Quality {  get; set; }
        
        public string? LengthMM {  get; set; }
    }
}
