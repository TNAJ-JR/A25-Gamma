// ViewModels/Employe/EmployeIndexVM.cs
namespace Projet.ViewModels.Employe
{
    public class EmployeIndexVM
    {
        public string? Q { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int Total { get; set; }
        public List<EmployeListItemVM> Items { get; set; } = new();
    }
}
