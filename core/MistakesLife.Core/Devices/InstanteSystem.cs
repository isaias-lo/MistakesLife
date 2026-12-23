using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Fase de sistemas, al empezar la semana: Instante, la app de fotos. A quien tiene la app:
    /// <list type="bullet">
    /// <item>lo que le pasó (una línea de su diario que escucha una foto de packs/*/instante/) le
    /// deja una foto lista para subir. Él decide si la sube, con qué texto y quién la ve
    /// (<see cref="Publish"/>); si no la sube en <see cref="OfferWeeks"/> semanas, se olvida;</item>
    /// <item>sus fotos reciben me gusta de las personas reales de su vida durante
    /// <see cref="LikeWeeks"/> semanas: más probable de quien más lo quiere, nunca de quien le
    /// tiene mucho rencor. Si la foto es solo para su gente, solo la ven su familia, su pareja
    /// y sus amigos; si la ven "Todos", también sus colegas, su jefatura, sus compañeros, sus
    /// vecinos y sus ex.</item>
    /// </list>
    /// Nada se inventa: no hay seguidores desconocidos ni números que crecen solos.
    /// </summary>
    public sealed class InstanteSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.instante";

        /// <summary>La app que hay que tener en el celular.</summary>
        public const string AppId = "app.instante";

        /// <summary>
        /// Edad desde la que se puede tener cuenta: las apps de fotos piden 13 años en sus
        /// condiciones (la ley COPPA de Estados Unidos, que siguen en todo el mundo).
        /// </summary>
        public const int MinAge = 13;

        /// <summary>Semanas que una foto espera a que el jugador decida si la sube.</summary>
        public const int OfferWeeks = 4;

        /// <summary>Semanas en que una foto recién subida recibe me gusta (después ya nadie la ve en su inicio).</summary>
        public const int LikeWeeks = 2;

        /// <summary>Probabilidad por semana de que alguien que te quiere al máximo le dé me gusta (se multiplica por su cariño / 100).</summary>
        public const double LikeChance = 0.5;

        /// <summary>Desde este rencor, esa persona no te da me gusta aunque vea la foto.</summary>
        public const int MaxResentmentToLike = 50;

        /// <summary>
        /// Cuántas empresas revisan las redes de quien postula: el 70 % (encuesta de CareerBuilder y
        /// The Harris Poll, 2018, 1.012 encargados de contratar en EE. UU.; no hay dato de Chile).
        /// </summary>
        public const double EmployersWhoCheck = 0.70;

        /// <summary>
        /// De las empresas que revisan, el 57 % encontró algo que la hizo no contratar (la misma encuesta).
        /// </summary>
        public const double EmployersWhoReject = 0.57;

        /// <summary>
        /// Cuánto baja la probabilidad de que te llamen si tu huella tiene fotos que pesan: de cada
        /// 100 empresas, 70 revisan y 57 % de esas descarta, así que llaman 60 de cada 100 que habrían llamado.
        /// </summary>
        public static double HiringFactor(ContentDatabase content, Character character) =>
            Footprint(content, character).Count > 0 ? 1 - (EmployersWhoCheck * EmployersWhoReject) : 1;

        /// <summary>Quienes ven una foto que es solo para tu gente.</summary>
        public static readonly string[] CloseRoles = { "madre", "padre", "pareja", "hijo", "amigo" };

        /// <summary>Quienes además ven una foto para "Todos".</summary>
        public static readonly string[] PublicRoles = { "colega", "equipo", "jefe", "companero", "vecino", "ex" };

        private readonly ContentDatabase _content;

        public InstanteSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            GameRandom random = context.RandomFor(SystemId);
            foreach (Character character in world.Characters.Where(c => c.IsAlive).OrderBy(c => c.Id))
            {
                if (character.Phone == null || !character.Phone.Has(AppId) || character.AgeInYears(world.Date) < MinAge)
                {
                    if (character.Instante != null)
                    {
                        // Sin la app no hay fotos por subir; al volver, no aparecen las de antes.
                        character.Instante.JournalCursor = world.Journal.Count;
                    }

                    continue;
                }

                character.Instante ??= new InstantAccount(world.Journal.Count);
                ForgetOldOffers(world, character.Instante);
                if (character.HasFlag(AppStoreRules.NoPhotosFlag(AppId)))
                {
                    // Le negó las fotos a la app (Vitrina parte 3, idea 5): no puede subir ninguna.
                    character.Instante.JournalCursor = world.Journal.Count;
                }
                else
                {
                    OfferForJournal(world, _content, character);
                }

                Like(world, character, random);
            }
        }

        /// <summary>
        /// El jugador sube la foto número <paramref name="offerIndex"/> de las que tiene por subir,
        /// con el texto número <paramref name="captionIndex"/> (o -1, sin texto), para "Todos" o
        /// solo para su gente.
        /// </summary>
        public static InstantPost Publish(World world, Character character, int offerIndex, int captionIndex, bool isPublic)
        {
            InstantAccount account = character.Instante ?? throw new InvalidOperationException("El jugador no tiene Instante.");
            if (offerIndex < 0 || offerIndex >= account.Offers.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(offerIndex), $"No hay foto por subir número {offerIndex}.");
            }

            if (captionIndex < -1 || captionIndex >= InstantPhotoDefinition.Captions)
            {
                throw new ArgumentOutOfRangeException(nameof(captionIndex), $"Las fotos tienen {InstantPhotoDefinition.Captions} textos (o -1, sin texto).");
            }

            InstantOffer offer = account.Offers[offerIndex];
            account.RemoveOffer(offer);
            var post = new InstantPost(offer.PhotoId, world.Date, captionIndex, isPublic);
            account.Add(post);
            return post;
        }

        /// <summary>
        /// Sube una foto que no estaba en la lista por subir (la de la noche, que se decide en su
        /// momento): con el primer texto, para "Todos" o solo para su gente.
        /// </summary>
        public static InstantPost Post(World world, Character character, string photoId, bool isPublic)
        {
            InstantAccount account = character.Instante ??= new InstantAccount(world.Journal.Count);
            var post = new InstantPost(photoId, world.Date, 0, isPublic);
            account.Add(post);
            return post;
        }

        /// <summary>El jugador decide no subir esa foto.</summary>
        public static void Skip(Character character, int offerIndex)
        {
            InstantAccount account = character.Instante ?? throw new InvalidOperationException("El jugador no tiene Instante.");
            if (offerIndex < 0 || offerIndex >= account.Offers.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(offerIndex), $"No hay foto por subir número {offerIndex}.");
            }

            account.RemoveOffer(account.Offers[offerIndex]);
        }

        /// <summary>El jugador archiva una de sus fotos: ya no la ve nadie más (los me gusta que tuvo, quedan).</summary>
        public static void Archive(Character character, int postIndex)
        {
            InstantAccount account = character.Instante ?? throw new InvalidOperationException("El jugador no tiene Instante.");
            if (postIndex < 0 || postIndex >= account.Posts.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(postIndex), $"No hay foto número {postIndex}.");
            }

            account.Posts[postIndex].Archived = true;
        }

        /// <summary>El jugador cambia quién ve una de sus fotos.</summary>
        public static void SetPublic(Character character, int postIndex, bool isPublic)
        {
            InstantAccount account = character.Instante ?? throw new InvalidOperationException("El jugador no tiene Instante.");
            if (postIndex < 0 || postIndex >= account.Posts.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(postIndex), $"No hay foto número {postIndex}.");
            }

            account.Posts[postIndex].IsPublic = isPublic;
        }

        /// <summary>El jugador vio sus avisos: los me gusta de hasta ahora ya no son nuevos.</summary>
        public static void SeeLikes(Character character)
        {
            if (character.Instante != null)
            {
                character.Instante.LikesSeen = character.Instante.TotalLikes;
            }
        }

        /// <summary>
        /// Las fotos que una empresa vería con malos ojos si revisa tus redes antes de contratarte:
        /// las que "pesan en una entrevista", que ven "Todos" y que no archivaste.
        /// </summary>
        public static IReadOnlyList<InstantPost> Footprint(ContentDatabase content, Character character) =>
            character.Instante == null
                ? (IReadOnlyList<InstantPost>)Array.Empty<InstantPost>()
                : character.Instante.Posts
                    .Where(p => p.IsPublic && !p.Archived && content.InstantPhoto(p.PhotoId)?.WeighsOnHiring == true)
                    .ToList();

        /// <summary>Quiénes ven una foto: tu gente si es solo para ellos; si es para "Todos", también los demás.</summary>
        public static IReadOnlyList<Character> Viewers(World world, Character character, bool isPublic)
        {
            var people = new List<Character>();
            foreach (string role in isPublic ? CloseRoles.Concat(PublicRoles) : CloseRoles)
            {
                foreach (Character person in ChatSystem.PeopleAs(world, character, role, MinAge))
                {
                    if (!people.Contains(person))
                    {
                        people.Add(person);
                    }
                }
            }

            return people;
        }

        private static void ForgetOldOffers(World world, InstantAccount account)
        {
            foreach (InstantOffer old in account.Offers.Where(o => world.Date.WeeksSince(o.Date) >= OfferWeeks).ToList())
            {
                account.RemoveOffer(old);
            }
        }

        private static void OfferForJournal(World world, ContentDatabase content, Character character)
        {
            InstantAccount account = character.Instante!;
            IReadOnlyList<JournalEntry> journal = world.Journal;
            for (int i = Math.Min(account.JournalCursor, journal.Count); i < journal.Count; i++)
            {
                JournalEntry entry = journal[i];
                if (entry.CharacterId != character.Id)
                {
                    continue;
                }

                foreach (InstantPhotoDefinition photo in content.InstantPhotosForJournal(entry.TextKey))
                {
                    account.Offer(new InstantOffer(photo.Id, entry.Date));
                }
            }

            account.JournalCursor = journal.Count;
        }

        private static void Like(World world, Character character, GameRandom random)
        {
            foreach (InstantPost post in character.Instante!.Posts)
            {
                if (post.Archived || world.Date.WeeksSince(post.Date) >= LikeWeeks)
                {
                    continue;
                }

                foreach (Character person in Viewers(world, character, post.IsPublic).OrderBy(p => p.Id))
                {
                    if (post.LikedBy(person.Id))
                    {
                        continue;
                    }

                    Relationship feelings = RelationshipRules.Feelings(world, person, character);
                    if (feelings.Resentment >= MaxResentmentToLike)
                    {
                        continue;
                    }

                    if (random.Chance(LikeChance * feelings.Affection / Relationship.Max))
                    {
                        post.Add(new InstantLike(person.Id, world.Date));
                    }
                }
            }
        }
    }
}
