//using Microsoft.Extensions.Hosting;
//using Microsoft.Extensions.Logging;
//using System.Net.Http;

//namespace Projet.Services
//{
//    public class CarteAutoImportHostedService : BackgroundService
//    {
//        private readonly ILogger<CarteAutoImportHostedService> _logger;
//        private readonly IServiceProvider _services;
//        private readonly IHttpClientFactory _httpClientFactory;

//        private const string AllPrintingsUrl = "https://mtgjson.com/api/v5/AllPrintings.json";
//        private const string AllPricesUrl = "https://mtgjson.com/api/v5/AllPricesToday.json";

//        public CarteAutoImportHostedService(
//            ILogger<CarteAutoImportHostedService> logger,
//            IServiceProvider services,
//            IHttpClientFactory httpClientFactory)
//        {
//            _logger = logger;
//            _services = services;
//            _httpClientFactory = httpClientFactory;
//        }

//        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
//        {
//            _logger.LogInformation("🟢 Service MTG auto-import démarré à {0}", DateTime.Now);
//            _logger.LogInformation("📅 Configuration: Exécution programmée à 12h05");

//            // Attendre jusqu'à 12h pour la première exécution
//            await AttendreProchaineExecution(stoppingToken);

//            while (!stoppingToken.IsCancellationRequested)
//            {
//                _logger.LogInformation("🚀 Démarrage de l'importation à {0}", DateTime.Now);
//                await ExecuterImportation();
//                _logger.LogInformation("✅ Importation terminée à {0}", DateTime.Now);

//                // Attendre jusqu'à 12h le jour suivant
//                await AttendreProchaineExecution(stoppingToken);
//            }
//        }

//        private async Task AttendreProchaineExecution(CancellationToken stoppingToken)
//        {
//            var now = DateTime.Now;
//            var midiAujourdhui = DateTime.Today.AddHours(12).AddMinutes(5); // 12h05 aujourd'hui
//            var midiDemain = DateTime.Today.AddDays(1).AddHours(12).AddMinutes(5); // 12h05 demain

//            // Déterminer le prochain 12h05
//            DateTime nextRun;
//            if (now < midiAujourdhui)
//            {
//                nextRun = midiAujourdhui;
//                _logger.LogInformation("⏰ Il est {0:HH:mm:ss}, on attend jusqu'à 12h05 aujourd'hui", now);
//            }
//            else
//            {
//                nextRun = midiDemain;
//                _logger.LogInformation("⏰ Il est {0:HH:mm:ss}, on attend jusqu'à 12h05 demain", now);
//            }

//            var delay = nextRun - now;

//            // S'assurer que le délai est positif (au moins 10 secondes)
//            if (delay <= TimeSpan.Zero)
//            {
//                delay = TimeSpan.FromDays(1);
//                nextRun = DateTime.Today.AddDays(1).AddHours(12).AddMinutes(10);
//            }

//            _logger.LogInformation("⏳ Prochaine importation MTGJSON dans {0} (à {1:yyyy-MM-dd HH:mm:ss})", delay, nextRun);
//            _logger.LogInformation("📊 Détails: {0} heures, {1} minutes, {2} secondes", 
//                delay.Hours, delay.Minutes, delay.Seconds);

//            try
//            {
//                // Log toutes les 30 secondes pour rassurer
//                var totalSeconds = (int)delay.TotalSeconds;
//                var logInterval = 30; // Log toutes les 30 secondes
//                var remainingSeconds = totalSeconds;

//                while (remainingSeconds > 0 && !stoppingToken.IsCancellationRequested)
//                {
//                    var waitTime = Math.Min(logInterval, remainingSeconds);
//                    await Task.Delay(TimeSpan.FromSeconds(waitTime), stoppingToken);
//                    remainingSeconds -= waitTime;

//                    if (remainingSeconds > 0)
//                    {
//                        var remaining = TimeSpan.FromSeconds(remainingSeconds);
//                        _logger.LogInformation("⏳ Encore {0} minutes et {1} secondes avant l'importation...", 
//                            remaining.Minutes, remaining.Seconds);
//                    }
//                }
//            }
//            catch (TaskCanceledException)
//            {
//                _logger.LogInformation("🛑 Service arrêté pendant l'attente");
//            }
//        }

//        private async Task ExecuterImportation()
//        {
//            _logger.LogInformation("═══════════════════════════════════════════════════════");
//            _logger.LogInformation("🚀 DÉBUT DE L'IMPORTATION AUTOMATIQUE MTGJSON");
//            _logger.LogInformation("═══════════════════════════════════════════════════════");

//            using var scope = _services.CreateScope();
//            var http = _httpClientFactory.CreateClient();

//            // Configurer un timeout pour éviter les blocages indéfinis
//            http.Timeout = TimeSpan.FromHours(2); // 2 heures devrait être suffisant pour télécharger les fichiers
//            _logger.LogInformation("🔧 HttpClient configuré avec timeout de 2 heures");

