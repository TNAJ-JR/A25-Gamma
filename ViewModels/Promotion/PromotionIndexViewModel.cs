
namespace Projet.ViewModels.Promotion
{
    public class PromotionIndexViewModel
    {
        public List<PromotionItemIndexViewModel> Promotions { get; set; } = new();
        //Pour la pagination
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int Total { get; set; }
        public string? Q { get; set; }
    }
    public class PromotionItemIndexViewModel
    {
        public Projet.Models.Promotion Promotion { get; set; } = new();
        public int NmbCarte { get; set; }
    }
}
