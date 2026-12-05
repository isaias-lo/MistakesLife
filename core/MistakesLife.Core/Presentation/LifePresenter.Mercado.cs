using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Mercado, la app de inversiones del celular (D9c parte 2): solo lee la bolsa del núcleo y le pasa las compras y ventas.</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas empresas salen en "lo que más subió" y "lo que más bajó".</summary>
        public const int MercadoMovers = 3;

        /// <summary>Cuántos movimientos tuyos muestra la app (los más nuevos).</summary>
        public const int MercadoTrades = 12;

        /// <summary>
        /// Mercado: cómo está la bolsa, lo que se transa por rubro y lo tuyo. Null si no tienes
        /// celular, si tu país no tiene bolsa o si todavía no tienes la edad de la corredora.
        /// </summary>
        public MercadoView? Mercado()
        {
            World world = Session.World;
            Character player = world.Player;
            StockMarketDefinition? definition = StockMarketRules.For(Session.Content, player);
            if (!StockMarketRules.HasApp(world, Session.Content, player) || definition == null)
            {
                return null;
            }

            StockMarket market = StockMarketRules.Ensure(world, Session.Content, player.Residence!.CountryId)!;
            List<MercadoRowView> rows = definition.Instruments
                .Where(i => market.Quote(i.Id) != null)
                .Select(i => MercadoRow(definition, market, i, player))
                .ToList();
            List<MercadoRowView> shares = rows.Where(r => definition.Instrument(r.InstrumentId)!.IsShare).ToList();
            var sectors = definition.Sectors
                .Select(s => new MercadoSectorView(T(s.Id), s.Icon ?? string.Empty, rows.Where(r => definition.Instrument(r.InstrumentId)!.SectorId == s.Id).ToList()))
                .Where(s => s.Rows.Count > 0)
                .ToList();

            StockMarketRules.Refusal can = StockMarketRules.CanTrade(world, Session.Content, player);
            var holdings = (player.Portfolio?.Holdings ?? Enumerable.Empty<StockHolding>())
                .Where(h => definition.Instrument(h.InstrumentId) != null && market.Quote(h.InstrumentId) != null)
                .Select(h => MercadoHolding(rows.First(r => r.InstrumentId == h.InstrumentId), definition.Instrument(h.InstrumentId)!, market.Quote(h.InstrumentId)!, h))
                .ToList();
            decimal value = StockMarketRules.Value(world, player);
            decimal cost = player.Portfolio?.Holdings.Sum(h => h.Cost) ?? 0;
            var trades = (player.Portfolio?.Trades ?? (IReadOnlyList<StockTrade>)Array.Empty<StockTrade>())
                .Reverse()
                .Take(MercadoTrades)
                .Select(t => MercadoTrade(definition, t))
                .ToList();

            decimal yearGain = player.IncomeOf(world.Date.Year)?.StockGains ?? 0;
            double taxRate = Session.Content.GetCountry(market.CountryId).Economy?.AnnualTax?.StockGainsTax ?? 0;
            string taxNote = yearGain > 0 && taxRate > 0
                ? Text("ui.mercado.impuesto_ano", MoneyLabel(yearGain), Percent(taxRate), MoneyLabel(Math.Round(yearGain * (decimal)taxRate, MidpointRounding.AwayFromZero)))
                : yearGain < 0 ? Text("ui.mercado.perdida_ano", MoneyLabel(-yearGain)) : string.Empty;

            double indexBefore = market.IndexWeeks.Count >= 2 ? market.IndexWeeks[market.IndexWeeks.Count - 2] : market.Index;
            string phase = market.PhaseId != null && definition.Phase(market.PhaseId)?.RealReturn < 0 ? T("ui.mercado.fase." + market.PhaseId.Substring(market.PhaseId.LastIndexOf('.') + 1)) : string.Empty;
            return new MercadoView(
                T(StockMarketRules.AppId),
                MercadoSchedule(definition, world.Date.Month),
                Text("ui.mercado.puntos", MercadoNumber((decimal)market.Index, 1)),
                MercadoChange(indexBefore <= 0 ? 0 : (market.Index / indexBefore) - 1),
                MercadoChange(market.IndexWeeks.Count < 2 || market.IndexWeeks[0] <= 0 ? 0 : (market.Index / market.IndexWeeks[0]) - 1),
                MercadoCharts(market.IndexDays, market.IndexWeeks, indexBefore, v => MercadoNumber((decimal)v, 1)),
                phase,
                shares.Where(r => r.Week.Sign > 0).OrderByDescending(r => r.Week.Value).Take(MercadoMovers).ToList(),
                shares.Where(r => r.Week.Sign < 0).OrderBy(r => r.Week.Value).Take(MercadoMovers).ToList(),
                sectors,
                can == StockMarketRules.Refusal.None,
                can == StockMarketRules.Refusal.NoAccount ? T("ui.mercado.sin_cuenta") : string.Empty,
                MoneyLabel(Math.Max(0, player.Money)),
                MoneyLabel(value),
                MercadoSigned(value - cost),
                MercadoChange(cost <= 0 ? 0 : (double)((value - cost) / cost)),
                holdings,
                trades,
                taxNote);
        }

        /// <summary>La ficha de algo que se transa. Null si no hay Mercado o no existe.</summary>
        public MercadoCardView? MercadoCard(string instrumentId)
        {
            World world = Session.World;
            Character player = world.Player;
            StockMarketDefinition? definition = StockMarketRules.For(Session.Content, player);
            StockInstrumentDefinition? instrument = definition?.Instrument(instrumentId);
            if (!StockMarketRules.HasApp(world, Session.Content, player) || definition == null || instrument == null)
            {
                return null;
            }

            StockMarket market = StockMarketRules.Ensure(world, Session.Content, player.Residence!.CountryId)!;
            StockQuote? quote = market.Quote(instrumentId);
            if (quote == null)
            {
                return null;
            }

            MercadoRowView row = MercadoRow(definition, market, instrument, player);
            Company? company = world.CompanyById(quote.CompanyId);
            MercadoPersonView? manager = null;
            var people = new List<MercadoPersonView>();
            if (company != null && company.IsOpen)
            {
                Character? boss = StockMarketRules.ManagerFor(world, Session.Content, company);
                if (boss != null)
                {
                    manager = new MercadoPersonView(boss.Id, FullName(boss), T(boss.Sex == Sex.Female ? "ui.mercado.gerenta_general" : "ui.mercado.gerente_general"), Member(boss, string.Empty, isPlayer: false));
                }

                foreach (Character person in world.Characters.Where(c => c.IsAlive && c.Id != player.Id && c.Id != boss?.Id && c.Job?.CompanyId == company.Id).OrderBy(c => c.Id))
                {
                    string relation = ContactRelation(player, person);
                    if (relation.Length == 0)
                    {
                        continue;
                    }

                    people.Add(new MercadoPersonView(person.Id, FullName(person), Text("ui.mercado.trabaja_aqui", relation), Member(person, relation, isPlayer: false)));
                }
            }

            StockHolding? held = player.Portfolio?.Holding(instrumentId);
            string month = T("ui.mes." + GameDateMonthOfWeek(definition.DividendWeek).ToString(CultureInfo.InvariantCulture));
            double before = (double)quote.LastWeekClose;
            int maxUnits = StockMarketRules.CanTrade(world, Session.Content, player) == StockMarketRules.Refusal.None ? StockMarketRules.MaxUnits(definition, quote.Price, player.Money) : 0;
            string unit = T("ui.mercado.unidades." + instrument.Kind);
            return new MercadoCardView(
                row,
                T("ui.mercado.tipo." + instrument.Kind),
                MercadoChange(quote.DayChange),
                MercadoChange(quote.YearChange),
                MercadoCharts(quote.DayCloses.Select(c => (double)c).ToList(), quote.WeekCloses.Select(c => (double)c).ToList(), before, v => MercadoPrice((decimal)v)),
                instrument.DividendYield > 0 ? Text("ui.mercado.dividendo", Percent(instrument.DividendYield), month) : string.Empty,
                quote.LastDividend > 0 ? Text("ui.mercado.ultimo_dividendo", MercadoPrice(quote.LastDividend)) : string.Empty,
                manager,
                people,
                instrument.Careers.Count > 0 ? Text("ui.mercado.contrata", string.Join(", ", instrument.Careers.Select(c => InSentence(T(c))))) : string.Empty,
                held == null ? null : MercadoHolding(row, instrument, quote, held),
                maxUnits,
                maxUnits > 0 ? Text("ui.mercado.alcanza", MercadoAmount(maxUnits, instrument.Kind)) : string.Empty,
                unit);
        }

        /// <summary>Lo que costaría comprar (o dejaría vender) esas unidades, antes de confirmar.</summary>
        public MercadoQuoteView? MercadoQuote(string instrumentId, int units, bool buying)
        {
            World world = Session.World;
            Character player = world.Player;
            StockMarketDefinition? definition = StockMarketRules.For(Session.Content, player);
            StockInstrumentDefinition? instrument = definition?.Instrument(instrumentId);
            StockQuote? quote = player.Residence == null ? null : world.StockMarketOf(player.Residence.CountryId)?.Quote(instrumentId);
            if (definition == null || instrument == null || quote == null)
            {
                return null;
            }

            units = Math.Max(0, units);
            decimal amount = units * quote.Price;
            decimal fees = StockMarketRules.Fees(definition, amount);
            StockHolding? held = player.Portfolio?.Holding(instrumentId);
            StockMarketRules.Refusal problem = units <= 0 ? StockMarketRules.Refusal.NoUnits
                : buying ? (StockMarketRules.CanTrade(world, Session.Content, player) is StockMarketRules.Refusal r && r != StockMarketRules.Refusal.None ? r
                    : amount + fees > player.Money ? StockMarketRules.Refusal.NoMoney : StockMarketRules.Refusal.None)
                : held == null ? StockMarketRules.Refusal.NoUnits : units > held.Units ? StockMarketRules.Refusal.NotEnough : StockMarketRules.Refusal.None;

            string gainLabel = string.Empty;
            bool gains = true;
            string taxLabel = string.Empty;
            if (!buying && held != null && units > 0 && units <= held.Units)
            {
                decimal gain = amount - fees - (held.Cost * units / held.Units);
                gains = gain >= 0;
                gainLabel = Text(gain >= 0 ? "ui.mercado.ganas" : "ui.mercado.pierdes", MoneyLabel(Math.Abs(gain)));
                double taxRate = Session.Content.GetCountry(player.Residence!.CountryId).Economy?.AnnualTax?.StockGainsTax ?? 0;
                if (gain > 0 && taxRate > 0 && instrument.SoleTax)
                {
                    taxLabel = Text("ui.mercado.impuesto_venta", Percent(taxRate), MoneyLabel(Math.Round(gain * (decimal)taxRate, MidpointRounding.AwayFromZero)));
                }
            }

            string unit = T("ui.mercado.unidades." + instrument.Kind);
            return new MercadoQuoteView(
                buying,
                units,
                MercadoAmount(units, instrument.Kind),
                MercadoPrice(quote.Price),
                MoneyLabel(amount),
                Text("ui.mercado.comision", MoneyLabel(fees), Percent(definition.Commission), Percent(definition.CommissionVat)),
                MoneyLabel(buying ? amount + fees : amount - fees),
                gainLabel,
                gains,
                taxLabel,
                problem == StockMarketRules.Refusal.None,
                problem == StockMarketRules.Refusal.None ? string.Empty : MercadoRefusal(problem, definition));
        }

        /// <summary>Compras a precio de mercado, desde tu cuenta del banco.</summary>
        public BankAnswerView BuyStock(string instrumentId, int units)
        {
            Character player = Session.World.Player;
            StockMarketDefinition? definition = StockMarketRules.For(Session.Content, player);
            StockMarketRules.Refusal refusal = StockMarketRules.Buy(Session.World, Session.Content, player, instrumentId, units);
            if (refusal != StockMarketRules.Refusal.None || definition == null)
            {
                return new BankAnswerView(false, T("ui.mercado.no_se_pudo"), definition == null ? string.Empty : MercadoRefusal(refusal, definition));
            }

            StockTrade trade = player.Portfolio!.Trades[player.Portfolio.Trades.Count - 1];
            return new BankAnswerView(true, Text("ui.mercado.compraste", T(instrumentId)), Text("ui.mercado.compraste_detalle", MoneyLabel(-trade.Amount), MoneyLabel(trade.Fees)));
        }

        /// <summary>Vendes a precio de mercado: la plata llega a tu cuenta del banco.</summary>
        public BankAnswerView SellStock(string instrumentId, int units)
        {
            Character player = Session.World.Player;
            StockMarketDefinition? definition = StockMarketRules.For(Session.Content, player);
            StockMarketRules.Refusal refusal = StockMarketRules.Sell(Session.World, Session.Content, player, instrumentId, units);
            if (refusal != StockMarketRules.Refusal.None || definition == null)
            {
                return new BankAnswerView(false, T("ui.mercado.no_se_pudo"), definition == null ? string.Empty : MercadoRefusal(refusal, definition));
            }

            StockTrade trade = player.Portfolio!.Trades[player.Portfolio.Trades.Count - 1];
            return new BankAnswerView(true, Text("ui.mercado.vendiste", T(instrumentId)),
                Text(trade.Gain >= 0 ? "ui.mercado.vendiste_ganando" : "ui.mercado.vendiste_perdiendo", MoneyLabel(trade.Amount), MoneyLabel(Math.Abs(trade.Gain))));
        }

        private MercadoRowView MercadoRow(StockMarketDefinition definition, StockMarket market, StockInstrumentDefinition instrument, Character player)
        {
            StockQuote quote = market.Quote(instrument.Id)!;
            double week = quote.LastWeekClose <= 0 ? 0 : (double)(quote.Price / quote.LastWeekClose) - 1;
            int units = player.Portfolio?.Holding(instrument.Id)?.Units ?? 0;
            bool yourJob = quote.CompanyId.HasValue && player.Job?.CompanyId == quote.CompanyId;
            return new MercadoRowView(instrument.Id, T(instrument.Id), instrument.Ticker, instrument.Icon ?? string.Empty, T(instrument.SectorId),
                MercadoPrice(quote.Price), MercadoChange(week), units,
                units > 0 ? Text("ui.mercado.tienes", MercadoAmount(units, instrument.Kind)) : string.Empty, yourJob);
        }

        private MercadoHoldingView MercadoHolding(MercadoRowView row, StockInstrumentDefinition instrument, StockQuote quote, StockHolding holding)
        {
            decimal value = holding.Units * quote.Price;
            return new MercadoHoldingView(row,
                MercadoAmount(holding.Units, instrument.Kind),
                MoneyLabel(value),
                MoneyLabel(holding.Cost),
                MercadoSigned(value - holding.Cost),
                MercadoChange(holding.Cost <= 0 ? 0 : (double)((value - holding.Cost) / holding.Cost)));
        }

        private MercadoTradeView MercadoTrade(StockMarketDefinition definition, StockTrade trade)
        {
            string name = T(trade.InstrumentId);
            string unit = T((trade.Units == 1 ? "ui.mercado.unidad." : "ui.mercado.unidades.") + (definition.Instrument(trade.InstrumentId)?.Kind ?? StockInstrumentDefinition.Share));
            string units = MercadoNumber(trade.Units, 0);
            switch (trade.Kind)
            {
                case StockTradeKind.Buy:
                    return new MercadoTradeView(DateLabel(trade.Date), Text("ui.mercado.mov.compra", name),
                        Text("ui.mercado.mov.detalle", units, unit, MercadoPrice(trade.Price), MoneyLabel(trade.Fees)), MercadoSigned(trade.Amount), false);
                case StockTradeKind.Sell:
                    return new MercadoTradeView(DateLabel(trade.Date), Text("ui.mercado.mov.venta", name),
                        Text("ui.mercado.mov.detalle", units, unit, MercadoPrice(trade.Price), MoneyLabel(trade.Fees)), MercadoSigned(trade.Amount), true);
                default:
                    return new MercadoTradeView(DateLabel(trade.Date), Text("ui.mercado.mov.dividendo", name),
                        Text("ui.mercado.mov.dividendo_detalle", units, unit, MercadoPrice(trade.Price)), MercadoSigned(Math.Round(trade.Amount, MidpointRounding.AwayFromZero)), true);
            }
        }

        private string MercadoRefusal(StockMarketRules.Refusal refusal, StockMarketDefinition definition)
        {
            switch (refusal)
            {
                case StockMarketRules.Refusal.Age:
                    return Text("ui.mercado.no.edad", definition.MinAge);
                case StockMarketRules.Refusal.NoAccount:
                    return T("ui.mercado.sin_cuenta");
                case StockMarketRules.Refusal.NoMoney:
                    return T("ui.mercado.no.plata");
                case StockMarketRules.Refusal.NotEnough:
                    return T("ui.mercado.no.tantas");
                case StockMarketRules.Refusal.NoUnits:
                    return T("ui.mercado.no.cantidad");
                default:
                    return T("ui.mercado.no.otro");
            }
        }

        /// <summary>"Remate de lunes a viernes, de 9:30 a 16:00" (en los meses de verano cierra más tarde).</summary>
        private string MercadoSchedule(StockMarketDefinition definition, int month)
        {
            int closes = definition.SummerClosesMinute.HasValue && definition.SummerMonths.Contains(month) ? definition.SummerClosesMinute.Value : definition.ClosesMinute;
            return Text("ui.mercado.horario", MercadoHour(definition.OpensMinute), MercadoHour(closes));
        }

        private static string MercadoHour(int minute) =>
            (minute / 60).ToString(CultureInfo.InvariantCulture) + ":" + (minute % 60).ToString("00", CultureInfo.InvariantCulture);

        /// <summary>El mes en que cae esa semana del año.</summary>
        private static int GameDateMonthOfWeek(int weekOfYear) =>
            new Time.GameDate(Math.Max(0, weekOfYear - 1)).Month;

        /// <summary>"▲ 1,2 % sube", "▼ 0,8 % baja" o "= 0 % igual": la flecha y la palabra, nunca solo el color.</summary>
        private MercadoChangeView MercadoChange(double value)
        {
            var change = new MercadoChangeView(value, string.Empty);
            string key = change.Sign > 0 ? "ui.mercado.sube" : change.Sign < 0 ? "ui.mercado.baja" : "ui.mercado.igual";
            return new MercadoChangeView(value, Text(key, Percent(Math.Abs(value))));
        }

        /// <summary>Un precio: con dos decimales si es menor que mil pesos (como se transa), sin decimales si es mayor.</summary>
        private string MercadoPrice(decimal price) =>
            string.Format(CultureInfo.InvariantCulture, T("ui.dinero"), MercadoNumber(price, price < 1000 ? 2 : 0));

        private string MercadoNumber(decimal number, int decimals)
        {
            var format = new NumberFormatInfo { NumberGroupSeparator = T("ui.separador_miles"), NumberDecimalSeparator = T("ui.separador_decimal"), NumberDecimalDigits = decimals };
            return Math.Round(number, decimals, MidpointRounding.AwayFromZero).ToString("N" + decimals.ToString(CultureInfo.InvariantCulture), format);
        }

        /// <summary>
        /// Los tres gráficos de línea (semana, mes y año). La semana son los últimos cinco cierres
        /// con el de antes (el viernes pasado, si no hay más días guardados); el mes, los días
        /// que se guardan (un mes de bolsa; mientras haya una sola semana, es la semana); el año, los cierres de cada viernes.
        /// </summary>
        private IReadOnlyList<MercadoChartView> MercadoCharts(IReadOnlyList<double> days, IReadOnlyList<double> weeks, double weekBefore, Func<double, string> format)
        {
            int start = Math.Max(0, days.Count - (StockMarket.DaysPerWeek + 1));
            List<double> week = days.Skip(start).ToList();
            if (days.Count <= StockMarket.DaysPerWeek)
            {
                week.Insert(0, weekBefore);
            }

            return new[]
            {
                MercadoChart("semana", week, format),
                MercadoChart("mes", days.Count > StockMarket.DaysPerWeek ? days.ToList() : week, format),
                MercadoChart("ano", weeks.ToList(), format),
            };
        }

        private MercadoChartView MercadoChart(string period, List<double> values, Func<double, string> format)
        {
            double change = values.Count < 2 || values[0] <= 0 ? 0 : (values[values.Count - 1] / values[0]) - 1;
            string range = values.Count == 0 ? string.Empty : Text("ui.mercado.maximo_minimo", format(values.Max()), format(values.Min()));
            return new MercadoChartView(T("ui.mercado.periodo." + period), T("ui.mercado.en_el_periodo." + period), values, MercadoChange(change), range);
        }

        /// <summary>"1 acción", "1.200 acciones", "3 cuotas", "1 dólar".</summary>
        private string MercadoAmount(int units, string kind) =>
            Text("ui.mercado.cantidad", MercadoNumber(units, 0), T((units == 1 ? "ui.mercado.unidad." : "ui.mercado.unidades.") + kind));

        /// <summary>"+$12.300" o "−$4.100".</summary>
        private string MercadoSigned(decimal amount) =>
            (amount >= 0 ? "+" : "−") + MoneyLabel(Math.Abs(amount));
    }
}
