using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models.Carte;
using Projet.Models.Carte.DTO;
using System.Diagnostics;
using System.Text.Json;
using Type = Projet.Models.Carte.Type;//Pour ne pas avoir à préciser à chaque fois

namespace Projet.Services
{
    public class CarteImportService
    {
        private readonly ApplicationDBContext _context;

        private Dictionary<string, Artiste> artistes = new();
        private Dictionary<string, Langue> langues = new();
        private Dictionary<string, Condition> conditions = new();
        private Dictionary<string, Serie> series = new();
        private Dictionary<string, Type> types = new();
        private Dictionary<string, SousType> sousTypes = new();
        private Dictionary<string, SuperType> superTypes = new();
        private Dictionary<string, Rarete> raretes = new();
        private Dictionary<string, ForeignData> foreignDatas = new();
        private HashSet<ForeignData> newForeignDatas = new();
        private HashSet<CarteJeu> newCartes = new();
        //private HashSet<string> existingUuids = new();
        private Dictionary<string, CarteJeu> cartes = new();//UUID, CarteJeu
        public CarteImportService(ApplicationDBContext context)
        {
            _context = context;
        }
        public async Task<(TimeSpan?, int)> ImportCartesFromJsonAsync(Stream jsonStream)
        {
            Stopwatch stopWatch = new Stopwatch();
            stopWatch.Start();
            int cartesAjoutees = 0;

            try
            {
                using var jsonDocument = await JsonDocument.ParseAsync(jsonStream, new JsonDocumentOptions()
                {
                    AllowTrailingCommas = true,
                });
                //existingUuids = _context.CarteJeux.AsNoTracking().Select(c => c.UUID).ToHashSet(StringComparer.OrdinalIgnoreCase);
                //Les données dans des listes pour éviter les requêtes répétées
                artistes = await _context.Artistes.ToDictionaryAsync(l => l.Nom, StringComparer.OrdinalIgnoreCase);
                langues = await _context.Langues.ToDictionaryAsync(l => l.Nom, StringComparer.OrdinalIgnoreCase);
                conditions = await _context.Conditions.ToDictionaryAsync(l => l.Nom, StringComparer.OrdinalIgnoreCase);
                series = await _context.Series.ToDictionaryAsync(l => l.Acronyme, StringComparer.OrdinalIgnoreCase);
                types = await _context.Types.ToDictionaryAsync(l => l.Nom, StringComparer.OrdinalIgnoreCase);
                sousTypes = await _context.SousTypes.ToDictionaryAsync(l => l.Nom, StringComparer.OrdinalIgnoreCase);
                superTypes = await _context.SuperTypes.ToDictionaryAsync(l => l.Nom, StringComparer.OrdinalIgnoreCase);
                raretes = await _context.Raretes.ToDictionaryAsync(l => l.Nom, StringComparer.OrdinalIgnoreCase);
                foreignDatas = _context.ForeignData.ToListAsync().Result.DistinctBy(f => f.UUID).ToDictionary(f => f.UUID, StringComparer.OrdinalIgnoreCase);
                cartes = await _context.CarteJeux.ToDictionaryAsync(c => c.UUID, StringComparer.OrdinalIgnoreCase);

                List<CarteJeu> insertedCartes = new List<CarteJeu>();
                var data = jsonDocument.RootElement.GetProperty("data");
                Set? set;
                foreach (var serieElement in data.EnumerateObject())
                {
                    if (serieElement.NameEquals("baseSetSize"))
                    {
                        set = data.Deserialize<Set>();//Si baseSetSize est présent, c'est le fichier d'une seule série, donc data est la série complète
                        if (set != null)
                        {
                            AjouterSet(set, set.code);
                        }
                        break;
                    }
                    if (serieElement.NameEquals("meta"))
                    {
                        continue;
                    }
                    var acronyme = serieElement.Name;
                    var serieJson = serieElement.Value;

                    serieJson.TryGetProperty("isOnlineOnly", out var isOnlineOnly);
                    if (isOnlineOnly.GetBoolean() == true)
                        continue;
                    set = serieJson.Deserialize<Set>();
                    if (set == null)
                        continue;
                    AjouterSet(set, acronyme);
                    //if (cartes.Count > 20000)//Pour éviter de manquer de mémoire
                    //{
                    //    //Faire plusieurs SaveChangesAsync ralentit, mais nous ne voulons pas utiliser trop de mémoire pour une seule requête
                    //    await _context.SaveChangesAsync();
                    //    cartes.Clear();

                    //}
                }
                if (cartes.Count > 0)
                {
                    _context.CarteJeux.AddRange(newCartes);
                    _context.ForeignData.AddRange(newForeignDatas);
                    cartesAjoutees = await _context.SaveChangesAsync();
                }
                stopWatch.Stop();
                return (stopWatch.Elapsed, cartesAjoutees);
            }
            catch (Exception e)
            {
                stopWatch.Stop();
                Console.WriteLine(e.Message);
                return (null, 0);//Le temps null indique qu'il y a eu un problème
            }
        }
        public void AjouterSet(Set set, string acronyme)
        {
            var nom = set.block != null ? set.block + " - " + set.name : set.name;
            var date = set.releaseDate;
            if (!series.TryGetValue(acronyme, out var serie))
            {
                serie = new Serie()
                {
                    Acronyme = acronyme,
                    Nom = nom,
                    DateSortie = date
                };
                series.Add(serie.Acronyme, serie);
            }
            if (set.cards != null)
            {
                foreach (var card in set.cards)
                {
                    if (card == null) continue;
                    if (!card.availability.Contains("paper")) continue;
                    if (cartes.ContainsKey(card.uuid)) continue;
                    bool dejaAjoute = false;
                    foreach (var variation in card.variations ?? Array.Empty<string>())
                    {

                        if (cartes.TryGetValue(variation, out var carte))
                        {

                            AjoutForeignDatas(card, carte);
                            dejaAjoute = true;
                            break;//Nous n'avons pas besoin de voir les autres variations
                        }
                    }
                    if (!dejaAjoute)
                    {
                        CarteJeu carteNew = CreerCarte(card);
                        carteNew.Serie = serie;
                        carteNew.SerieId = serie.Id;
                        cartes.Add(card.uuid, carteNew);
                        newCartes.Add(carteNew);
                        AjoutForeignDatas(card, carteNew);
                        //carteJeux.Add(carteNew.UUID, carteNew);
                    }


                }
            }
        }
        public CarteJeu CreerCarte(Card card)
        {
            int.TryParse(card.power, out var force);
            int.TryParse(card.toughness, out var resistance);
            int.TryParse(card.loyalty, out var loyaute);
            int.TryParse(card.number, out var numero);
            string nom = card.name;
            string description = card.text ?? string.Empty;
            string? typeComplet = card.type;//Pour l'affichage
            string urlImageCarte = "";

            if (card.identifiers?.scryfallId != null)
            {
                urlImageCarte = $"https://cards.scryfall.io/large/front/" +
                    $"{card.identifiers.scryfallId[0]}/{card.identifiers.scryfallId[1]}/{card.identifiers.scryfallId}.jpg";
            }
            else if (card.identifiers?.multiverseId != null)
            {
                urlImageCarte = $"https://gatherer.wizards.com/Handlers/Image.aspx?multiverseid={card.identifiers.multiverseId}";
            }

            if (!artistes.TryGetValue(card.artist ?? "", out var artiste))
            {
                artiste = new Artiste { Nom = card.artist ?? string.Empty };
                //artistes[card.artist] = artiste;
                artistes.Add(artiste.Nom, artiste);
            }

            if (!conditions.TryGetValue("Near Mint", out var condition))//Il faut assumer que chaque card sont dans l'état "Near Mint"
            {
                condition = new Condition { Nom = "Near Mint" };
                //conditions["Near Mint"] = condition;
                conditions.Add(condition.Nom, condition);
            }

            if (!raretes.TryGetValue(card.rarity, out var rarete))
            {
                rarete = new Rarete { Nom = card.rarity };
                //raretes[card.rarity] = rarete;
                raretes.Add(rarete.Nom, rarete);
            }
            List<Type> typesDuneCarte = new List<Type>();
            foreach (var typeName in card.types ?? Array.Empty<string>())//Array.Empty pour éviter de faire planter si types est null
            {
                if (!types.TryGetValue(typeName, out var type))
                {
                    type = new Type { Nom = typeName };
                    types.Add(type.Nom, type);
                }
                typesDuneCarte.Add(type);
            }
            List<SousType> sousTypesDuneCarte = new List<SousType>();
            foreach (var sousTypeName in card.subtypes ?? Array.Empty<string>())
            {
                var name = sousTypeName.ToString();
                if (name == null)
                    continue;
                if (!sousTypes.TryGetValue(name, out var sousType))
                {
                    sousType = new SousType { Nom = name };
                    sousTypes.Add(name, sousType);
                }
                sousTypesDuneCarte.Add(sousType);
            }
            List<SuperType> superTypesDuneCarte = new List<SuperType>();
            foreach (var superTypeName in card.supertypes ?? Array.Empty<string>())
            {
                var name = superTypeName.ToString();
                if (name == null)
                    continue;
                if (!superTypes.TryGetValue(name, out var superType))
                {
                    superType = new SuperType { Nom = name };
                    superTypes.Add(name, superType);
                }
                superTypesDuneCarte.Add(superType);
            }
            if (!langues.TryGetValue(card.language, out var langue))
            {
                langue = new Langue { Nom = card.language };
                langues.Add(card.language, langue);
            }
            foreach (var fd in card.foreignData ?? Array.Empty<Foreigndata>())
            {

                // Si c’est la version française, on la préfère comme langue principale
                if (fd.language == "French")
                {
                    string urlImage = "";
                    if (fd.identifiers?.scryfallId != null)
                    {
                        urlImage = $"https://cards.scryfall.io/large/front/" +
                            $"{fd.identifiers.scryfallId[0]}/{fd.identifiers.scryfallId[1]}/{fd.identifiers.scryfallId}.jpg";
                    }
                    else if (fd.identifiers?.multiverseId != null)
                    {
                        urlImage = $"https://gatherer.wizards.com/Handlers/Image.aspx?multiverseid={fd.identifiers.multiverseId}";
                    }

                    if (!langues.TryGetValue(fd.language, out var langueFd))
                    {
                        langueFd = new Langue { Nom = fd.language };
                        langues.Add(fd.language, langueFd);
                    }

                    nom = fd.name;
                    description = string.IsNullOrWhiteSpace(fd.text) ? description : fd.text;
                    typeComplet = fd.type;
                    urlImageCarte = urlImage;
                    langue = langueFd;
                }
            }


            return new CarteJeu
            {
                UUID = card.uuid,
                Nom = nom,
                Description = description,
                Couleurs = card.colors != null ? string.Concat(card.colors).ToCharArray() : Array.Empty<char>(),
                Force = force,
                Resistance = resistance,
                Loyaute = loyaute,
                Artiste = artiste,
                ArtisteId = artiste.Id,
                Langue = langue!,//Nous savons qu'ils ne sont pas null car AjoutForeignDatas les crée si besoin
                LangueId = langue!.Id,
                TypeComplet = typeComplet ?? "",
                Types = typesDuneCarte,
                SuperTypes = superTypesDuneCarte,
                SousTypes = sousTypesDuneCarte,
                Rarete = rarete,
                RareteId = rarete.Id,
                CoutsMana = card.manaCost,
                CoutManaNormalise = (int)(card.manaValue),
                UrlImage = urlImageCarte
            };
        }

