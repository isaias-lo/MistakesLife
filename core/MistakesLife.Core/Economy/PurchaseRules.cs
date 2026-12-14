using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Buscar casa para comprar (D7b-1a, bocetos aprobados por Isaias el 29-11-2026): los avisos de
    /// venta de la app de casas del celular ("Mi Techo" en Chile), con el precio en la unidad del
    /// país (UF), lo que pagarías al mes con un crédito hipotecario y lo que piden los bancos, como
    /// en la vida real: el pie, ganar lo suficiente para que el dividendo no pase de una parte del
    /// sueldo, y llevar un tiempo en el mismo trabajo con contrato. Los datos salen de
    /// "economia.vivienda.comprar" y de "ventas" de cada comuna; aquí solo se aplican.
    /// </summary>
    public static class PurchaseRules
    {
        /// <summary>Lo que se revisa en un aviso de venta, en el orden en que se muestra.</summary>
        public enum Requirement
        {
            /// <summary>Tener el pie (en la cuenta y en tus ahorros).</summary>
            DownPayment,

            /// <summary>Ganar lo suficiente para que el dividendo quepa en la parte del sueldo que aceptan los bancos.</summary>
            Income,

            /// <summary>Llevar los meses que piden en un trabajo con contrato.</summary>
            Seniority,
        }

        /// <summary>Cómo se compra en el país donde vive, o null si ahí todavía no se puede comprar.</summary>
        public static PurchaseTermsDefinition? Terms(ContentDatabase content, Character character) =>
            HousingRules.RulesFor(content, character)?.Purchase;

        /// <summary>Si tiene la app de casas en el celular: la bajó de Vitrina, tiene la edad y su país tiene la app.</summary>
        public static bool HasApp(World world, ContentDatabase content, Character character)
        {
            PurchaseTermsDefinition? terms = Terms(content, character);
            return terms != null && character.Phone != null && character.Phone.Has(terms.AppId) && character.AgeInYears(world.Date) >= terms.AppAge;
        }

        /// <summary>Cuánto vale hoy una unidad (la UF) en pesos: sube con el índice de precios del país.</summary>
        public static decimal UnitValue(World world, ContentDatabase content, Character character)
        {
            PurchaseTermsDefinition terms = Terms(content, character) ?? throw new InvalidOperationException("En su país no se pueden comprar casas.");
            return PayrollCalculator.ToToday(terms.UnitValue, world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1);
        }

        /// <summary>Las comunas del mapa donde hay casas a la venta, en el país donde vive.</summary>
        public static IReadOnlyList<CommuneDefinition> Communes(ContentDatabase content, Character character) =>
            Terms(content, character) == null
                ? Array.Empty<CommuneDefinition>()
                : (IReadOnlyList<CommuneDefinition>)ListingRules.MapCommunes(content, character).Where(c => c.SalePrices.Count > 0).ToList();

        /// <summary>
        /// Los avisos de venta de este mes en una comuna: de cada vivienda que se vende ahí, unos
        /// pocos, con el precio cerca del típico (más arriba o más abajo) y en un piso si es depto.
        /// Salen siempre iguales de la semilla de la partida y del mes: no se guardan.
        /// </summary>
        public static IReadOnlyList<SaleListing> Listings(World world, ContentDatabase content, Character character, string communeId)
        {
            HousingDefinition? housing = HousingRules.RulesFor(content, character);
            PurchaseTermsDefinition? terms = housing?.Purchase;
            CommuneDefinition? commune = ListingRules.Commune(content, character, communeId);
            if (housing == null || terms == null || commune == null)
            {
                return Array.Empty<SaleListing>();
            }

            int month = FreeTimeRules.MonthKey(world.Date);
            string shortCommune = Short(commune.Id, "comuna.");
            var listings = new List<SaleListing>();
            foreach (HousingTypeDefinition type in housing.Types.Where(t => t.Listed && commune.SalePriceOf(t.Id) != null))
            {
                decimal typical = commune.SalePriceOf(type.Id)!.Value;
                for (int i = 0; i < terms.ListingsPerType; i++)
                {
                    string id = $"venta.{shortCommune}.{Short(type.Id, "vivienda.")}.{month}.{i}";
                    var random = new GameRandom(world.Seed ^ GameRandom.StableHash(id));
                    double factor = 1 + (((random.NextDouble() * 2) - 1) * terms.PriceSpread);
                    // Los avisos piden precios redondos: de a 10 unidades (UF 2.810, no UF 2.813).
                    decimal price = Math.Max(10, Math.Round(typical * (decimal)factor / 10, MidpointRounding.AwayFromZero) * 10);
                    int floor = type.BuildingFloors > 0 ? random.NextInt(1, type.BuildingFloors + 1) : 0;
                    listings.Add(new SaleListing(id, commune.Id, type.Id, price, commune.CommonFeeOf(type.Id), floor));
                }
            }

            return listings.OrderBy(l => l.UnitPrice).ThenBy(l => l.Id, StringComparer.Ordinal).ToList();
        }

        /// <summary>El aviso de venta de este mes con ese id, en cualquier comuna; null si ya no está.</summary>
        public static SaleListing? Find(World world, ContentDatabase content, Character character, string listingId) =>
            Communes(content, character)
                .SelectMany(c => Listings(world, content, character, c.Id))
                .FirstOrDefault(l => l.Id == listingId);

        /// <summary>
        /// Lo que costaría comprar con crédito: el pie que elige (desde el mínimo del país), los años
        /// del crédito (y la tasa de un banco, o la del país) y el dividendo de cada mes con sus seguros. El dividendo se calcula en la
        /// unidad con cuota fija (como un crédito hipotecario en UF) y se pasa a pesos de hoy.
        /// </summary>
        public static PurchaseQuote Quote(World world, ContentDatabase content, Character character, SaleListing listing, double downShare, int years, double? annualRate = null)
        {
            PurchaseTermsDefinition terms = Terms(content, character) ?? throw new InvalidOperationException("En su país no se pueden comprar casas.");
            if (downShare < terms.MinDownPayment || downShare > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(downShare), $"El pie va desde {terms.MinDownPayment} hasta 1.");
            }

            if (!terms.TermsYears.Contains(years))
            {
                throw new ArgumentException($"Los bancos no dan créditos a {years} años.", nameof(years));
            }

            decimal unitValue = UnitValue(world, content, character);
            decimal down = Math.Round(listing.UnitPrice * (decimal)downShare, 2, MidpointRounding.AwayFromZero);
            decimal loan = listing.UnitPrice - down;
            decimal unitPayment = loan <= 0 ? 0 : Math.Round(Annuity(loan, annualRate ?? terms.AnnualRate, years * 12) + (loan * (decimal)terms.MonthlyInsurance), 2, MidpointRounding.AwayFromZero);
            decimal payment = Math.Round(unitPayment * unitValue, MidpointRounding.AwayFromZero);
            decimal costs = Math.Round(listing.UnitPrice * unitValue * (decimal)terms.PurchaseCosts, MidpointRounding.AwayFromZero);
            decimal net = ListingRules.NetIncome(character) + PartnerLoanRules.PartnerIncome(world, content, character);
            double share = net > 0 ? (double)(payment / net) : (payment > 0 ? 1 : 0);
            return new PurchaseQuote(listing.UnitPrice, unitValue, downShare, years, down, loan, unitPayment, payment, costs, net, share);
        }

        /// <summary>La cotización con la que el aviso muestra lo que pagarías al mes: pie mínimo y el plazo del aviso.</summary>
        public static PurchaseQuote ListingQuote(World world, ContentDatabase content, Character character, SaleListing listing)
        {
            PurchaseTermsDefinition terms = Terms(content, character) ?? throw new InvalidOperationException("En su país no se pueden comprar casas.");
            return Quote(world, content, character, listing, terms.MinDownPayment, terms.ListingTermYears);
        }

        /// <summary>Lo que tiene para el pie: la plata de la cuenta y lo que lleva en sus metas de ahorro.</summary>
        public static decimal Savings(Character character) =>
            Math.Max(0, character.Money) + (character.Account?.Goals.Sum(g => g.Balance) ?? 0);

        /// <summary>Cuánto pide ganar el banco al mes (líquido) para que el dividendo quepa en la parte del sueldo que acepta.</summary>
        public static decimal IncomeNeeded(ContentDatabase content, Character character, PurchaseQuote quote)
        {
            PurchaseTermsDefinition terms = Terms(content, character)!;
            return Math.Ceiling(quote.Payment / (decimal)terms.MaxPaymentShare / 1000) * 1000;
        }

        /// <summary>Si lleva los meses que piden los bancos en un trabajo con contrato (no informal).</summary>
        public static bool HasSeniority(ContentDatabase content, Character character) =>
            character.Job != null && character.Job.Kind != JobKind.Informal && character.Job.MonthsInJob >= Terms(content, character)!.MonthsInJob;

        /// <summary>Lo que piden para comprar esa vivienda con crédito y si lo cumple, en el orden en que se muestra.</summary>
        public static IReadOnlyList<KeyValuePair<Requirement, bool>> Check(ContentDatabase content, Character character, PurchaseQuote quote) =>
            new[]
            {
                new KeyValuePair<Requirement, bool>(Requirement.DownPayment, Savings(character) >= quote.DownPayment),
                new KeyValuePair<Requirement, bool>(Requirement.Income, quote.Net > 0 && quote.Net >= IncomeNeeded(content, character, quote)),
                new KeyValuePair<Requirement, bool>(Requirement.Seniority, HasSeniority(content, character)),
            };

        /// <summary>La cuota fija de un crédito: lo prestado, la tasa anual (dividida en 12 meses) y los meses.</summary>
        public static decimal Annuity(decimal loan, double annualRate, int months)
        {
            if (months <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(months));
            }

            double rate = annualRate / 12;
            if (rate <= 0)
            {
                return loan / months;
            }

            return (decimal)((double)loan * rate / (1 - Math.Pow(1 + rate, -months)));
        }

        private static string Short(string id, string prefix) => id.StartsWith(prefix, StringComparison.Ordinal) ? id.Substring(prefix.Length) : id;
    }
}
