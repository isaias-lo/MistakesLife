using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Las reglas de la bolsa (la app Mercado), iguales para todo país: qué empresas del
    /// mundo cotizan, cómo se mueven los precios cada día de bolsa, comprar y vender con
    /// la comisión de la corredora más IVA, los dividendos que llegan a tu cuenta y el
    /// gerente general de cada empresa, que es una persona del juego. Los números (horario,
    /// comisión, empresas, cuánto se mueve cada una) vienen de "economia.bolsa" del país.
    /// Las empresas de la bolsa son las mismas donde trabaja la gente: entra a ellas quien
    /// consigue pega en una empresa grande de una carrera que contratan, y aparecen en los
    /// avisos de Vacante.
    /// </summary>
    public static class StockMarketRules
    {
        /// <summary>La app del celular.</summary>
        public const string AppId = "app.mercado";

        /// <summary>
        /// Si tiene Mercado en su celular: la baja cualquiera que tenga celular y la edad de la
        /// corredora, en un país con bolsa (como la app de casas, no hay que instalarla).
        /// </summary>
        public static bool HasApp(World world, ContentDatabase content, Character character)
        {
            StockMarketDefinition? definition = For(content, character);
            return definition != null && character.IsAlive && character.Phone != null && character.AgeInYears(world.Date) >= definition.MinAge;
        }

        /// <summary>El movimiento de la cartola al comprar en la bolsa.</summary>
        public const string BuyMovement = "movimiento.compra_bolsa";

        /// <summary>El movimiento de la cartola al vender en la bolsa.</summary>
        public const string SellMovement = "movimiento.venta_bolsa";

        /// <summary>El movimiento de la cartola cuando llega un dividendo.</summary>
        public const string DividendMovement = "movimiento.dividendo";

        /// <summary>La línea del diario cuando te pagan dividendos (de ahí sale el correo de la corredora).</summary>
        public const string DividendJournal = "diario.bolsa.dividendo";

        /// <summary>La línea del diario cuando se cumple una orden con precio límite (correo de la corredora).</summary>
        public const string OrderFilledJournal = "diario.bolsa.orden_cumplida";

        /// <summary>La línea del diario cuando una orden con precio límite vence sin cumplirse.</summary>
        public const string OrderExpiredJournal = "diario.bolsa.orden_vencida";

        /// <summary>
        /// La línea del diario cuando el precio llegó pero la orden no se pudo cumplir: al comprar
        /// no había plata en tu cuenta, o al vender ya no tenías esas acciones.
        /// </summary>
        public const string OrderVoidJournal = "diario.bolsa.orden_anulada";

        /// <summary>Las líneas del diario de las órdenes con precio límite.</summary>
        public static readonly IReadOnlyList<string> OrderJournals = new[] { OrderFilledJournal, OrderExpiredJournal, OrderVoidJournal };

        /// <summary>El hecho que queda marcado cuando la empresa paga su dividendo (el precio baja en lo mismo).</summary>
        public const string DividendEvent = "bolsa.hecho.dividendo";

        /// <summary>El id con que se marcan los hechos de la bolsa entera (no de una empresa).</summary>
        public const string IndexId = "indice";

        /// <summary>
        /// El hecho de la bolsa entera cuando se desploma al empezar una recesión o una crisis. Si
        /// tienes algo en la bolsa, ese mes el tiempo se detiene (el momento con "fecha": "desplome_bolsa").
        /// </summary>
        public const string CrashEvent = "bolsa.hecho.desplome";

        /// <summary>Lo que puedes hacer en el desplome y la línea del diario que deja cada cosa.</summary>
        public const string CrashHold = "aguantar";

        public const string CrashSell = "vender";

        public const string CrashBuy = "comprar";

        public static readonly IReadOnlyList<string> CrashJournals = new[] { "diario.bolsa.desplome.aguante", "diario.bolsa.desplome.vendi", "diario.bolsa.desplome.compre" };

        /// <summary>El hecho que queda marcado cuando llega otro gerente general.</summary>
        public const string ManagerEvent = "bolsa.hecho.gerente";

        /// <summary>La línea del diario cuando una empresa de la que eres accionista informa un hecho (correo de la corredora).</summary>
        public const string EventJournal = "diario.bolsa.hecho";

        /// <summary>Cuántas órdenes con precio límite puede tener esperando a la vez.</summary>
        public const int MaxOrders = 10;

        /// <summary>Edad mínima y máxima del gerente general al llegar al cargo.</summary>
        public const int ManagerMinAge = 48;

        public const int ManagerMaxAge = 58;

        /// <summary>Edad a la que el gerente general deja el cargo y otra persona llega en su lugar.</summary>
        public const int ManagerRetirementAge = 65;

        /// <summary>Por qué no se pudo comprar o vender (None si se pudo).</summary>
        public enum Refusal
        {
            None,
            NoMarket,
            Unknown,
            Age,
            NoAccount,
            NoUnits,
            NoMoney,
            NotEnough,
            NoPrice,
            TooManyOrders,

            /// <summary>Periodo de bloqueo: dirige la empresa y este mes publica sus resultados (Ley 18.045 art. 16).</summary>
            Blackout,
        }

        /// <summary>La bolsa de ese país, o null si no tiene.</summary>
        public static StockMarketDefinition? Definition(ContentDatabase content, string countryId) =>
            content.Countries.FirstOrDefault(c => c.Id == countryId)?.Economy?.StockMarket;

        /// <summary>La bolsa del país donde vive, o null si no tiene.</summary>
        public static StockMarketDefinition? For(ContentDatabase content, Character character) =>
            character.Residence == null ? null : Definition(content, character.Residence.CountryId);

        /// <summary>
        /// La bolsa del país en la partida. La primera vez la abre: pone los precios iniciales
        /// (en pesos del día) y crea en el mundo las empresas que cotizan, del tamaño más grande
        /// (o toma la que ya existía con ese nombre). Null si el país no tiene bolsa.
        /// </summary>
        public static StockMarket? Ensure(World world, ContentDatabase content, string countryId)
        {
            StockMarket? market = world.StockMarketOf(countryId);
            StockMarketDefinition? definition = Definition(content, countryId);
            if (market != null || definition == null)
            {
                return market;
            }

            double index = world.EconomyOf(countryId)?.PriceIndex ?? 1;
            market = new StockMarket(countryId, definition.InitialIndex);
            string? biggest = content.GetCountry(countryId).Economy?.Companies?.Sizes.LastOrDefault()?.Id;
            foreach (StockInstrumentDefinition instrument in definition.Instruments)
            {
                var quote = new StockQuote(instrument.Id, Math.Round(instrument.InitialPrice * (decimal)index, 2, MidpointRounding.AwayFromZero));
                if (instrument.IsShare && instrument.CompanyNameId != null && instrument.Careers.Count > 0 && biggest != null)
                {
                    Company company = world.Companies.FirstOrDefault(c => c.IsOpen && c.CountryId == countryId && c.NameId == instrument.CompanyNameId)
                        ?? world.CreateCompany(countryId, instrument.Careers[0], biggest, instrument.CompanyNameId);
                    company.SizeId = biggest;
                    quote.CompanyId = company.Id;
                }

                market.Add(quote);
            }

            world.AddStockMarket(market);
            return market;
        }

        /// <summary>La acción de esa empresa si cotiza en la bolsa, o null.</summary>
        public static StockInstrumentDefinition? ListedOf(ContentDatabase content, Company company) =>
            Definition(content, company.CountryId)?.ListedCompany(company.NameId);

        /// <summary>Si esa empresa de la bolsa contrata gente de esa carrera u oficio.</summary>
        public static bool Hires(ContentDatabase content, Company company, string careerId) =>
            ListedOf(content, company)?.Careers.Contains(careerId) == true;

        /// <summary>Las empresas de la bolsa del país, abiertas, que contratan gente de esa carrera.</summary>
        public static List<Company> Hiring(World world, ContentDatabase content, string countryId, string careerId)
        {
            StockMarket? market = Ensure(world, content, countryId);
            if (market == null)
            {
                return new List<Company>();
            }

            return market.Quotes.Values
                .Select(q => world.CompanyById(q.CompanyId))
                .Where(c => c != null && c.IsOpen && Hires(content, c, careerId))
                .Select(c => c!)
                .ToList();
        }

        /// <summary>
        /// Los nombres de empresa de los avisos de una carrera en ese país: los de la carrera
        /// más las empresas de la bolsa que la contratan.
        /// </summary>
        public static IReadOnlyList<string> EmployerNames(ContentDatabase content, string? countryId, CareerDefinition career)
        {
            StockMarketDefinition? definition = countryId == null ? null : Definition(content, countryId);
            if (definition == null)
            {
                return career.CompanyNames;
            }

            var names = career.CompanyNames.ToList();
            foreach (StockInstrumentDefinition instrument in definition.Instruments)
            {
                if (instrument.IsShare && instrument.CompanyNameId != null && instrument.Careers.Contains(career.Id) && !names.Contains(instrument.CompanyNameId))
                {
                    names.Add(instrument.CompanyNameId);
                }
            }

            return names;
        }

        /// <summary>Lo que cobra la corredora por una compra o venta de ese monto: comisión más IVA.</summary>
        public static decimal Fees(StockMarketDefinition definition, decimal amount) =>
            Math.Round(amount * (decimal)definition.Commission * (1 + (decimal)definition.CommissionVat), MidpointRounding.AwayFromZero);

        /// <summary>
        /// El precio límite a tantos pasos de 1 % del precio de hoy (negativo: más barato), con
        /// dos decimales si es menor que mil pesos y sin decimales si es mayor, como se transa.
        /// </summary>
        public static decimal LimitPrice(decimal price, int percentSteps)
        {
            decimal limit = price * (1 + (percentSteps / 100m));
            return Math.Max(0.01m, Math.Round(limit, limit < 1000 ? 2 : 0, MidpointRounding.AwayFromZero));
        }

        /// <summary>Cuántas unidades alcanza a comprar con esa plata, con la comisión incluida.</summary>
        public static int MaxUnits(StockMarketDefinition definition, decimal price, decimal money)
        {
            if (price <= 0 || money <= 0)
            {
                return 0;
            }

            int units = (int)Math.Floor(money / (price * (1 + ((decimal)definition.Commission * (1 + (decimal)definition.CommissionVat)))));
            while (units > 0 && (units * price) + Fees(definition, units * price) > money)
            {
                units--;
            }

            return units;
        }

        /// <summary>Lo que vale hoy todo lo que tiene en la bolsa, en pesos del día.</summary>
        public static decimal Value(World world, Character character)
        {
            StockMarket? market = character.Residence == null ? null : world.StockMarketOf(character.Residence.CountryId);
            if (market == null || character.Portfolio == null)
            {
                return 0;
            }

            return character.Portfolio.Holdings.Sum(h => h.Units * (market.Quote(h.InstrumentId)?.Price ?? 0));
        }

        /// <summary>Si podría comprar ahora (sin mirar cuánto): tiene la edad y una cuenta en el banco.</summary>
        public static Refusal CanTrade(World world, ContentDatabase content, Character character)
        {
            StockMarketDefinition? definition = For(content, character);
            if (definition == null)
            {
                return Refusal.NoMarket;
            }

            if (character.AgeInYears(world.Date) < definition.MinAge)
            {
                return Refusal.Age;
            }

            return character.Account == null ? Refusal.NoAccount : Refusal.None;
        }

        /// <summary>
        /// Compra a precio de mercado: paga las unidades al último precio más la comisión con
        /// IVA, desde su cuenta del banco.
        /// </summary>
        public static Refusal Buy(World world, ContentDatabase content, Character character, string instrumentId, int units)
        {
            Refusal can = CanTrade(world, content, character);
            if (can != Refusal.None)
            {
                return can;
            }

            StockMarketDefinition definition = For(content, character)!;
            StockQuote? quote = Ensure(world, content, character.Residence!.CountryId)!.Quote(instrumentId);
            if (quote == null || definition.Instrument(instrumentId) == null)
            {
                return Refusal.Unknown;
            }

            if (units <= 0)
            {
                return Refusal.NoUnits;
            }

            if (ManagerSuccessionRules.Blackout(world, content, character, instrumentId))
            {
                return Refusal.Blackout;
            }

            return BuyAt(world, definition, character, instrumentId, units, quote.Price);
        }

        /// <summary>Compra a ese precio por unidad, con la comisión, desde su cuenta del banco.</summary>
        private static Refusal BuyAt(World world, StockMarketDefinition definition, Character character, string instrumentId, int units, decimal price)
        {
            decimal amount = units * price;
            decimal fees = Fees(definition, amount);
            if (amount + fees > character.Money)
            {
                return Refusal.NoMoney;
            }

            character.Portfolio ??= new Portfolio(world.Date);
            character.Move(world.Date, BuyMovement, -(amount + fees), instrumentId);
            StockHolding holding = character.Portfolio.Edit(instrumentId);
            holding.Units += units;
            holding.Cost += amount + fees;
            character.Portfolio.Add(new StockTrade(world.Date, StockTradeKind.Buy, instrumentId, units, price, fees, 0));
            return Refusal.None;
        }

        /// <summary>
        /// Vende a precio de mercado. Lo que gana (lo recibido menos lo que costaron, con las
        /// comisiones) queda en sus ingresos del año y paga el impuesto único al declarar.
        /// </summary>
        public static Refusal Sell(World world, ContentDatabase content, Character character, string instrumentId, int units)
        {
            StockMarketDefinition? definition = For(content, character);
            StockQuote? quote = character.Residence == null ? null : world.StockMarketOf(character.Residence.CountryId)?.Quote(instrumentId);
            StockInstrumentDefinition? instrument = definition?.Instrument(instrumentId);
            if (definition == null || quote == null || instrument == null)
            {
                return Refusal.NoMarket;
            }

            StockHolding? holding = character.Portfolio?.Holding(instrumentId);
            if (holding == null || units <= 0)
            {
                return Refusal.NoUnits;
            }

            if (units > holding.Units)
            {
                return Refusal.NotEnough;
            }

            if (ManagerSuccessionRules.Blackout(world, content, character, instrumentId))
            {
                return Refusal.Blackout;
            }

            return SellAt(world, definition, instrument, character, holding, units, quote.Price);
        }

        /// <summary>Vende a ese precio por unidad; lo que gana queda para el impuesto único.</summary>
        private static Refusal SellAt(World world, StockMarketDefinition definition, StockInstrumentDefinition instrument, Character character, StockHolding holding, int units, decimal price)
        {
            string instrumentId = holding.InstrumentId;
            decimal amount = units * price;
            decimal fees = Fees(definition, amount);
            decimal cost = units == holding.Units ? holding.Cost : Math.Round(holding.Cost * units / holding.Units, 2, MidpointRounding.AwayFromZero);
            decimal gain = amount - fees - cost;
            holding.Units -= units;
            holding.Cost -= cost;
            character.Portfolio!.Clean();
            character.Move(world.Date, SellMovement, amount - fees, instrumentId);
            if (instrument.SoleTax)
            {
                character.IncomeFor(world.Date.Year).StockGains += gain;
            }

            character.Portfolio.Add(new StockTrade(world.Date, StockTradeKind.Sell, instrumentId, units, price, fees, gain));
            return Refusal.None;
        }

        /// <summary>
        /// Deja una orden con precio límite: comprar solo si el precio baja hasta
        /// <paramref name="limitPrice"/>, o vender solo si sube hasta él. Al dejarla se revisa
        /// que hoy alcance la plata (o que tenga esas acciones sin otra orden de venta encima);
        /// la plata no se aparta: se cobra el día que se cumple.
        /// </summary>
        public static Refusal PlaceOrder(World world, ContentDatabase content, Character character, StockTradeKind kind, string instrumentId, int units, decimal limitPrice)
        {
            Refusal can = CanTrade(world, content, character);
            if (can != Refusal.None)
            {
                return can;
            }

            StockMarketDefinition definition = For(content, character)!;
            if (Ensure(world, content, character.Residence!.CountryId)!.Quote(instrumentId) == null || definition.Instrument(instrumentId) == null || kind == StockTradeKind.Dividend)
            {
                return Refusal.Unknown;
            }

            if (units <= 0)
            {
                return Refusal.NoUnits;
            }

            if (limitPrice <= 0)
            {
                return Refusal.NoPrice;
            }

            if (ManagerSuccessionRules.Blackout(world, content, character, instrumentId))
            {
                return Refusal.Blackout;
            }

            if (character.Portfolio != null && character.Portfolio.Orders.Count >= MaxOrders)
            {
                return Refusal.TooManyOrders;
            }

            if (kind == StockTradeKind.Buy)
            {
                decimal amount = units * limitPrice;
                if (amount + Fees(definition, amount) > character.Money)
                {
                    return Refusal.NoMoney;
                }
            }
            else
            {
                StockHolding? holding = character.Portfolio?.Holding(instrumentId);
                if (holding == null)
                {
                    return Refusal.NoUnits;
                }

                if (units > holding.Units - character.Portfolio!.UnitsInSellOrders(instrumentId))
                {
                    return Refusal.NotEnough;
                }
            }

            character.Portfolio ??= new Portfolio(world.Date);
            character.Portfolio.AddOrder(new StockOrder(world.Date, kind, instrumentId, units, Math.Round(limitPrice, 2, MidpointRounding.AwayFromZero)));
            return Refusal.None;
        }

        /// <summary>Retira una orden que todavía espera (no cobra nada).</summary>
        public static bool CancelOrder(Character character, StockOrder order) => character.Portfolio?.RemoveOrder(order) ?? false;

        /// <summary>
        /// Después de mover la bolsa una semana, revisa las órdenes con precio límite de quienes
        /// viven en el país: cada una se cumple al cierre del primer día de esta semana que llegó
        /// a su precio (al comprar, al precio de ese cierre, que es igual o menor al tuyo; al
        /// vender, igual o mayor). Si el precio llegó pero no había plata o ya no tenía las
        /// acciones, se anula; si pasó su plazo sin llegar, vence. Cada caso escribe su línea en
        /// el diario, de donde sale el correo de la corredora.
        /// </summary>
        public static void FillOrders(World world, StockMarket market, StockMarketDefinition definition) => FillOrders(world, null, market, definition);

        /// <summary>
        /// Igual, y con el contenido se revisa el periodo de bloqueo: la orden de quien dirige la
        /// empresa en el mes de sus resultados se anula (la corredora no la puede cumplir).
        /// </summary>
        public static void FillOrders(World world, ContentDatabase? content, StockMarket market, StockMarketDefinition definition)
        {
            foreach (Character character in world.Characters.Where(c => c.IsAlive && c.Portfolio != null && c.Portfolio.Orders.Count > 0 && c.Residence?.CountryId == market.CountryId).OrderBy(c => c.Id).ToList())
            {
                bool filled = false;
                bool voided = false;
                bool expired = false;
                foreach (StockOrder order in character.Portfolio!.Orders.ToList())
                {
                    StockQuote? quote = market.Quote(order.InstrumentId);
                    StockInstrumentDefinition? instrument = definition.Instrument(order.InstrumentId);
                    if (quote == null || instrument == null)
                    {
                        character.Portfolio.RemoveOrder(order);
                        voided = true;
                        continue;
                    }

                    decimal? price = null;
                    int first = Math.Max(0, quote.DayCloses.Count - StockMarket.DaysPerWeek);
                    for (int day = first; day < quote.DayCloses.Count && price == null; day++)
                    {
                        if (order.FillsAt(quote.DayCloses[day]))
                        {
                            price = quote.DayCloses[day];
                        }
                    }

                    if (price.HasValue)
                    {
                        character.Portfolio.RemoveOrder(order);
                        Refusal done;
                        if (content != null && ManagerSuccessionRules.Blackout(world, content, character, order.InstrumentId))
                        {
                            done = Refusal.Blackout;
                        }
                        else if (order.Kind == StockTradeKind.Buy)
                        {
                            done = BuyAt(world, definition, character, order.InstrumentId, order.Units, price.Value);
                        }
                        else
                        {
                            StockHolding? holding = character.Portfolio.Holding(order.InstrumentId);
                            done = holding == null || holding.Units < order.Units ? Refusal.NotEnough : SellAt(world, definition, instrument, character, holding, order.Units, price.Value);
                        }

                        filled |= done == Refusal.None;
                        voided |= done != Refusal.None;
                    }
                    else if (world.Date.WeeksSince(order.Placed) >= definition.OrderWeeks)
                    {
                        character.Portfolio.RemoveOrder(order);
                        expired = true;
                    }
                }

                if (filled)
                {
                    world.WriteJournal(character.Id, OrderFilledJournal);
                }

                if (voided)
                {
                    world.WriteJournal(character.Id, OrderVoidJournal);
                }

                if (expired)
                {
                    world.WriteJournal(character.Id, OrderExpiredJournal);
                }
            }
        }

        /// <summary>
        /// Mueve la bolsa una semana: cinco días de remate. Cada día la bolsa entera se mueve
        /// según la fase del ciclo (y cae de una vez el primer día de una recesión o una
        /// crisis); cada instrumento sigue a la bolsa según su beta, sube con la inflación del
        /// país y se mueve además por su cuenta.
        /// </summary>
        public static void SimulateWeek(StockMarket market, StockMarketDefinition definition, string? phaseId, double inflation, GameRandom random, GameDate? date = null)
        {
            // Los hechos de la semana se decidieron la semana pasada (y quienes trabajan ahí ya
            // lo sabían); ahora se deciden los de la semana que viene. A cada empresa le puede
            // pasar uno por semana, en un día de bolsa. Se sortean aparte para que agregar un
            // hecho no cambie cómo se mueve el resto.
            var happenings = new Dictionary<string, (int Day, string EventId, double Effect)>();
            if (date.HasValue)
            {
                foreach (StockUpcomingEvent upcoming in market.TakeUpcoming(date.Value))
                {
                    if (!happenings.ContainsKey(upcoming.InstrumentId))
                    {
                        happenings[upcoming.InstrumentId] = (upcoming.WeekDay, upcoming.EventId, upcoming.Effect);
                    }
                }

                GameDate next = date.Value.AddWeeks(1);
                GameRandom luck = random.Fork("hechos");
                foreach (StockQuote quote in market.Quotes.Values)
                {
                    if (definition.Instrument(quote.InstrumentId)?.IsShare != true)
                    {
                        continue;
                    }

                    foreach (StockEventDefinition happening in definition.Events)
                    {
                        if ((happening.Weeks.Count > 0 && !happening.Weeks.Contains(next.WeekOfYear)) || luck.NextDouble() >= happening.ProbabilityIn(phaseId))
                        {
                            continue;
                        }

                        int day = (int)Math.Floor(luck.NextDouble() * StockMarket.DaysPerWeek);
                        double effect = happening.MinEffect + (luck.NextDouble() * (happening.MaxEffect - happening.MinEffect));
                        market.AddUpcoming(new StockUpcomingEvent(next, Math.Min(day, StockMarket.DaysPerWeek - 1), quote.InstrumentId, happening.Id, effect));
                        break;
                    }
                }
            }

            StockMarketPhaseDefinition? phase = definition.Phase(phaseId);
            bool entering = market.PhaseId != null && phaseId != market.PhaseId;
            market.PhaseId = phaseId;

            const double days = 52.0 * StockMarket.DaysPerWeek;
            double drift = phase == null ? 0 : Math.Log(1 + phase.RealReturn) / days;
            double sigma = phase == null ? 0 : phase.Volatility / Math.Sqrt(days);
            double prices = Math.Log(1 + inflation) / days;
            for (int day = 0; day < StockMarket.DaysPerWeek; day++)
            {
                double move = drift + (sigma * Normal(random));
                if (day == 0 && entering && phase != null && phase.EntryDrop > 0)
                {
                    move += Math.Log(1 - phase.EntryDrop);
                }

                double indexBefore = market.Index;
                market.CloseIndex(market.Index * Math.Exp(prices + move));
                if (day == 0 && entering && phase != null && phase.EntryDrop > 0 && date.HasValue)
                {
                    market.AddEvent(new StockMarketEvent(date.Value, market.DaysClosed - 1, IndexId, CrashEvent, indexBefore <= 0 ? 0 : (market.Index / indexBefore) - 1));
                }

                foreach (StockQuote quote in market.Quotes.Values)
                {
                    StockInstrumentDefinition? instrument = definition.Instrument(quote.InstrumentId);
                    if (instrument == null)
                    {
                        continue;
                    }

                    double own = (Math.Log(1 + instrument.OwnRealReturn) / days) + (instrument.Volatility / Math.Sqrt(days) * Normal(random));
                    bool happens = happenings.TryGetValue(quote.InstrumentId, out var happening) && happening.Day == day;
                    if (happens)
                    {
                        own += Math.Log(1 + happening.Effect);
                    }

                    decimal price = quote.Price * (decimal)Math.Exp(prices + (instrument.Beta * move) + own);
                    quote.Close(Math.Max(0.01m, Math.Round(price, 2, MidpointRounding.AwayFromZero)));
                    if (happens)
                    {
                        market.AddEvent(new StockMarketEvent(date!.Value, market.DaysClosed - 1, quote.InstrumentId, happening.EventId, quote.DayChange));
                    }
                }
            }

            market.CloseWeek();
        }

        /// <summary>Si esta semana la bolsa de su país se desplomó y tiene algo en ella (pasa el momento del desplome).</summary>
        public static bool CrashedNow(World world, Character character)
        {
            StockMarket? market = character.Residence == null ? null : world.StockMarketOf(character.Residence.CountryId);
            return market != null && character.Portfolio != null && character.Portfolio.Holdings.Any()
                && market.Events.Any(e => e.EventId == CrashEvent && e.Date == world.Date);
        }

        /// <summary>La acción de la empresa donde trabaja, si es de la bolsa de su país; null si no.</summary>
        public static StockQuote? EmployerQuote(World world, Character character)
        {
            int? companyId = character.Job?.CompanyId;
            StockMarket? market = character.Residence == null || !companyId.HasValue ? null : world.StockMarketOf(character.Residence.CountryId);
            return market?.Quotes.Values.FirstOrDefault(q => q.CompanyId == companyId);
        }

        /// <summary>
        /// El hecho que informó esta semana la empresa de la bolsa donde trabaja (resultados, huelga,
        /// multa, contrato, compra), o null. El dividendo y el cambio de gerente no cuentan: no
        /// cambian nada en tu pega (Mercado, parte 3d).
        /// </summary>
        public static string? EmployerEventNow(World world, Character character)
        {
            StockQuote? quote = EmployerQuote(world, character);
            StockMarket? market = quote == null ? null : world.StockMarketOf(character.Residence!.CountryId);
            return market?.Events.LastOrDefault(e => e.Date == world.Date && e.InstrumentId == quote!.InstrumentId && e.EventId != DividendEvent && e.EventId != ManagerEvent)?.EventId;
        }

        /// <summary>Vende todas las acciones que tiene de la empresa donde trabaja (y retira sus órdenes de venta de ellas).</summary>
        public static void SellEmployerShares(World world, ContentDatabase content, Character character)
        {
            StockQuote? quote = EmployerQuote(world, character);
            StockHolding? holding = quote == null ? null : character.Portfolio?.Holding(quote.InstrumentId);
            if (holding == null)
            {
                return;
            }

            foreach (StockOrder order in character.Portfolio!.Orders.Where(o => o.Kind == StockTradeKind.Sell && o.InstrumentId == holding.InstrumentId).ToList())
            {
                character.Portfolio.RemoveOrder(order);
            }

            Sell(world, content, character, holding.InstrumentId, holding.Units);
        }

        /// <summary>
        /// Lo que hace en el desplome: aguantar (no toca nada), vender todo lo que tiene a precio de
        /// mercado (y retirar sus órdenes de venta) o comprar más del fondo de la bolsa del país con
        /// la parte de su plata que dice <see cref="StockMarketDefinition.CrashBuyShare"/>. Cada cosa
        /// deja su línea en el diario (y de ahí, el mensaje de su gente).
        /// </summary>
        public static void ReactToCrash(World world, ContentDatabase content, Character character, string reaction)
        {
            StockMarketDefinition? definition = For(content, character);
            switch (reaction)
            {
                case CrashSell:
                    foreach (StockHolding holding in character.Portfolio?.Holdings.ToList() ?? new List<StockHolding>())
                    {
                        Sell(world, content, character, holding.InstrumentId, holding.Units);
                    }

                    foreach (StockOrder order in character.Portfolio?.Orders.Where(o => o.Kind == StockTradeKind.Sell).ToList() ?? new List<StockOrder>())
                    {
                        character.Portfolio!.RemoveOrder(order);
                    }

                    world.WriteJournal(character.Id, CrashJournals[1]);
                    return;
                case CrashBuy:
                    string? fund = definition?.IndexFund;
                    StockQuote? quote = fund == null || character.Residence == null ? null : world.StockMarketOf(character.Residence.CountryId)?.Quote(fund);
                    if (definition != null && fund != null && quote != null)
                    {
                        int units = MaxUnits(definition, quote.Price, Math.Max(0, character.Money) * (decimal)definition.CrashBuyShare);
                        if (units > 0)
                        {
                            Buy(world, content, character, fund, units);
                        }
                    }

                    world.WriteJournal(character.Id, CrashJournals[2]);
                    return;
                default:
                    world.WriteJournal(character.Id, CrashJournals[0]);
                    return;
            }
        }

        /// <summary>
        /// A quien tiene acciones de una empresa que informó un hecho esa semana le escribe la
        /// corredora (una línea del diario por semana). El dividendo y la junta no, porque tienen su propio correo.
        /// </summary>
        public static void ReportEvents(World world, StockMarket market, GameDate week)
        {
            var reported = new HashSet<string>(market.Events.Where(e => e.Date == week && e.EventId != DividendEvent && e.EventId != StockMeetingRules.MeetingEvent).Select(e => e.InstrumentId), StringComparer.Ordinal);
            if (reported.Count == 0)
            {
                return;
            }

            foreach (Character character in world.Characters.Where(c => c.IsAlive && c.Portfolio != null && c.Residence?.CountryId == market.CountryId).OrderBy(c => c.Id).ToList())
            {
                if (character.Portfolio!.Holdings.Any(h => reported.Contains(h.InstrumentId)))
                {
                    world.WriteJournal(character.Id, EventJournal);
                }
            }
        }

        /// <summary>
        /// El dividendo del año: cada empresa reparte su parte del precio por acción (y su precio
        /// baja en lo mismo), y a quien tiene acciones le llega a su cuenta, con correo de la corredora.
        /// </summary>
        public static void PayDividends(World world, StockMarket market, StockMarketDefinition definition)
        {
            var perShare = new Dictionary<string, decimal>();
            foreach (StockQuote quote in market.Quotes.Values)
            {
                double yield = definition.Instrument(quote.InstrumentId)?.DividendYield ?? 0;
                if (yield <= 0)
                {
                    continue;
                }

                decimal dividend = Math.Round(quote.Price * (decimal)yield, 2, MidpointRounding.AwayFromZero);
                quote.LastDividend = dividend;
                double drop = quote.Price <= 0 ? 0 : -(double)(Math.Min(dividend, quote.Price) / quote.Price);
                quote.Price = Math.Max(0.01m, quote.Price - dividend);
                market.AddEvent(new StockMarketEvent(world.Date, Math.Max(0, market.DaysClosed - 1), quote.InstrumentId, DividendEvent, drop));
                perShare[quote.InstrumentId] = dividend;
            }

            foreach (Character character in world.Characters.Where(c => c.IsAlive && c.Portfolio != null && c.Residence?.CountryId == market.CountryId).OrderBy(c => c.Id).ToList())
            {
                bool paid = false;
                foreach (StockHolding holding in character.Portfolio!.Holdings.ToList())
                {
                    if (!perShare.TryGetValue(holding.InstrumentId, out decimal dividend))
                    {
                        continue;
                    }

                    decimal amount = Math.Round(holding.Units * dividend, MidpointRounding.AwayFromZero);
                    if (amount <= 0)
                    {
                        continue;
                    }

                    character.Move(world.Date, DividendMovement, amount, holding.InstrumentId);
                    character.Portfolio.Add(new StockTrade(world.Date, StockTradeKind.Dividend, holding.InstrumentId, holding.Units, dividend, 0, 0));
                    paid = true;
                }

                if (paid)
                {
                    world.WriteJournal(character.Id, DividendJournal);
                }
            }
        }

        /// <summary>
        /// Cada empresa de la bolsa tiene un gerente general, una persona del mundo con nombre y
        /// cara. Aparece la primera vez que alguien la mira (<see cref="ManagerFor"/>), para no
        /// llenar el mundo de gente que nadie conoce. Desde ahí, si se jubila (a los 65), se va o
        /// muere, llega otra persona en su lugar.
        /// </summary>
        public static void EnsureManagers(World world, ContentDatabase content, StockMarket market, StockMarketDefinition definition)
        {
            foreach (StockQuote quote in market.Quotes.Values.Where(q => q.GeneralManagerId.HasValue))
            {
                Company? company = world.CompanyById(quote.CompanyId);
                StockInstrumentDefinition? instrument = definition.Instrument(quote.InstrumentId);
                if (company == null || !company.IsOpen || instrument == null || instrument.Careers.Count == 0)
                {
                    continue;
                }

                if (quote.Succession?.IsOpen == true)
                {
                    // El directorio está buscando: el gerente que se va se queda hasta que decida.
                    continue;
                }

                GameRandom random = world.Random.Fork("bolsa.gerente." + quote.InstrumentId + "." + world.Date.TotalWeeks);
                if (world.TryGetCharacter(quote.GeneralManagerId!.Value, out Character? manager) && manager.IsAlive && manager.Job?.CompanyId == company.Id)
                {
                    if (manager.Id == world.PlayerId)
                    {
                        // Tu cargo no lo cambia el azar: tú decides cuándo irte.
                        continue;
                    }

                    bool retiring = manager.AgeInYears(world.Date) >= ManagerRetirementAge;
                    bool leaving = !retiring && definition.GeneralManager != null
                        && world.Random.Fork("bolsa.gerente.sale." + quote.InstrumentId + "." + world.Date.TotalWeeks).Chance(definition.GeneralManager.LeavePerYear / GameDate.WeeksPerYear);
                    if (!retiring && !leaving)
                    {
                        continue;
                    }

                    if (ManagerSuccessionRules.TryOpen(world, content, market, definition, quote, company, manager, random))
                    {
                        continue;
                    }

                    // Se jubila o se va: deja el cargo.
                    manager.Job = null;
                    manager.WorkStatus = retiring ? WorkStatus.Retired : WorkStatus.Unemployed;
                }
                else if (ManagerSuccessionRules.TryOpen(world, content, market, definition, quote, company, null, random))
                {
                    continue;
                }

                quote.GeneralManagerId = NewManager(world, content, company, instrument, random).Id;
                market.AddEvent(new StockMarketEvent(world.Date, Math.Max(0, market.DaysClosed - 1), quote.InstrumentId, ManagerEvent, 0));
            }
        }

        /// <summary>
        /// El gerente general de esa empresa de la bolsa. Si todavía nadie lo había conocido,
        /// llega ahora. Null si la empresa no cotiza.
        /// </summary>
        public static Character? ManagerFor(World world, ContentDatabase content, Company company)
        {
            StockMarketDefinition? definition = Definition(content, company.CountryId);
            StockQuote? quote = world.StockMarketOf(company.CountryId)?.Quotes.Values.FirstOrDefault(q => q.CompanyId == company.Id);
            StockInstrumentDefinition? instrument = quote == null ? null : definition?.Instrument(quote.InstrumentId);
            if (quote == null || instrument == null || instrument.Careers.Count == 0 || !company.IsOpen)
            {
                return null;
            }

            if (!quote.GeneralManagerId.HasValue && quote.Succession?.IsOpen != true)
            {
                quote.GeneralManagerId = NewManager(world, content, company, instrument, world.Random.Fork("bolsa.gerente." + quote.InstrumentId + "." + world.Date.TotalWeeks)).Id;
            }

            EnsureManagers(world, content, world.StockMarketOf(company.CountryId)!, definition!);
            return ManagerOf(world, company);
        }

        /// <summary>Si esa persona es hoy gerente general de una empresa de la bolsa (su pega la maneja la bolsa).</summary>
        public static bool IsManager(World world, Character person) =>
            person.Job?.CompanyId is int companyId
            && world.CompanyById(companyId) is Company company
            && world.StockMarketOf(company.CountryId)?.Quotes.Values.Any(q => q.CompanyId == companyId && q.GeneralManagerId == person.Id) == true;

        /// <summary>El gerente general de esa empresa, o null si no cotiza o todavía no tiene.</summary>
        public static Character? ManagerOf(World world, Company company)
        {
            StockQuote? quote = world.StockMarketOf(company.CountryId)?.Quotes.Values.FirstOrDefault(q => q.CompanyId == company.Id);
            return quote?.GeneralManagerId is int id && world.TryGetCharacter(id, out Character? manager) ? manager : null;
        }

        /// <summary>Un gerente general nuevo para esa empresa: una persona del mundo puesta en el cargo.</summary>
        internal static Character NewManager(World world, ContentDatabase content, Company company, StockInstrumentDefinition instrument, GameRandom random)
        {
            Character person = NewExecutive(world, content, company, random);
            world.AddCharacter(person);
            return PlaceManager(world, content, company, instrument, person, random);
        }

        /// <summary>
        /// Una persona de las que dirigen empresas grandes, todavía sin agregar al mundo: vive en la
        /// ciudad principal del país, en la comuna de más altos ingresos, con la edad de quien llega
        /// a gerente general.
        /// </summary>
        internal static Character NewExecutive(World world, ContentDatabase content, Company company, GameRandom random)
        {
            CountryDefinition country = content.GetCountry(company.CountryId);
            CityDefinition city = country.Cities[0];
            CommuneDefinition commune = city.Communes.OrderByDescending(c => c.HouseholdLevelMax).First();
            Sex sex = WorldFactory.RandomSex(random);
            string firstName = random.Pick(sex == Sex.Female ? country.Names.Female : country.Names.Male);
            string lastName = WorldFactory.Surnames(country, random.Pick(country.Names.Surnames), random.Pick(country.Names.Surnames));
            int age = random.NextInt(ManagerMinAge, ManagerMaxAge + 1);
            Character person = WorldFactory.NewPerson(world, random, firstName, lastName, sex, WorldFactory.BirthDateForAge(world.Date, age, random));
            person.Residence = new Residence(country.Id, city.Id, commune.Id);
            person.HouseholdLevel = commune.HouseholdLevelMax;
            Life.Diversity.AssignAtBirth(person, country, random);
            return person;
        }

        /// <summary>
        /// Pone a esa persona como gerente general de la empresa: el cargo que nombra el directorio en
        /// la carrera de la empresa (o el más alto de su escalera, si la carrera no lo tiene), con el
        /// sueldo de la gerencia del país (o el del cargo, según el tamaño de la empresa).
        /// </summary>
        internal static Character PlaceManager(World world, ContentDatabase content, Company company, StockInstrumentDefinition instrument, Character person, GameRandom random)
        {
            CountryDefinition country = content.GetCountry(company.CountryId);
            CareerDefinition career = content.GetCareer(instrument.Careers[0]);
            if (!career.IsOccupation && career.Levels.Count > 0)
            {
                string degree = career.Levels[career.Levels.Count - 1].Id;
                if (!person.Degrees.Contains(degree))
                {
                    person.AddDegree(degree);
                }
            }

            CareerAreaDefinition area = career.Areas[0];
            CareerPositionDefinition position = area.BoardPosition ?? area.Ladder[area.Ladder.Count - 1];
            var scope = new EventScope(world, content, person, null, readOnly: true);
            decimal salary = CareerLadder.Salary(scope.SalaryBasisOf(person, career), area, position);
            CompanySizeDefinition? size = country.Economy?.Companies?.Size(company.SizeId);
            if (size != null)
            {
                salary = Math.Round(salary * (decimal)size.SalaryRelative, MidpointRounding.AwayFromZero);
            }

            if (position.ByBoard && Definition(content, company.CountryId)?.GeneralManager is GeneralManagerDefinition rules)
            {
                salary = rules.Salary;
            }

            double priceIndex = world.EconomyOf(country.Id)?.PriceIndex ?? 1;
            Job job = CareerLadder.Place(person, JobKind.Employee, salary, priceIndex, area, position);
            job.CompanyId = company.Id;
            job.MonthsInPosition = random.NextInt(6, 60);
            person.Job = job;
            person.WorkStatus = WorkStatus.Working;
            return person;
        }

        /// <summary>Un número al azar con distribución normal (media 0, desviación 1), del azar de la partida.</summary>
        private static double Normal(GameRandom random)
        {
            double u1 = 1.0 - random.NextDouble();
            double u2 = random.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }
    }
}