//            var carteImportService = scope.ServiceProvider.GetRequiredService<CarteImportService>();
//            var prixImportService = scope.ServiceProvider.GetRequiredService<PrixImportService>();
//            _logger.LogInformation("✅ Services d'importation récupérés");

//            try
//            {
//                _logger.LogInformation("═══════════════════════════════════════════════════════");
//                _logger.LogInformation("📥 ÉTAPE 1/4: Téléchargement des fichiers JSON MTGJSON");
//                _logger.LogInformation("═══════════════════════════════════════════════════════");

//                // Téléchargement AllPrintings
//                _logger.LogInformation("📥 Téléchargement AllPrintings.json depuis: {0}", AllPrintingsUrl);
//                var startDownloadPrintings = DateTime.Now;
//                using var streamPrintings = await http.GetStreamAsync(AllPrintingsUrl);
//                var downloadPrintingsTime = DateTime.Now - startDownloadPrintings;
//                _logger.LogInformation("✅ AllPrintings.json téléchargé en {0}", downloadPrintingsTime);

//                // Import cartes
//                _logger.LogInformation("═══════════════════════════════════════════════════════");
//                _logger.LogInformation("⚙️ ÉTAPE 2/4: Importation des cartes");
//                _logger.LogInformation("═══════════════════════════════════════════════════════");
//                var startImportCartes = DateTime.Now;
//                var (tempsCartes, nbCartes) = await carteImportService.ImportCartesFromJsonAsync(streamPrintings);
//                var totalTimeCartes = DateTime.Now - startImportCartes;

//                if (tempsCartes != null)
//                {
//                    _logger.LogInformation("✅ {0} cartes importées en {1} (temps total: {2})", nbCartes, tempsCartes, totalTimeCartes);
//                }
//                else
//                {
//                    _logger.LogWarning("❌ Importation des cartes échouée après {0}", totalTimeCartes);
//                }

//                // Téléchargement AllPricesToday
//                _logger.LogInformation("═══════════════════════════════════════════════════════");
//                _logger.LogInformation("📥 ÉTAPE 3/4: Téléchargement des prix");
//                _logger.LogInformation("═══════════════════════════════════════════════════════");
//                _logger.LogInformation("📥 Téléchargement AllPricesToday.json depuis: {0}", AllPricesUrl);
//                var startDownloadPrix = DateTime.Now;
//                using var streamPrix = await http.GetStreamAsync(AllPricesUrl);
//                var downloadPrixTime = DateTime.Now - startDownloadPrix;
//                _logger.LogInformation("✅ AllPricesToday.json téléchargé en {0}", downloadPrixTime);

//                // Import prix
//                _logger.LogInformation("═══════════════════════════════════════════════════════");
//                _logger.LogInformation("💲 ÉTAPE 4/4: Importation des prix");
//                _logger.LogInformation("═══════════════════════════════════════════════════════");
//                var startImportPrix = DateTime.Now;
//                var tempsPrix = await prixImportService.ImportPrixFromJsonAsync(streamPrix);
//                var totalTimePrix = DateTime.Now - startImportPrix;

//                if (tempsPrix != null)
//                {
//                    _logger.LogInformation("✅ Import des prix terminé en {0} (temps total: {1})", tempsPrix, totalTimePrix);
//                }
//                else
//                {
//                    _logger.LogWarning("❌ Importation des prix échouée après {0}", totalTimePrix);
//                }

//                _logger.LogInformation("═══════════════════════════════════════════════════════");
//                _logger.LogInformation("🎉 IMPORTATION AUTOMATIQUE TERMINÉE AVEC SUCCÈS");
//                _logger.LogInformation("═══════════════════════════════════════════════════════");

//            }
//            catch (TaskCanceledException ex)
//            {
//                _logger.LogError(ex, "❌ TIMEOUT lors du téléchargement des fichiers MTGJSON.");
//                _logger.LogError("💡 Vérifiez votre connexion internet et la disponibilité de MTGJSON");
//            }
//            catch (HttpRequestException ex)
//            {
//                _logger.LogError(ex, "❌ ERREUR HTTP lors du téléchargement des fichiers MTGJSON.");
//                _logger.LogError("💡 Vérifiez que les URLs sont accessibles: {0} et {1}", AllPrintingsUrl, AllPricesUrl);
//            }
//            catch (Exception ex)
//            {
//                _logger.LogError(ex, "❌ ERREUR INATTENDUE lors de l'import automatique MTG.");
//                _logger.LogError("📋 Détails de l'erreur: {0}", ex.Message);
//                if (ex.InnerException != null)
//                {
//                    _logger.LogError("📋 Erreur interne: {0}", ex.InnerException.Message);
//                }
//            }
//        }
//    }
//}
