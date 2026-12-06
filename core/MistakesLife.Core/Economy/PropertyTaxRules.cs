using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Los impuestos de tu casa (D7b-3a, sección Casa aprobada por Isaias el 06-12-2026). En Chile, las
    /// contribuciones: el SII le pone a la casa un avalúo fiscal (menor que su precio de mercado); si pasa
    /// el monto exento de las viviendas, se paga una tasa al año sobre lo que pasa, en cuatro cuotas (abril,
    /// junio, septiembre y noviembre), y desde los 65 años la casa donde vives no paga (Ley 21.850). En
    /// Buenos Aires, el ABL de la Ciudad o el Inmobiliario de la Provincia, mes a mes. Lo paga el dueño,
    /// viva ahí o no, y llega por correo una vez al año.
    /// </summary>
    public static class PropertyTaxRules
    {
        /// <summary>Por qué no paga: la casa vale menos que el monto exento, tiene la edad o está jubilado.</summary>
        public enum Exemption
        {
            /// <summary>Paga.</summary>
            None,

            /// <summary>El avalúo no pasa el monto exento.</summary>
            BelowExempt,

            /// <summary>Tiene la edad y vive en la casa (Chile, Ley 21.850).</summary>
            Age,

            /// <summary>Está jubilado y vive en su única casa (ABL de la Ciudad de Buenos Aires).</summary>
            Retired,
        }

        /// <summary>El impuesto de su casa (el de su comuna o el de todo el país), o null si no tiene casa o su país no lo tiene.</summary>
        public static PropertyTaxDefinition? Definition(ContentDatabase content, Character player)
        {
            OwnedHome? home = player.Home;
            List<PropertyTaxDefinition>? taxes = PurchaseRules.Terms(content, player)?.PropertyTaxes;
            if (home == null || taxes == null)
            {
                return null;
            }

            return taxes.FirstOrDefault(t => t.Communes.Contains(home.CommuneId)) ?? taxes.FirstOrDefault(t => t.Communes.Count == 0);
        }

        /// <summary>El avalúo o valuación fiscal de su casa en pesos de hoy (una parte de lo que vale en el mercado).</summary>
        public static decimal Appraisal(World world, ContentDatabase content, Character player, PropertyTaxDefinition tax) =>
            Math.Round(HomeValueRules.Money(world, content, player) * (decimal)tax.AppraisalShare, 0, MidpointRounding.AwayFromZero);

        /// <summary>El monto exento en pesos de hoy (se reajusta con el índice de precios, como el real con el IPC).</summary>
        public static decimal ExemptToday(World world, Character player, PropertyTaxDefinition tax) =>
            PayrollCalculator.ToToday(tax.Exempt, PriceIndex(world, player));

        /// <summary>Si no paga, y por qué.</summary>
        public static Exemption ExemptionOf(World world, ContentDatabase content, Character player, PropertyTaxDefinition tax)
        {
            bool livesThere = HomeKeysRules.LivesInOwnHome(player);
            if (tax.ExemptFromAge is int age && livesThere && player.AgeInYears(world.Date) >= age)
            {
                return Exemption.Age;
            }

            if (tax.ExemptIfRetired && livesThere && player.Pension != null)
            {
                return Exemption.Retired;
            }

            return Appraisal(world, content, player, tax) <= ExemptToday(world, player, tax) ? Exemption.BelowExempt : Exemption.None;
        }

        /// <summary>Lo que paga en el año, en pesos de hoy: cada tramo pone su tasa sobre lo que pasa del monto exento.</summary>
        public static decimal Yearly(World world, ContentDatabase content, Character player, PropertyTaxDefinition tax)
        {
            if (ExemptionOf(world, content, player, tax) != Exemption.None)
            {
                return 0;
            }

            double index = PriceIndex(world, player);
            decimal taxable = Appraisal(world, content, player, tax) - ExemptToday(world, player, tax);
            decimal total = 0;
            decimal from = 0;
            foreach (PropertyTaxBracketDefinition bracket in tax.Brackets)
            {
                decimal to = bracket.UpTo is decimal upTo ? PayrollCalculator.ToToday(upTo, index) : decimal.MaxValue;
                if (taxable <= from)
                {
                    break;
                }

                total += (Math.Min(taxable, to) - from) * (decimal)bracket.Rate;
                from = to;
            }

            return Math.Round(total, 0, MidpointRounding.AwayFromZero);
        }

        /// <summary>Lo que paga en cada mes de cobro (el total del año dividido en sus cuotas).</summary>
        public static decimal Installment(World world, ContentDatabase content, Character player, PropertyTaxDefinition tax) =>
            tax.Months.Count == 0 ? 0 : Math.Round(Yearly(world, content, player, tax) / tax.Months.Count, 0, MidpointRounding.AwayFromZero);

        /// <summary>El próximo mes en que se cobra (1 a 12), contando el de hoy si todavía no se cobra; null si no tiene meses.</summary>
        public static int? NextMonth(GameDate today, PropertyTaxDefinition tax)
        {
            if (tax.Months.Count == 0)
            {
                return null;
            }

            int month = today.Month;
            int next = tax.Months.Where(m => m > month || (m == month && today.IsFirstWeekOfMonth)).DefaultIfEmpty(0).Min();
            return next == 0 ? tax.Months.Min() : next;
        }

        /// <summary>La línea del diario de cada año: "...paga" si paga, "...exenta" si no.</summary>
        public static string Journal(PropertyTaxDefinition tax, bool pays) => "diario." + tax.Id + (pays ? ".paga" : ".exenta");

        /// <summary>
        /// Lo cobra el mes que corresponde (lo llama <see cref="ExpenseSystem"/> la primera semana de cada
        /// mes). El primer mes de cobro del año llega por correo cuánto paga en el año o que está exenta.
        /// </summary>
        public static void Charge(World world, ContentDatabase content, Character player, GameDate date, List<PayslipLine> lines)
        {
            PropertyTaxDefinition? tax = Definition(content, player);
            if (tax == null || !tax.Months.Contains(date.Month))
            {
                return;
            }

            decimal amount = Installment(world, content, player, tax);
            if (date.Month == tax.Months.Min())
            {
                world.WriteJournal(player.Id, Journal(tax, amount > 0));
            }

            if (amount > 0)
            {
                lines.Add(new PayslipLine(tax.Id, amount));
                player.Move(date, tax.Id, -amount);
            }
        }

        private static double PriceIndex(World world, Character player) => world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
    }
}
