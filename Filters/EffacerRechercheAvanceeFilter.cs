using Microsoft.AspNetCore.Mvc.Filters;

namespace Projet.Filters
{
    public class EffacerRechercheAvanceeFilter : IActionFilter
    {
        private readonly string[] _excludedControllers =
        {
            "Results",
            "RechercheAvancee",
            "Carte",
            "Promotion",
            "Panier"
        };

        /*Appelé avant l'exécution de l'action (efface les sessions si le controller n'est pas dans la liste)
         * Permet de supprimer les données de recherche avancée si l'utilisateur navigue vers un autre controller (ex. Retourner vers la page d'accueil pour faire une recherche simple)*/
        public void OnActionExecuting(ActionExecutingContext context)
        {
            var controllerName = context.RouteData.Values["controller"]?.ToString();
            var actionName = context.RouteData.Values["action"]?.ToString();

            if (controllerName != null && !_excludedControllers.Contains(controllerName))
            {
                context.HttpContext.Session.Remove("RechercheAvanceeQuery");
                context.HttpContext.Session.Remove("RechercheAvanceeResultIds");
            }
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
            // Rien à faire
        }
    }
}
