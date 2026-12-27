using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Fase de sistemas, al empezar la semana: los canales de MiTubo de la gente de tu vida. Si
    /// tienes la app, cada persona nueva de tu vida (desde los <see cref="MiTuboRules.AccountAge"/>
    /// años) tiene, una sola vez, la probabilidad de <see cref="MiTuboRules.ChannelChance"/> de
    /// tener canal, de la categoría que más le interesa. Quien tiene canal sube videos de vez en
    /// cuando (<see cref="MiTuboRules.UploadChance"/>) y cada video junta vistas, me gusta y
    /// comentarios durante <see cref="MiTuboRules.GrowWeeks"/> semanas, según sus suscriptores.
    /// Solo se mueve la gente de tu vida: el resto del mundo no sube nada que veas.
    /// </summary>
    public sealed class MiTuboSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.mitubo";

        private readonly ContentDatabase _content;

        public MiTuboSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Systems;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            if (!player.IsAlive || !MiTuboRules.HasApp(player) || !_content.MiTuboPeopleVideos.Any())
            {
                return;
            }

            GameRandom random = context.RandomFor(SystemId);
            MiTuboAccount account = player.MiTubo ??= new MiTuboAccount();
            MiTuboLiveRules.Settle(world, _content, player);
            MiTuboStudioRules.Grow(world, _content, player);
            foreach (Character person in MiTuboRules.People(world, player).OrderBy(p => p.Id))
            {
                if (!person.IsAlive)
                {
                    continue;
                }

                if (!account.Checked.Contains(person.Id) && person.AgeInYears(world.Date) >= MiTuboRules.AccountAge)
                {
                    account.Checked.Add(person.Id);
                    if (person.MiTuboChannel == null && random.Chance(MiTuboRules.ChannelChance(person.AgeInYears(world.Date))))
                    {
                        Open(world, _content, person, random);
                    }
                }

                if (person.MiTuboChannel == null)
                {
                    continue;
                }

                Grow(world, person.MiTuboChannel, random);
                if (random.Chance(MiTuboRules.UploadChance))
                {
                    Upload(world, _content, person, random);
                }
            }
        }

        /// <summary>Abre el canal de una persona, con sus primeros suscriptores y su primer video.</summary>
        public static MiTuboChannel Open(World world, ContentDatabase content, Character person, GameRandom random)
        {
            // Entre el mínimo y el máximo, repartidos para que casi todos los canales sean chicos.
            double share = Math.Pow(random.NextDouble(), 3);
            int subscribers = MiTuboRules.MinStartSubscribers + (int)Math.Round(share * (MiTuboRules.MaxStartSubscribers - MiTuboRules.MinStartSubscribers));
            var channel = new MiTuboChannel(MiTuboRules.PickCategory(content, person, random), world.Date, subscribers);
            person.MiTuboChannel = channel;
            Upload(world, content, person, random);
            return channel;
        }

        /// <summary>Sube un video nuevo de la categoría de su canal (uno que todavía no haya subido, si queda).</summary>
        public static MiTuboVideo? Upload(World world, ContentDatabase content, Character person, GameRandom random)
        {
            MiTuboChannel channel = person.MiTuboChannel ?? throw new InvalidOperationException("No tiene canal.");
            List<MiTuboPeopleVideoDefinition> options = content.MiTuboPeopleVideos.Where(v => v.Category == channel.CategoryId).ToList();
            if (options.Count == 0)
            {
                return null;
            }

            List<MiTuboPeopleVideoDefinition> fresh = options.Where(o => channel.Videos.All(v => v.TemplateId != o.Id)).ToList();
            MiTuboPeopleVideoDefinition template = random.Pick(fresh.Count > 0 ? fresh : options);
            int target = 10 + (int)Math.Round(channel.Subscribers * (0.2 + (1.3 * random.NextDouble())));
            var video = new MiTuboVideo(template.Id, world.Date, target);
            channel.Add(video);
            Grow(world, channel, random);
            return video;
        }

        /// <summary>Los videos de menos de <see cref="MiTuboRules.GrowWeeks"/> semanas juntan vistas, me gusta, comentarios y suscriptores.</summary>
        private static void Grow(World world, MiTuboChannel channel, GameRandom random)
        {
            foreach (MiTuboVideo video in channel.Videos)
            {
                int age = world.Date.WeeksSince(video.Date);
                if (age >= MiTuboRules.GrowWeeks || video.Views >= video.TargetViews)
                {
                    continue;
                }

                int step = Math.Max(1, (int)Math.Ceiling(video.TargetViews / (double)MiTuboRules.GrowWeeks));
                int added = Math.Min(step, video.TargetViews - video.Views);
                video.Views += added;
                video.Likes += Rounded(added * Between(random, MiTuboRules.MinLikeRate, MiTuboRules.MaxLikeRate), random);
                video.Comments += Rounded(added * Between(random, MiTuboRules.MinCommentRate, MiTuboRules.MaxCommentRate), random);
                channel.Subscribers += Rounded(added * MiTuboRules.SubscribersPerView, random);
            }
        }

        private static double Between(GameRandom random, double min, double max) => min + ((max - min) * random.NextDouble());

        /// <summary>Redondea al azar la parte con coma (0,3 sale 1 de cada 3 veces), para que un canal chico también reciba alguno.</summary>
        private static int Rounded(double value, GameRandom random)
        {
            int whole = (int)Math.Floor(value);
            return whole + (random.Chance(value - whole) ? 1 : 0);
        }
    }
}
