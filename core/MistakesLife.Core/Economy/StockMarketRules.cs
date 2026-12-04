using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Randomness;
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

            decimal amount = units * quote.Price;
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
            character.Portfolio.Add(new StockTrade(world.Date, StockTradeKind.Buy, instrumentId, units, quote.Price, fees, 0));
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

            decimal amount = units * quote.Price;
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

            character.Portfolio.Add(new StockTrade(world.Date, StockTradeKind.Sell, instrumentId, units, quote.Price, fees, gain));
            return Refusal.None;
        }

        /// <summary>
        /// Mueve la bolsa una semana: cinco días de remate. Cada día la bolsa entera se mueve
        /// según la fase del ciclo (y cae de una vez el primer día de una recesión o una
        /// crisis); cada instrumento sigue a la bolsa según su beta, sube con la inflación del
        /// país y se mueve además por su cuenta.
        /// </summary>
        public static void SimulateWeek(StockMarket market, StockMarketDefinition definition, string? phaseId, double inflation, GameRandom random)
        {
            StockMarketPhaseDefinition? phase = definition.Phase(phaseId);
            bool entering = market.PhaseId != null && phaseId != market.PhaseId;
            market.PhaseId = phaseId;

            const double days = 52.0 * StockMarket.DaysPerWeek;
            double drift = phase == null ? 0 : Math.Log(1 + phase.RealReturn) / days;
            double sigma = phase == null ? 0 : phase.Volatility / Math.Sqrt(days);
            double prices = Math.Log(1 + inflation) / days;
            market.StartWeek();
            for (int day = 0; day < StockMarket.DaysPerWeek; day++)
            {
                double move = drift + (sigma * Normal(random));
                if (day == 0 && entering && phase != null && phase.EntryDrop > 0)
                {
                    move += Math.Log(1 - phase.EntryDrop);
                }

                market.CloseIndex(market.Index * Math.Exp(prices + move));
                foreach (StockQuote quote in market.Quotes.Values)
                {
                    StockInstrumentDefinition? instrument = definition.Instrument(quote.InstrumentId);
                    if (instrument == null)
                    {
                        continue;
                    }

                    double own = (Math.Log(1 + instrument.OwnRealReturn) / days) + (instrument.Volatility / Math.Sqrt(days) * Normal(random));
                    decimal price = quote.Price * (decimal)Math.Exp(prices + (instrument.Beta * move) + own);
                    quote.Close(Math.Max(0.01m, Math.Round(price, 2, MidpointRounding.AwayFromZero)));
                }
            }

            market.CloseWeek();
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
                quote.Price = Math.Max(0.01m, quote.Price - dividend);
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

                if (world.TryGetCharacter(quote.GeneralManagerId!.Value, out Character? manager) && manager.IsAlive && manager.Job?.CompanyId == company.Id)
                {
                    if (manager.AgeInYears(world.Date) < ManagerRetirementAge)
                    {
                        continue;
                    }

                    // Se jubila: deja el cargo.
                    manager.Job = null;
                    manager.WorkStatus = WorkStatus.Retired;
                }

                quote.GeneralManagerId = NewManager(world, content, company, instrument, world.Random.Fork("bolsa.gerente." + quote.InstrumentId + "." + world.Date.TotalWeeks)).Id;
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

            if (!quote.GeneralManagerId.HasValue)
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

        private static Character NewManager(World world, ContentDatabase content, Company company, StockInstrumentDefinition instrument, GameRandom random)
        {
            // Vive en la ciudad principal del país, en la comuna de más altos ingresos.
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
            world.AddCharacter(person);

            // Llega al cargo más alto de su carrera, en la empresa.
            CareerDefinition career = content.GetCareer(instrument.Careers[0]);
            if (!career.IsOccupation && career.Levels.Count > 0)
            {
                person.AddDegree(career.Levels[career.Levels.Count - 1].Id);
            }

            CareerAreaDefinition area = career.Areas[0];
            CareerPositionDefinition position = area.Ladder[area.Ladder.Count - 1];
            var scope = new EventScope(world, content, person, null, readOnly: true);
            decimal salary = CareerLadder.Salary(scope.SalaryBasisOf(person, career), area, position);
            CompanySizeDefinition? size = country.Economy?.Companies?.Size(company.SizeId);
            if (size != null)
            {
                salary = Math.Round(salary * (decimal)size.SalaryRelative, MidpointRounding.AwayFromZero);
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
