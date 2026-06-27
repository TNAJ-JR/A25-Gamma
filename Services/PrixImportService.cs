
using EFCore.BulkExtensions;
using Microsoft.EntityFrameworkCore;
using NuGet.Packaging;
using Projet.Data;
using Projet.Models.Carte;
using System.Diagnostics;
using System.Text.Json;

namespace Projet.Services
{
    public class PrixImportService
    {
        private readonly ApplicationDBContext _context;
        private double conversionUSDCAD;
        private BulkConfig bulkConfig;
        public PrixImportService(ApplicationDBContext context, IConfiguration configuration)
        {
            _context = context;
            conversionUSDCAD = configuration.GetValue<double>("ConversionUSDCAD");
            bulkConfig = new BulkConfig();
            bulkConfig.PropertiesToIncludeOnUpdate = new List<string>
            {
                nameof(ForeignData.PrixFoil),
                nameof(ForeignData.PrixNonFoil)
            };
            bulkConfig.BatchSize = 1000;
        }
        public async Task<TimeSpan?> ImportPrixFromJsonAsync(Stream jsonStream)
        {
            Stopwatch stopWatch = new Stopwatch();
            stopWatch.Start();
            try
            {

                //var cartesSelect = await _context.CarteJeux.AsNoTracking().Select(c => new { c.Id, c.UUID, c.EstFoil, c.Prix, c.DateDernierPrix }).ToListAsync();

                //AsNoTracking car nous utilisons bulkUpdate et le tracking n'est donc pas nécessaire
                var fdSelect = _context.ForeignData.AsNoTracking().Select(f => new
                {
                    f.Id, //Pour l'update
                    f.UUID,
                    f.CarteJeuId,
                    f.NumeroCarte
                    //Le ToListAsync est nécessaire pour faire le DistinctBy, ce qui est nécessaire pour faire le dictionnaire
                })/*.ToDictionary(f => (f.UUID, f.NumeroCarte), f => (f.Id, f.UUID, f.CarteJeuId, f.NumeroCarte));*/
                .ToListAsync().Result.DistinctBy(f => f.UUID).ToDictionary(f => f.UUID, StringComparer.OrdinalIgnoreCase);
                //.ToDictionary<var, (string, string)>(f => (f.UUID, f.NumeroCarte), StringComparer.OrdinalIgnoreCase);

                //Pour l'instant tcgplayer n'a que des prix pour la version anglaise, donc nous donnerons aux foreigns datas de toute les langues le même prix
                //PrixFoilAMettreExtra stocke tout les CarteJeuId ainsi que leur prix foil pour pouvoir les donner aux foreigns datas d'autres langues 
                Dictionary<(int CarteJeuId, string NumeroCarte), double> prixFoilAMettreExtra = new();
                Dictionary<(int CarteJeuId, string NumeroCarte), double> prixNonFoilAMettreExtra = new();
                //Deux dictionnaires plutôt que <int, (double, double)> car nous les attribuont séparément
                var nouveauxForeignDatas = new List<ForeignData>();

                using var jsonDocument = await JsonDocument.ParseAsync(jsonStream, new JsonDocumentOptions()
                {
                    AllowTrailingCommas = true,
                });

                var data = jsonDocument.RootElement.GetProperty("data");
                foreach (var fdJson in data.EnumerateObject())
                {
                    if (fdJson.NameEquals("meta"))
                    {
                        continue;
                    }
                    var uuid = fdJson.Name;
                    var infoFdJson = fdJson.Value;
                    if (!infoFdJson.TryGetProperty("paper", out var paper))
                        continue;
                    if (!paper.TryGetProperty("tcgplayer", out var tcgplayer))
                        continue;

                    var currency = tcgplayer.GetProperty("currency").GetString();

                    if (!tcgplayer.TryGetProperty("retail", out var retail))
                        continue;
                    if (retail.TryGetProperty("normal", out var normal))
                    {
                        //var match = fdSelect.FirstOrDefault(f => f.UUID.Equals(uuid));
                        var fd = fdSelect.TryGetValue(uuid, out var match);
                        //var match = fdSelect.FirstOrDefault(f => f.UUID.Equals(uuid));
                        if (match != null)
                        {

                            var prixInfo = normal.EnumerateObject();
                            prixInfo.MoveNext();
                            prixInfo.Current.Value.TryGetDouble(out var prix);
                            prix = Math.Round(prix * conversionUSDCAD, 2);
                            var nouveauForeignData = nouveauxForeignDatas.FirstOrDefault(f => f.Id == match.Id);
                            if (nouveauForeignData == null)
                            {
                                nouveauxForeignDatas.Add(new ForeignData
                                {
                                    Id = match.Id,
                                    PrixNonFoil = prix
                                });
                            }
                            else
                            {
                                nouveauForeignData.PrixNonFoil = prix;
                            }
                            prixNonFoilAMettreExtra.TryAdd((match.CarteJeuId, match.NumeroCarte), prix);
                        }
                    }
                    if (!retail.TryGetProperty("foil", out var foil))
                    {
                        //Puisque etched est un type de foil, nous le prenons si foil est vide
                        retail.TryGetProperty("etched", out foil);
                    }
                    if (foil.ValueKind != JsonValueKind.Undefined)
                    {
                        //var match = fdSelect.FirstOrDefault(f => f.UUID.Equals(uuid));
                        var fd = fdSelect.TryGetValue(uuid, out var match);
                        //var match = fdSelect.FirstOrDefault(f => f.UUID.Equals(uuid));
                        if (match != null)
                        {

                            var prixInfo = foil.EnumerateObject();
                            prixInfo.MoveNext();
                            prixInfo.Current.Value.TryGetDouble(out var prix);
                            prix = Math.Round(prix * conversionUSDCAD, 2);
                            var nouveauForeignData = nouveauxForeignDatas.FirstOrDefault(f => f.Id == match.Id);
                            if (nouveauForeignData == null)
                            {
                                nouveauxForeignDatas.Add(new ForeignData
                                {
                                    Id = match.Id,
                                    PrixFoil = prix
                                });
                            }
                            else
                            {
                                nouveauForeignData.PrixFoil = prix;
                            }
                            prixFoilAMettreExtra.TryAdd((match.CarteJeuId, match.NumeroCarte), prix);
                        }
                    }
                    if (nouveauxForeignDatas.Count > 500000)
                    {
                        await _context.BulkUpdateAsync(nouveauxForeignDatas, bulkConfig);
                        var uuidsAModifier = prixFoilAMettreExtra.Keys.Select(k => k.CarteJeuId)
                        .Union(prixNonFoilAMettreExtra.Keys.Select(k => k.CarteJeuId))
                        .ToList();
                        var fdAModifier = await _context.ForeignData.AsNoTracking().Where(fd => uuidsAModifier.Contains(fd.CarteJeuId))
                            //Si nous utilisons select nous ne pouvons les propriétés deviennent ReadOnly
                            //.Select(f => new
                            //{
                            //    f.Id,
                            //    f.UUID,
                            //    f.NumeroCarte,
                            //    f.PrixFoil,
                            //    f.ANonFoil,
                            //    f.AFoil,
                            //    f.PrixNonFoil
                            //})
                            .ToListAsync();
                        foreach (var fd in fdAModifier)
                        {
                            if (prixFoilAMettreExtra.TryGetValue((fd.CarteJeuId, fd.NumeroCarte), out var prixFoil))
                            {
                                fd.PrixFoil = prixFoil;
                            }
                            if (prixNonFoilAMettreExtra.TryGetValue((fd.CarteJeuId, fd.NumeroCarte), out var prixNonFoil))
                            {
                                fd.PrixNonFoil = prixFoil;
                            }
                        }
                        await _context.BulkUpdateAsync(fdAModifier, bulkConfig);
                    }
                    //if (serieJson.TryGetProperty("isOnlineOnly", out var isOnlineOnly) && isOnlineOnly.GetBoolean() == true)
                    //    continue;
                    //var set = serieJson.Deserialize<Set>();
                    //if (set == null) continue;

                }
                if (nouveauxForeignDatas.Count > 0)
                {
                    await _context.BulkUpdateAsync(nouveauxForeignDatas, bulkConfig);
                    HashSet<int> idAModifier = new();
                    idAModifier.AddRange(prixNonFoilAMettreExtra.Keys.Select(k => k.CarteJeuId));
                    idAModifier.AddRange(prixFoilAMettreExtra.Keys.Select(k => k.CarteJeuId));
                    //prixFoilAMettreExtra.Keys.Select(k => k.CarteJeuId)
                    //.Union(prixNonFoilAMettreExtra.Keys.Select(k => k.CarteJeuId))
                    //.ToList();
                    var fdAModifier = await _context.ForeignData.AsNoTracking().Where(f => idAModifier.Contains(f.CarteJeuId)).ToListAsync();
                    //Si nous utilisons select nous ne pouvons les propriétés deviennent ReadOnly
                    //.Select(f => new
                    //{
                    //    f.Id,
                    //    f.UUID,
                    //    f.NumeroCarte,
                    //    f.PrixFoil,
                    //    f.ANonFoil,
                    //    f.AFoil,
                    //    f.PrixNonFoil
                    //})
                    foreach (var fd in fdAModifier)
                    {
                        if (prixFoilAMettreExtra.TryGetValue((fd.CarteJeuId, fd.NumeroCarte), out var prixFoil))
                        {
                            fd.PrixFoil = prixFoil;
                        }
                        if (prixNonFoilAMettreExtra.TryGetValue((fd.CarteJeuId, fd.NumeroCarte), out var prixNonFoil))
                        {
                            fd.PrixNonFoil = prixFoil;
                        }
                    }
                    await _context.BulkUpdateAsync(fdAModifier, bulkConfig);
                }
                stopWatch.Stop();
                return stopWatch.Elapsed;
            }
            catch (Exception ex)
            {
                stopWatch.Stop();
                Console.WriteLine(ex);
                return null;//Le temps null indique qu'il y a eu un problème
            }
        }
    }
}
