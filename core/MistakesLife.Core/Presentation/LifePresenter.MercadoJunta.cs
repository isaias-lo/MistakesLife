using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>La junta de accionistas en Mercado (parte 4a): la tarjeta de cada junta y el voto desde el celular.</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas semanas después de la junta sigue saliendo su resultado en Hoy.</summary>
        public const int MercadoMeetingWeeksShown = 6;

        /// <summary>
        /// Vota desde el celular en la junta que viene de esa empresa. Se puede cambiar hasta la
        /// semana de la junta. False si ya no hay junta pendiente o no tienes acciones.
        /// </summary>
        public bool VoteStockMeeting(string instrumentId, StockMeetingVote vote, StockMeetingDirector director) =>
            StockMeetingRules.Vote(Session.World, Session.World.Player, instrumentId, vote, director);

        /// <summary>
        /// Decide ir (o ya no ir) en persona a la junta que viene de esa empresa (parte 4b). Se va a
        /// una sola: las demás se votan por celular. False si ya no hay junta pendiente o no tienes acciones.
        /// </summary>
        public bool GoToStockMeeting(string instrumentId, bool go) =>
            StockMeetingRules.GoInPerson(Session.World, Session.Content, Session.World.Player, instrumentId, go);

        /// <summary>Las juntas que salen en Hoy: las que vienen y las que se hicieron hace poco.</summary>
        private List<MercadoMeetingView> MercadoMeetings(StockMarketDefinition definition)
        {
            World world = Session.World;
            return StockMeetingRules.Of(world, world.Player)
                .Where(m => !m.Held || world.Date.WeeksSince(m.Date) <= MercadoMeetingWeeksShown)
                .Select(m => MercadoMeeting(definition, m))
                .Where(v => v != null)
                .Select(v => v!)
                .ToList();
        }

        /// <summary>La junta de esa empresa que sale en su ficha: la que viene o la última, o null.</summary>
        private MercadoMeetingView? MercadoMeetingOf(StockMarketDefinition definition, string instrumentId)
        {
            StockMeeting? meeting = StockMeetingRules.Of(Session.World, Session.World.Player).FirstOrDefault(m => m.InstrumentId == instrumentId);
            return meeting == null ? null : MercadoMeeting(definition, meeting);
        }

        private MercadoMeetingView? MercadoMeeting(StockMarketDefinition definition, StockMeeting meeting)
        {
            StockMeetingDefinition? rules = definition.Meeting;
            StockInstrumentDefinition? instrument = definition.Instrument(meeting.InstrumentId);
            if (rules == null || instrument == null)
            {
                return null;
            }

            World world = Session.World;
            Character player = world.Player;
            string name = T(meeting.InstrumentId);
            int units = meeting.Held ? meeting.Units : player.Portfolio?.Holding(meeting.InstrumentId)?.Units ?? 0;
            double mine = StockMeetingRules.Share(definition, meeting.InstrumentId, units);
            double others = Math.Max(0, 1 - rules.Controller - rules.Funds - mine);
            var owners = new List<MercadoOwnerView>
            {
                new MercadoOwnerView(T("ui.mercado.junta.controlador"), MercadoShare(rules.Controller), rules.Controller, isPlayer: false),
                new MercadoOwnerView(T("ui.mercado.junta.fondos"), MercadoShare(rules.Funds), rules.Funds, isPlayer: false),
                new MercadoOwnerView(T("ui.mercado.junta.otros"), MercadoShare(others), others, isPlayer: false),
                new MercadoOwnerView(Text("ui.mercado.junta.tu", MercadoAmount(units, instrument.Kind)), MercadoShare(mine), mine, isPlayer: true),
            };

            var agenda = new List<string>
            {
                T("ui.mercado.junta.punto.balance"),
                Text("ui.mercado.junta.punto.dividendo", MercadoPrice(meeting.Dividend)),
                Text("ui.mercado.junta.punto.directorio", rules.Seats),
                T("ui.mercado.junta.punto.sueldo"),
                T("ui.mercado.junta.punto.auditoria"),
            };

            string dividendLabel = meeting.Dividend > 0 && units > 0
                ? Text("ui.mercado.junta.dividendo_tuyo", MercadoPrice(meeting.Dividend), MoneyLabel(Math.Round(units * meeting.Dividend, MidpointRounding.AwayFromZero)))
                : Text("ui.mercado.junta.dividendo", MercadoPrice(meeting.Dividend));
            int seat = rules.Seats + 1;
            string seatLabel = Text("ui.mercado.junta.silla", rules.Seats, seat, MercadoNumber((decimal)units * rules.Seats, 0));

            bool canVote = !meeting.Held && units > 0;
            string voteLabel = !meeting.Voted
                ? T(meeting.Held ? "ui.mercado.junta.no_votaste" : "ui.mercado.junta.sin_voto")
                : Text(meeting.Held ? "ui.mercado.junta.votaste" : "ui.mercado.junta.vas_a_votar",
                    T("ui.mercado.junta.voto." + VoteKey(meeting.Vote)), T("ui.mercado.junta.director." + DirectorKey(meeting.Director)));
            string result = meeting.Held
                ? Text("ui.mercado.junta.resultado", MercadoShare(meeting.InFavor), rules.Seats - 1)
                : string.Empty;
            string inPerson = !meeting.InPerson ? string.Empty
                : meeting.Held ? T("ui.mercado.junta.fuiste") : T("ui.mercado.junta.vas");
            string spoke = string.Empty;
            if (meeting.Held && meeting.Question != null)
            {
                Character? manager = world.CompanyById((player.Residence == null ? null : world.StockMarketOf(player.Residence.CountryId))?.Quote(meeting.InstrumentId)?.CompanyId) is Company company
                    ? StockMarketRules.ManagerOf(world, company) : null;
                string question = T("ui.mercado.junta.pregunta." + meeting.Question);
                spoke = manager == null
                    ? Text("ui.mercado.junta.intervino", FullName(player), question)
                    : Text("ui.mercado.junta.intervino_gerente", FullName(player), question, FullName(manager));
            }

            return new MercadoMeetingView(meeting.InstrumentId, name, Text("ui.fecha.dia", WeekOfMonthLabel(meeting.Date), T("ui.mes." + meeting.Date.Month)), meeting.Held,
                agenda, dividendLabel, owners, seatLabel, canVote, meeting.Vote, meeting.Director, voteLabel, result)
            {
                CanGoInPerson = canVote,
                InPerson = meeting.InPerson,
                InPersonLabel = inPerson,
                SpokeLabel = spoke,
            };
        }

        private static string VoteKey(StockMeetingVote vote) =>
            vote == StockMeetingVote.InFavor ? "a_favor" : vote == StockMeetingVote.Against ? "en_contra" : vote == StockMeetingVote.Abstain ? "abstencion" : "ninguno";

        private static string DirectorKey(StockMeetingDirector director) =>
            director == StockMeetingDirector.Independent ? "independiente" : director == StockMeetingDirector.Controller ? "controlador" : "ninguno";

        /// <summary>"52 %", "0,4 %" o "0,0006 %": con los decimales justos para que una parte chica no salga como cero.</summary>
        private string MercadoShare(double share)
        {
            double percent = share * 100;
            int decimals = percent >= 10 || percent == 0 ? 0 : percent >= 1 ? 1 : Math.Min(6, 1 + (int)Math.Ceiling(-Math.Log10(percent)));
            return Text("ui.mercado.junta.porcentaje", MercadoNumber((decimal)percent, decimals));
        }
    }
}
