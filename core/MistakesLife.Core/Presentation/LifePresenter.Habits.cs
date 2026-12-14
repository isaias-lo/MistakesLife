using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Lo que se ve de tu costumbre fuera del capítulo (ideas 38, 41 y 44 de Vida ágil, aprobadas por
    /// Isaias el 10-12-2026): tu año por costumbre, la racha con cada persona y el resumen que baja.
    /// Todo sale de lo que ya decidió la costumbre (EventRecord.ByHabit): nada nuevo se guarda.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas personas lista "Tu año por costumbre".</summary>
        public const int HabitYearPeople = 3;

        /// <summary>Desde cuántas veces seguidas se muestra la racha de la costumbre con alguien.</summary>
        public const int HabitStreakMin = 2;

        /// <summary>
        /// Hasta cuántas semanas atrás puede ser la última vez para que la racha siga viva: lo que tu
        /// costumbre hacía de niño con alguien ya no es tu costumbre de hoy.
        /// </summary>
        public const int HabitStreakRecentWeeks = 2 * GameDate.WeeksPerYear;

        /// <summary>
        /// Cuánto tiene que alejarse un rasgo del medio (50) para decir que pesó (idea 40): con menos,
        /// la costumbre decidió casi pareja y no se nombra ningún rasgo.
        /// </summary>
        public const int HabitTraitMargin = 15;

        // Los cinco rasgos como se llaman en el lenguaje de los paquetes, con su valor en el jugador.
        private static readonly (string Name, Func<Personality, int> Value)[] HabitTraits =
        {
            ("apertura", p => p.Openness),
            ("responsabilidad", p => p.Conscientiousness),
            ("extraversion", p => p.Extraversion),
            ("amabilidad", p => p.Agreeableness),
            ("neuroticismo", p => p.Neuroticism),
        };

        /// <summary>
        /// El rasgo que pesó en una decisión de la costumbre (idea 40, de Crusader Kings): de los rasgos
        /// que nombra la tendencia de la opción elegida, el que más empujó hacia ella (más lejos del medio,
        /// en la dirección en que la tendencia lo cuenta: "100 - jugador.amabilidad" empuja con amabilidad
        /// baja). Devuelve la clave de su frase ("ui.costumbre.rasgo.amabilidad.alto") o null si ninguno
        /// pasa de <see cref="HabitTraitMargin"/>. Los rasgos siguen sin número: se descubren por frases.
        /// </summary>
        public string? HabitTraitKey(EventOptionDefinition option)
        {
            if (string.IsNullOrWhiteSpace(option.Tendency))
            {
                return null;
            }

            Personality personality = Session.World.Player.Personality;
            string? best = null;
            int bestPush = HabitTraitMargin - 1;
            foreach ((string name, Func<Personality, int> value) in HabitTraits)
            {
                foreach (Match match in Regex.Matches(option.Tendency!, @"(\d+\s*-\s*)?jugador\." + name + @"\b"))
                {
                    bool against = match.Groups[1].Success;
                    int push = (value(personality) - 50) * (against ? -1 : 1);
                    if (push > bestPush)
                    {
                        bestPush = push;
                        best = "ui.costumbre.rasgo." + name + "." + ((value(personality) >= 50) ? "alto" : "bajo");
                    }
                }
            }

            return best;
        }

        /// <summary>
        /// La costumbre en 3D (idea 43, del libre albedrío de Los Sims, aprobada por Isaias el 10-12-2026):
        /// la foto de lo que más hizo tu costumbre ese año, en el lugar donde pasa y con quien estaba, con
        /// la edad que tenían. Si lo que más repitió no tiene un lugar que se pueda armar (la sala de
        /// clases), prueba lo siguiente; null si nada se puede mostrar (no se inventa una foto).
        /// </summary>
        public YearPhotoView? HabitPhoto(int year)
        {
            World world = Session.World;
            var groups = HabitRecords(new GameDate((year - 1) * GameDate.WeeksPerYear), new GameDate((year * GameDate.WeeksPerYear) - 1))
                .Where(r => r.Definition.Place != null)
                .GroupBy(r => (r.Record.EventId, r.Record.PersonId))
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Min(r => r.Record.Date.TotalWeeks));
            foreach (var group in groups)
            {
                Character? person = group.Key.PersonId.HasValue ? Find(group.Key.PersonId.Value) : null;
                MomentSceneView? scene = SceneOf(group.First().Definition.Place!, person, "ui.costumbre.foto");
                YearPhotoView? photo = scene == null ? null : PhotoOfScene(scene, year);
                if (photo != null)
                {
                    return photo;
                }
            }

            return null;
        }

        /// <summary>La frase del rasgo que pesó ("te cuesta decir que no"); vacía si ninguno pesó.</summary>
        private string HabitTrait(EventOptionDefinition option)
        {
            string? trait = HabitTraitKey(option);
            return trait == null ? string.Empty : T(trait);
        }

        // Hasta qué semana ya se avisó lo de la costumbre (null: todavía no se preguntó).
        private int? _habitNoticedWeek;

        /// <summary>
        /// Tu año por costumbre (idea 41): la tarjeta del año que terminó, solo en enero; null si la
        /// costumbre no decidió nada ese año.
        /// </summary>
        public HabitYearView? HabitYear()
        {
            GameDate today = Session.World.Date;
            return today.Month == 1 ? HabitYear(today.Year - 1) : null;
        }

        /// <summary>Tu año por costumbre de ese año; null si la costumbre no decidió nada.</summary>
        public HabitYearView? HabitYear(int year)
        {
            World world = Session.World;
            List<(EventRecord Record, EventDefinition Definition)> records = HabitRecords(
                new GameDate((year - 1) * GameDate.WeeksPerYear), new GameDate((year * GameDate.WeeksPerYear) - 1)).ToList();
            if (records.Count == 0)
            {
                return null;
            }

            List<HabitYearPersonView> people = records
                .GroupBy(r => r.Record.PersonId ?? world.PlayerId)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key)
                .Take(HabitYearPeople)
                .Select(g =>
                {
                    Character? person = g.Key == world.PlayerId ? null : Find(g.Key);
                    string name = person == null ? T("ui.costumbre.ano.solo") : Text("ui.costumbre.ano.con", person.FirstName);
                    return new HabitYearPersonView(g.Key, name, g.Count(), Times(g.Count()));
                })
                .ToList();

            // Lo que más repetiste: la misma opción del mismo momento, con la misma persona.
            var top = records
                .GroupBy(r => (r.Record.EventId, r.Record.ChosenOption!.Value, r.Record.PersonId))
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Min(r => r.Record.Date.TotalWeeks))
                .First();
            int topTimes = top.Count();
            string topChoice = topTimes < 2 ? string.Empty : ChoiceText(top.First().Record, top.First().Definition);

            int asLastTime = records.Count(r => RepeatsOwnChoice(r.Record));
            string? topTrait = records
                .Where(r => !RepeatsOwnChoice(r.Record))
                .Select(r => HabitTraitKey(r.Definition.Options[r.Record.ChosenOption!.Value]))
                .Where(k => k != null)
                .GroupBy(k => k!)
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => g.Key)
                .FirstOrDefault();
            return new HabitYearView(year, Text("ui.costumbre.ano.kicker", year), records.Count,
                T(records.Count == 1 ? "ui.costumbre.ano.total.uno" : "ui.costumbre.ano.total"),
                people, topChoice, topTimes < 2 ? string.Empty : Times(topTimes), asLastTime, records.Count - asLastTime)
            {
                TopTrait = topTrait == null ? string.Empty : Text("ui.costumbre.ano.rasgo", T(topTrait)),
            };
        }

        /// <summary>
        /// La racha de tu costumbre con esa persona (idea 38): lo que tu costumbre hizo con ella las
        /// últimas veces seguidas, si fueron al menos <see cref="HabitStreakMin"/> y la última fue hace poco
        /// (<see cref="HabitStreakRecentWeeks"/>). Se rompe cuando decides tú o la costumbre hace otra cosa.
        /// Null si no hay racha.
        /// </summary>
        public HabitStreakView? HabitStreak(int personId)
        {
            World world = Session.World;
            HabitStreakView? best = null;
            foreach (IGrouping<string, EventRecord> moment in world.EventHistory
                .Where(r => r.CharacterId == world.PlayerId && r.PersonId == personId && r.ChosenOption.HasValue)
                .GroupBy(r => r.EventId))
            {
                List<EventRecord> times = moment.OrderBy(r => r.Date.TotalWeeks).ToList();
                EventRecord last = times[times.Count - 1];
                if (!last.ByHabit || world.Date.TotalWeeks - last.Date.TotalWeeks > HabitStreakRecentWeeks || !Session.Content.TryGetEvent(last.EventId, out EventDefinition? definition) || definition == null
                    || last.ChosenOption!.Value >= definition.Options.Count)
                {
                    continue;
                }

                int run = 0;
                for (int i = times.Count - 1; i >= 0 && times[i].ByHabit && times[i].ChosenOption == last.ChosenOption; i--)
                {
                    run++;
                }

                if (run < HabitStreakMin || (best != null && best.Times >= run))
                {
                    continue;
                }

                // Si la racha cruza años, se cuenta en años (como "3 años seguidos"): se entiende mejor.
                int years = last.Date.Year - times[times.Count - run].Date.Year + 1;
                string label = years >= 2 && years == run ? Text("ui.costumbre.racha.anos", years) : Text("ui.costumbre.racha.veces", run);
                best = new HabitStreakView(run, label, ChoiceText(last, definition));
            }

            return best;
        }

        /// <summary>
        /// El resumen que baja (idea 44, del resumen programado de iOS): lo que decidió la costumbre desde
        /// el último aviso, en un solo aviso agrupado con la cara de quien estaba. La primera vez solo anota.
        /// </summary>
        private NoticeView? TakeHabitNotice()
        {
            World world = Session.World;
            int now = world.Date.TotalWeeks;
            int? since = _habitNoticedWeek;
            _habitNoticedWeek = now;
            if (since == null || now <= since.Value)
            {
                return null;
            }

            List<(EventRecord Record, EventDefinition Definition)> fresh = HabitRecords(new GameDate(since.Value + 1), world.Date).ToList();
            if (fresh.Count == 0)
            {
                return null;
            }

            // Lo más nuevo arriba, como en el celular.
            fresh.Reverse();
            List<NoticeLineView> lines = fresh.Count < 2 ? new List<NoticeLineView>() : fresh.Take(NoticeLines)
                .Select(r =>
                {
                    Character? person = Find(r.Record.PersonId);
                    return new NoticeLineView(person == null ? T("ui.costumbre.aviso.tu") : person.FirstName, ChoiceText(r.Record, r.Definition),
                        person?.Id ?? world.PlayerId);
                })
                .ToList();
            EventRecord newest = fresh[0].Record;
            return new NoticeView(HabitAppId, T("ui.costumbre.aviso.app"), T("ui.mes." + newest.Date.Month), ChoiceText(newest, fresh[0].Definition),
                fresh.Count, -1, fresh.Count > 1 ? Text("ui.costumbre.aviso.cuenta", fresh.Count) : string.Empty, lines, MoreLabel(fresh.Count, lines.Count));
        }

        /// <summary>
        /// Tus costumbres, una por una (idea 39): cada momento de rutina que la costumbre decidió en los
        /// últimos <see cref="HabitStreakRecentWeeks"/> semanas, y los que dijiste que decides tú, lo más
        /// reciente primero. Desde aquí se cambia con "Decido yo desde ahora".
        /// </summary>
        public IReadOnlyList<HabitItemView> YourHabits()
        {
            World world = Session.World;
            int since = world.Date.TotalWeeks - HabitStreakRecentWeeks;
            var items = new List<(int Week, HabitItemView Item)>();
            foreach (IGrouping<string, EventRecord> moment in world.EventHistory
                .Where(r => r.CharacterId == world.PlayerId && r.ChosenOption.HasValue)
                .GroupBy(r => r.EventId))
            {
                bool yourself = world.DecideYourself.Contains(moment.Key);
                List<EventRecord> byHabit = moment.Where(r => r.ByHabit && r.Date.TotalWeeks >= since).ToList();
                if ((byHabit.Count == 0 && !yourself) || !Session.Content.TryGetEvent(moment.Key, out EventDefinition? definition) || definition == null)
                {
                    continue;
                }

                EventRecord last = moment.OrderBy(r => r.Date.TotalWeeks).Last();
                if (last.ChosenOption!.Value >= definition.Options.Count)
                {
                    continue;
                }

                items.Add((last.Date.TotalWeeks, new HabitItemView(moment.Key, ChoiceText(last, definition),
                    byHabit.Count == 0 ? string.Empty : Text("ui.costumbre.lista.veces", Times(byHabit.Count)),
                    Text("ui.costumbre.lista.ultima", T("ui.mes." + last.Date.Month), last.Date.Year),
                    last.PersonId ?? world.PlayerId, yourself)));
            }

            return items.OrderByDescending(i => i.Week).ThenBy(i => i.Item.EventId, System.StringComparer.Ordinal).Select(i => i.Item).ToList();
        }

        /// <summary>Si esa persona tiene estrella (pausa por persona, idea 45): todo lo que pase con ella te detiene.</summary>
        public bool IsPaused(int personId) => Session.World.PausePeople.Contains(personId);

        /// <summary>El "app" del resumen de tu costumbre (no es una app del celular: Unity le da su propio papel).</summary>
        public const string HabitAppId = "costumbre";

        /// <summary>Lo que decidió la costumbre entre esas fechas (las dos incluidas), con su momento, en orden.</summary>
        private IEnumerable<(EventRecord Record, EventDefinition Definition)> HabitRecords(GameDate from, GameDate to)
        {
            World world = Session.World;
            foreach (EventRecord record in world.EventHistory)
            {
                if (record.ByHabit && record.CharacterId == world.PlayerId && record.Date >= from && record.Date <= to && record.ChosenOption.HasValue
                    && Session.Content.TryGetEvent(record.EventId, out EventDefinition? definition) && definition != null
                    && record.ChosenOption.Value < definition.Options.Count)
                {
                    yield return (record, definition);
                }
            }
        }

        /// <summary>Si esa decisión de la costumbre repitió lo que elegiste tú la última vez en ese momento.</summary>
        private bool RepeatsOwnChoice(EventRecord record)
        {
            World world = Session.World;
            EventRecord? own = world.EventHistory.LastOrDefault(r => r.CharacterId == record.CharacterId && r.EventId == record.EventId
                && !r.ByHabit && r.ChosenOption.HasValue && r.Date <= record.Date);
            return own != null && own.ChosenOption == record.ChosenOption;
        }

        /// <summary>El texto de lo que hizo la costumbre, con el nombre de quien estaba.</summary>
        private string ChoiceText(EventRecord record, EventDefinition definition)
        {
            Character? person = Find(record.PersonId);
            return WithPerson(T(definition.Options[record.ChosenOption!.Value].TextKey), person == null ? null : PersonName(definition, person));
        }

        /// <summary>"1 vez", "5 veces".</summary>
        private string Times(int count) => count == 1 ? T("ui.costumbre.vez") : Text("ui.costumbre.veces", count);
    }
}
