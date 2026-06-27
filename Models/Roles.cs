namespace Projet.Models
{
    public class Roles
    {
        public const string Client = "Client";
        public const string Employe = "Employe";
        public const string Gerant = "Gerant";
        public const string Admin = "Admin";
        public const string GerantPlus = "Admin,Gerant";
        public const string EmployePlus = "Admin,Gerant,Employe";
        public const string Tous = "Admin,Gerant,Employe,Client";
    }
}
