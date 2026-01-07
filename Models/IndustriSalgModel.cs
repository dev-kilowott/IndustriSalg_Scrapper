using System.ComponentModel.DataAnnotations;

namespace WebScraperForIndustriSalg.Models
{
    public class IndustriSalgModel
    {
        [Required]
        [Length(14,14,ErrorMessage = "ArticleNumber is 14 charcters long")]
        public string ArticleNumber {  get; set; }
    }
}
