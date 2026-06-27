namespace Projet.ViewModels.Home
{
    public class HomeIndexViewModel
    {
        public ICollection<Projet.Models.Promotion> Promotions { get; set; } = new List<Projet.Models.Promotion>();
    }
}