        public void AjoutForeignDatas(Card card, CarteJeu carteJeu)
        {
            if (!foreignDatas.ContainsKey(card.uuid))
            {
                string urlImageCarte = "";
                //Ajout de la langue principale si elle n'existe pas déjà
                if (!langues.TryGetValue(card.language, out var langue))
                {
                    langue = new Langue { Nom = card.language };
                    langues.Add(card.language, langue);
                }
                if (card.identifiers?.scryfallId != null)
                {
                    urlImageCarte = $"https://cards.scryfall.io/large/front/" +
                        $"{card.identifiers.scryfallId[0]}/{card.identifiers.scryfallId[1]}/{card.identifiers.scryfallId}.jpg";
                }
                else if (card.identifiers?.multiverseId != null)
                {
                    urlImageCarte = $"https://gatherer.wizards.com/Handlers/Image.aspx?multiverseid={card.identifiers.multiverseId}";
                }

                ForeignData foreignData = new ForeignData
                {
                    NomCarte = card.name,
                    TexteCarte = card.text,
                    TypeComplet = card.type,
                    UrlImage = urlImageCarte,
                    Langue = langue,//Pas besoin de langueId = langue.Id
                    MaxClientNonFoil = 4,
                    MaxClientFoil = 4,
                    UUID = card.uuid,
                    AFoil = card.hasFoil,
                    ANonFoil = card.hasNonFoil,
                    NumeroCarte = card.number,
                    CarteJeu = carteJeu
                };
                //Ajout de la langue principale comme ForeignData
                foreignDatas.TryAdd(card.uuid, foreignData);
                newForeignDatas.Add(foreignData);
            }


            foreach (var fd in card.foreignData ?? Array.Empty<Foreigndata>())
            {
                if (foreignDatas.ContainsKey(fd.uuid))
                {
                    continue;//Le foreignData existe déjà
                }
                string urlImage = "";
                if (fd.identifiers?.scryfallId != null)
                {
                    urlImage = $"https://cards.scryfall.io/large/front/" +
                        $"{fd.identifiers.scryfallId[0]}/{fd.identifiers.scryfallId[1]}/{fd.identifiers.scryfallId}.jpg";
                }
                else if (fd.identifiers?.multiverseId != null)
                {
                    urlImage = $"https://gatherer.wizards.com/Handlers/Image.aspx?multiverseid={fd.identifiers.multiverseId}";
                }

                if (!langues.TryGetValue(fd.language, out var langueFd))
                {
                    langueFd = new Langue { Nom = fd.language };
                    langues.Add(fd.language, langueFd);
                }
                ForeignData foreignData = new ForeignData
                {
                    NomCarte = fd.name,
                    TexteCarte = fd.text,
                    TypeComplet = fd.type,
                    UrlImage = urlImage,
                    Langue = langueFd,
                    AFoil = card.hasFoil,
                    ANonFoil = card.hasNonFoil,
                    UUID = fd.uuid,
                    MaxClientFoil = 4, // Le client a demandé 4 par défaut
                    MaxClientNonFoil = 4,
                    NumeroCarte = card.number,
                    CarteJeu = carteJeu
                };
                if (foreignDatas.TryAdd(fd.uuid, foreignData))
                {
                    newForeignDatas.Add(foreignData);
                }


            }
            //foreignDatas.AddRange(foreignDataList.ToDictionary(fd => fd.UUID, StringComparer.OrdinalIgnoreCase));
            //foreignDatas.AddRange(foreignDataList);
        }
    }
}
