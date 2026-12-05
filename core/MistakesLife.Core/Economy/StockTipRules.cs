using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Los datos de la bolsa que te cuenta tu gente por Mensajito (Mercado, parte 3c-2):
    /// <list type="bullet">
    /// <item>un dato de adentro: alguien que te quiere y trabaja en una empresa de la bolsa te
    /// cuenta que la semana que viene se informa algo que la mueve (y es verdad);</item>
    /// <item>un rumor: un amigo te dice que una empresa va a subir o bajar; a veces es verdad
    /// ("rumor_cierto") y muchas veces no pasa nada.</item>
    /// </list>
    /// Comprar o vender con un dato de adentro es usar información privilegiada (Ley 18.045,
    /// art. 165). La semana en que se informa el hecho se revisa qué hiciste con el dato: si
    /// ganaste (o dejaste de perder) con él, la CMF lo puede notar ("cmf_probabilidad"), te
    /// manda un oficio pidiendo que expliques y después te multa en veces lo que ganaste.
    /// </summary>
    public static class StockTipRules
    {
        /// <summary>Quien te contó un dato, como remitente de Mensajito (ver <see cref="ChatDefinition.Senders"/>).</summary>
        public const string Sender = "dato_bolsa";

        public const string InsideUpJournal = "diario.bolsa.dato.adentro_sube";

        public const string InsideDownJournal = "diario.bolsa.dato.adentro_baja";

        public const string RumorUpJournal = "diario.bolsa.dato.rumor_sube";

        public const string RumorDownJournal = "diario.bolsa.dato.rumor_baja";

        /// <summary>Las líneas del diario de un dato (de cada una sale el mensaje de quien te lo contó).</summary>
        public static readonly IReadOnlyList<string> TipJournals = new[] { InsideUpJournal, InsideDownJournal, RumorUpJournal, RumorDownJournal };

        /// <summary>Te llegó el oficio de la CMF: tienes que explicar por qué compraste o vendiste justo antes del hecho.</summary>
        public const string QuestionJournal = "diario.bolsa.cmf_oficio";

        /// <summary>La CMF te multó por usar información privilegiada.</summary>
        public const string FineJournal = "diario.bolsa.cmf_multa";

        /// <summary>El cargo de la multa en tu cuenta.</summary>
        public const string FineMovement = "movimiento.multa_cmf";

        /// <summary>Edad desde la que alguien cuenta un dato de la bolsa.</summary>
        public const int MinAge = 18;

        /// <summary>Quiénes de tu gente pueden contarte lo que pasa en su pega.</summary>
        private static readonly string[] InsideRoles = { "pareja", "madre", "padre", "hijo", "amigo", "colega" };

        /// <summary>Quienes te contaron un dato esta semana o la pasada (te escriben por Mensajito).</summary>
        public static IReadOnlyList<Character> Tippers(World world, Character character)
        {
            StockMarket? market = character.Residence == null ? null : world.StockMarketOf(character.Residence.CountryId);
            if (market == null)
            {
                return Array.Empty<Character>();
            }

            return market.Tips
                .Where(t => t.ToId == character.Id && world.Date.WeeksSince(t.Date) <= 1)
                .Select(t => t.FromId)
                .Distinct()
                .Select(id => world.TryGetCharacter(id, out Character? person) ? person : null)
                .Where(p => p != null)
                .Select(p => p!)
                .ToList();
        }

        /// <summary>
        /// El dato que le contaron sobre ese instrumento y que todavía sirve: se lo contaron la
        /// semana pasada y el hecho (si es verdad) se informa esta semana. Null si no hay.
        /// </summary>
        public static StockTip? Active(World world, Character character, string instrumentId)
        {
            StockMarket? market = character.Residence == null ? null : world.StockMarketOf(character.Residence.CountryId);
            return market?.Tips.LastOrDefault(t => t.ToId == character.Id && t.InstrumentId == instrumentId && !t.Checked && world.Date.WeeksSince(t.Date) <= 1);
        }

        /// <summary>Los datos que todavía sirven (ver <see cref="Active"/>), de cualquier instrumento.</summary>
        public static IReadOnlyList<StockTip> ActiveTips(World world, Character character)
        {
            StockMarket? market = character.Residence == null ? null : world.StockMarketOf(character.Residence.CountryId);
            return market?.Tips.Where(t => t.ToId == character.Id && !t.Checked && world.Date.WeeksSince(t.Date) <= 1).ToList()
                ?? (IReadOnlyList<StockTip>)Array.Empty<StockTip>();
        }

        /// <summary>
        /// Al jugador (si vive en el país y tiene Mercado) alguien de su gente le puede contar un
        /// dato esta semana: primero los de adentro (alguien que trabaja en una empresa a la que
        /// la semana que viene le pasa algo), si no, un rumor de un amigo. Uno por semana como mucho.
        /// </summary>
        public static void TellTips(World world, ContentDatabase content, StockMarket market, StockMarketDefinition definition, GameDate week, GameRandom random)
        {
            StockTipDefinition? rules = definition.Tips;
            Character player = world.Player;
            if (rules == null || !player.IsAlive || player.Residence?.CountryId != market.CountryId || !StockMarketRules.HasApp(world, content, player))
            {
                return;
            }

            if (market.Tips.Any(t => t.ToId == player.Id && t.Date == week))
            {
                return;
            }

            GameDate next = week.AddWeeks(1);
            List<StockUpcomingEvent> coming = market.Upcoming.Where(u => u.Date == next && u.Effect != 0).OrderBy(u => u.InstrumentId, StringComparer.Ordinal).ToList();
            foreach (StockUpcomingEvent upcoming in coming)
            {
                int? companyId = market.Quote(upcoming.InstrumentId)?.CompanyId;
                if (!companyId.HasValue)
                {
                    continue;
                }

                foreach (Character person in People(world, player, rules, InsideRoles).Where(p => p.Job?.CompanyId == companyId.Value))
                {
                    if (random.Chance(rules.Inside))
                    {
                        Tell(world, market, new StockTip(week, player.Id, person.Id, upcoming.InstrumentId, upcoming.Effect > 0, inside: true, real: true));
                        return;
                    }
                }
            }

            if (!random.Chance(rules.RumorPerWeek))
            {
                return;
            }

            List<Character> friends = People(world, player, rules, new[] { "amigo" }).ToList();
            List<string> shares = market.Quotes.Keys.Where(id => definition.Instrument(id)?.IsShare == true).ToList();
            if (friends.Count == 0 || shares.Count == 0)
            {
                return;
            }

            Character friend = random.Pick(friends);
            if (coming.Count > 0 && random.Chance(rules.RumorTrue))
            {
                StockUpcomingEvent upcoming = random.Pick(coming);
                Tell(world, market, new StockTip(week, player.Id, friend.Id, upcoming.InstrumentId, upcoming.Effect > 0, inside: false, real: true));
                return;
            }

            // Un rumor que no viene de ningún hecho: puede que por casualidad el precio igual se
            // mueva así, pero no hay nada detrás.
            string instrumentId = random.Pick(shares);
            bool up = random.Chance(0.5);
            bool real = coming.Any(u => u.InstrumentId == instrumentId && (u.Effect > 0) == up);
            Tell(world, market, new StockTip(week, player.Id, friend.Id, instrumentId, up, inside: false, real: real));
        }

        /// <summary>
        /// La semana en que se informa el hecho (después de mover la bolsa y cumplir las órdenes),
        /// se revisa qué hizo cada uno con su dato: lo que ganó (o dejó de perder) comprando si
        /// le dijeron que subía, o vendiendo si le dijeron que bajaba, entre que se lo contaron y
        /// el hecho. Si usó un dato de adentro y ganó, la CMF lo puede notar.
        /// </summary>
        public static void CheckTrades(World world, StockMarket market, StockMarketDefinition definition, GameDate week, GameRandom random)
        {
            StockTipDefinition? rules = definition.Tips;
            foreach (StockTip tip in market.Tips.Where(t => !t.Checked && week.WeeksSince(t.Date) >= 1).ToList())
            {
                tip.Checked = true;
                if (!world.TryGetCharacter(tip.ToId, out Character? character) || character.Portfolio == null)
                {
                    continue;
                }

                decimal now = market.Quote(tip.InstrumentId)?.Price ?? 0;
                GameDate acted = tip.Date.AddWeeks(1);
                decimal gain = 0;
                foreach (StockTrade trade in character.Portfolio.Trades.Where(t => t.Date == acted && t.InstrumentId == tip.InstrumentId))
                {
                    if (tip.Up && trade.Kind == StockTradeKind.Buy)
                    {
                        gain += trade.Units * (now - trade.Price);
                    }
                    else if (!tip.Up && trade.Kind == StockTradeKind.Sell)
                    {
                        gain += trade.Units * (trade.Price - now);
                    }
                }

                tip.Gain = Math.Max(0, Math.Round(gain, 0, MidpointRounding.AwayFromZero));
                if (rules != null && tip.Inside && tip.Gain > 0 && random.Chance(rules.WatchdogChance))
                {
                    tip.CaseOpened = week;
                }
            }
        }

        /// <summary>
        /// Los casos abiertos en la CMF: a las "cmf_oficio_semanas" le llega el oficio que pide
        /// explicar sus compras; a las "cmf_multa_semanas", la multa (en veces lo que ganó), que
        /// se cobra de su cuenta.
        /// </summary>
        public static void FollowCases(World world, StockMarket market, StockMarketDefinition definition, GameDate week)
        {
            StockTipDefinition? rules = definition.Tips;
            if (rules == null)
            {
                return;
            }

            foreach (StockTip tip in market.Tips.Where(t => t.CaseOpened.HasValue && t.Fine == 0).ToList())
            {
                if (!world.TryGetCharacter(tip.ToId, out Character? character) || !character.IsAlive)
                {
                    tip.Fine = -1;
                    continue;
                }

                int weeks = week.WeeksSince(tip.CaseOpened!.Value);
                if (!tip.Questioned && weeks >= rules.QuestionWeeks)
                {
                    tip.Questioned = true;
                    world.WriteJournal(character.Id, QuestionJournal);
                }

                if (tip.Questioned && weeks >= rules.FineWeeks)
                {
                    tip.Fine = Math.Max(1, Math.Round(tip.Gain * (decimal)rules.FineTimesGain, 0, MidpointRounding.AwayFromZero));
                    character.Move(week, FineMovement, -tip.Fine, tip.InstrumentId);
                    world.WriteJournal(character.Id, FineJournal);
                }
            }

            market.ForgetOldTips(week);
        }

        /// <summary>
        /// Esa persona le cuenta ya un dato de esa empresa (con su línea en el diario y su mensaje),
        /// fechado en <paramref name="date"/>. Para escenas armadas a mano, como las capturas; la
        /// vida normal los cuenta en <see cref="TellTips"/>. Es verdad si de verdad viene un hecho así.
        /// </summary>
        public static StockTip TellNow(World world, StockMarket market, Character to, Character from, string instrumentId, bool up, bool inside, GameDate date)
        {
            bool real = market.Upcoming.Any(u => u.InstrumentId == instrumentId && (u.Effect > 0) == up);
            var tip = new StockTip(date, to.Id, from.Id, instrumentId, up, inside, inside || real);
            Tell(world, market, tip);
            return tip;
        }

        private static void Tell(World world, StockMarket market, StockTip tip)
        {
            market.AddTip(tip);
            string journal = tip.Inside
                ? (tip.Up ? InsideUpJournal : InsideDownJournal)
                : (tip.Up ? RumorUpJournal : RumorDownJournal);
            world.WriteJournal(tip.ToId, journal);
        }

        /// <summary>La gente del jugador en esos lugares de su vida, mayor de edad y que lo quiere lo bastante para contarle algo.</summary>
        private static IEnumerable<Character> People(World world, Character player, StockTipDefinition rules, IEnumerable<string> roles) =>
            roles.SelectMany(role => ChatSystem.PeopleAs(world, player, role, MinAge))
                .GroupBy(p => p.Id)
                .Select(g => g.First())
                .Where(p => RelationshipRules.Feelings(world, p, player).Affection >= rules.MinAffection)
                .OrderBy(p => p.Id);
    }
}
