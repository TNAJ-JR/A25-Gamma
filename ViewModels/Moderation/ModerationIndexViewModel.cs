namespace Projet.ViewModels.Moderation
{
    public class ModerationIndexViewModel
    {
        public string? Q { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int Total { get; set; }

        public List<ModerationUtilisateurItemViewModel> Items { get; set; } = new();
    }
}
