using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Life;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Los estados con su causa (D15-5, idea 11): lo que hoy le mueve las barras al jugador.</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántos estados caben en la franja de la pantalla principal; el resto, al tocar una barra.</summary>
        public const int StatusesOnHome = 4;

        /// <summary>Los estados de hoy, del que más pesa al que menos.</summary>
        public IReadOnlyList<StatusView> Statuses()
        {
            World world = Session.World;
            Character player = world.Player;
            return StatusRules.Current(world, Session.Content, player).Select(s => Status(world, player, s)).ToList();
        }

        /// <summary>Los estados que mueven esa barra ("energia", "felicidad"...).</summary>
        public IReadOnlyList<StatusView> StatusesOf(string bar) => Statuses().Where(s => s.Bars.Contains(bar)).ToList();

        private StatusView Status(World world, Character player, LifeStatus status)
        {
            StatusEffect main = status.Effects[0];
            bool good = main.Points > 0;
            string effect = (good ? "+" : "−") + T("ui.estados.corto." + main.Bar);
            var effects = status.Effects.Select(e => (EffectLine(status, e), e.Points > 0)).ToList();
            var bars = status.Effects.Select(e => e.Bar).ToList();
            string since = status.Since is GameDate from && StatusRules.MonthsBetween(from, world.Date) > 0
                ? Duration(StatusRules.MonthsBetween(from, world.Date))
                : T("ui.estados.este_mes");
            (string title, string cause, string ends) = Words(world, player, status);
            var view = new StatusView(status.Id, title, effect, good, cause, since, ends, effects, bars);
            if (status.Kind == "cansancio")
            {
                // Estados que se agravan (idea 33): el nombre sube de etapa con los meses.
                int months = status.Since is GameDate start ? StatusRules.MonthsBetween(start, world.Date) : 0;
                view.Stage = StatusRules.TiredStage(months);
                view.SeeDoctor = view.Stage == 2;
                view.StageNote = view.Stage == 2 ? Text("ui.estados.cansancio.medico", StatusRules.ExhaustedMonths)
                    : view.Stage == 1 ? Text("ui.estados.cansancio.agrava", StatusRules.ExhaustedMonths) : string.Empty;
            }

            return view;
        }

        private string EffectLine(LifeStatus status, StatusEffect effect)
        {
            string bar = T("ui.barra." + effect.Bar);
            if (status.Kind == "duelo")
            {
                return Text("ui.estados.efecto.techo", T("ui.estados.corto." + effect.Bar), 100 + effect.Points);
            }

            if (!StatusRules.Counted.Contains(effect.Bar))
            {
                return Text(effect.Points > 0 ? "ui.estados.efecto.cuida" : "ui.estados.efecto.descuida", T("ui.estados.corto." + effect.Bar));
            }

            string points = (effect.Points > 0 ? "+" : "−") + Math.Abs(effect.Points).ToString(CultureInfo.InvariantCulture);
            return Text("ui.estados.efecto.puntos", bar, points);
        }

        private (string Title, string Cause, string Ends) Words(World world, Character player, LifeStatus status)
        {
            switch (status.Kind)
            {
                case "trabajo":
                {
                    string cause = player.Job?.Position != null ? Text("ui.estados.trabajo.causa", T(player.Job.Position.PositionId)) : T("ui.estados.trabajo.causa_sin_cargo");
                    return (T("ui.estados.trabajo"), cause, T("ui.estados.trabajo.se_va"));
                }

                case "estudios":
                    return (T("ui.estados.estudios"), Text("ui.estados.estudios.causa", T(status.Subject ?? string.Empty)), T("ui.estados.estudios.se_va"));

                case "hijos_chicos":
                {
                    List<Character> small = CustodyRules.MinorChildren(world, player)
                        .Where(c => CustodyRules.LivesWith(world, c, player) && c.AgeInYears(world.Date) < EnergyRules.SmallChildAge)
                        .OrderBy(c => c.BirthDate.TotalWeeks).ThenBy(c => c.Id).ToList();
                    string names = string.Join(T("ui.estados.y"), small.Select(c => c.FirstName));
                    Character youngest = small.Count > 0 ? small[small.Count - 1] : player;
                    GameDate grows = youngest.BirthDate.AddWeeks(EnergyRules.SmallChildAge * GameDate.WeeksPerYear);
                    return (T("ui.estados.hijos_chicos"),
                        Text(small.Count == 1 ? "ui.estados.hijos_chicos.causa_uno" : "ui.estados.hijos_chicos.causa", names),
                        Text("ui.estados.hijos_chicos.se_va", youngest.FirstName, MonthLabel(grows)));
                }

                case "enfermedad":
                    return (T("ui.estados.enfermedad"), Text("ui.estados.enfermedad.causa", player.Stats.Health), Text("ui.estados.enfermedad.se_va", EnergyRules.SickBelow));

                case "cansancio":
                {
                    int months = status.Since is GameDate start ? StatusRules.MonthsBetween(start, world.Date) : 0;
                    string female = player.Gender == Gender.Female ? "_f" : string.Empty;
                    return (T("ui.estados.cansancio." + StatusRules.TiredStage(months) + female),
                        Text("ui.estados.cansancio.causa", player.Stats.Energy), Text("ui.estados.cansancio.se_va", EnergyRules.TiredBelow));
                }

                case "horario":
                {
                    int times = player.Routine?.Count(status.Subject ?? string.Empty) ?? 0;
                    return (Capital(T(status.Subject ?? string.Empty)),
                        times == 1 ? T("ui.estados.horario.causa_una") : Text("ui.estados.horario.causa", times),
                        T("ui.estados.horario.se_va"));
                }

                case "gasto":
                {
                    string optionId = status.Subject ?? string.Empty;
                    string item = optionId == player.GroceryBasketId ? T("ui.presupuesto.super") : ServiceName(optionId);
                    return (Capital(T(optionId)), Text("ui.estados.gasto.causa", item), T("ui.estados.gasto.se_va"));
                }

                case "en_rojo":
                    return (T("ui.estados.en_rojo"), Text("ui.estados.en_rojo.causa", MoneyLabel(-player.Money)), T("ui.estados.en_rojo.se_va"));

                case "duelo":
                {
                    string name = status.PersonId is int id && world.TryGetCharacter(id, out Character? dead) ? dead.FirstName : string.Empty;
                    Sex sex = status.PersonId is int id2 && world.TryGetCharacter(id2, out Character? who) ? who.Sex : Sex.Male;
                    string relation = T("ui.estados.duelo.relacion." + (status.Subject ?? "conocido") + (sex == Sex.Female ? "_f" : string.Empty));
                    Grief? grief = status.PersonId is int id3 ? GriefRules.Of(player, id3) : null;
                    string when = status.Since is GameDate since ? MonthLabel(since) : string.Empty;
                    string ends = grief != null ? MonthLabel(StatusRules.GriefEnds(grief)) : string.Empty;
                    return (Text("ui.estados.duelo", name), Text("ui.estados.duelo.causa", name, relation, when), Text("ui.estados.duelo.se_va", ends));
                }

                default:
                    return (status.Id, string.Empty, string.Empty);
            }
        }

        /// <summary>El nombre de una ficha empieza con mayúscula ("Tele y series"), aunque en el horario vaya con minúscula.</summary>
        private static string Capital(string text) =>
            text.Length == 0 ? text : char.ToUpper(text[0], CultureInfo.InvariantCulture) + text.Substring(1);

        /// <summary>El nombre del gasto al que pertenece esa opción ("Luz y gas").</summary>
        private string ServiceName(string optionId)
        {
            foreach (ActiveChoice choice in HouseholdChoiceRules.Active(Session.World, Session.Content, Session.World.Player))
            {
                if (choice.OptionId == optionId)
                {
                    return T(choice.ItemId);
                }
            }

            return string.Empty;
        }
    }
}
