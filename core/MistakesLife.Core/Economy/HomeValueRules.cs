using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Cuánto vale tu casa hoy (D7b-3a, sección Casa aprobada por Isaias el 06-12-2026): el precio que
    /// pagaste, movido año a año por el índice de precios de vivienda del país, en la unidad en que se
    /// venden las casas (UF o dólar). Cada año del juego tiene su alza para todo el país: el típico del
    /// índice real, un poco mejor o peor, sacado de la semilla de la partida (no se guarda). Como en la
    /// vida real, el valor se muestra como un rango: solo se sabe de verdad al vender.
    /// </summary>
    public static class HomeValueRules
    {
        /// <summary>Los textos de la sección Casa (para revisar que existan).</summary>
        public static readonly string[] TextKeys =
        {
            "ui.casa.titulo", "ui.casa.vale", "ui.casa.rango", "ui.casa.tuyo", "ui.casa.del_banco", "ui.casa.sin_deuda", "ui.casa.vives_aqui",
            "ui.casa.te_mudas", "ui.casa.no_vives_aqui", "ui.casa.quedan_anos", "ui.casa.quedan_anos_meses", "ui.casa.dividendo_al_dia",
            "ui.casa.dividendo_atrasado", "ui.casa.impuesto.exenta", "ui.casa.impuesto.bajo_tope", "ui.casa.impuesto.por_edad",
            "ui.casa.impuesto.jubilado", "ui.casa.impuesto.cuotas", "ui.casa.impuesto.al_mes", "ui.casa.avaluo.nota", "ui.casa.mercado",
            "ui.casa.mercado.subio", "ui.casa.mercado.bajo", "ui.casa.papeles", "ui.casa.arriendas",
        };

        /// <summary>Cómo cambia el valor de las casas en el país donde vive, o null si el país no lo tiene.</summary>
        public static HomeValueDefinition? Definition(ContentDatabase content, Character player) =>
            PurchaseRules.Terms(content, player)?.HomeValue;

        /// <summary>Cuánto subieron (o bajaron) las casas del país en un año del juego: 0.029 = 2,9 %.</summary>
        public static double YearChange(World world, string countryId, HomeValueDefinition definition, int year)
        {
            var random = new GameRandom(world.Seed ^ GameRandom.StableHash($"mercado.casas.{countryId}.{year}"));
            return definition.AnnualRise + (((random.NextDouble() * 2) - 1) * definition.AnnualSpread);
        }

        /// <summary>
        /// Cuánto se multiplicó el valor de una casa entre dos semanas: cada año del juego pone su alza en la
        /// parte del año que alcanzó a correr.
        /// </summary>
        public static double Factor(World world, string countryId, HomeValueDefinition definition, GameDate from, GameDate to)
        {
            double factor = 1;
            int week = from.TotalWeeks;
            while (week < to.TotalWeeks)
            {
                var date = new GameDate(week);
                int endOfYear = (date.Year * GameDate.WeeksPerYear);
                int until = Math.Min(endOfYear, to.TotalWeeks);
                double part = (until - week) / (double)GameDate.WeeksPerYear;
                factor *= Math.Pow(1 + YearChange(world, countryId, definition, date.Year), part);
                week = until;
            }

            return factor;
        }

        /// <summary>Cuánto vale hoy su casa en la unidad del país (UF, dólares), redondeado de a 10 como un aviso; null sin casa.</summary>
        public static decimal? Units(World world, ContentDatabase content, Character player)
        {
            OwnedHome? home = player.Home;
            if (home == null)
            {
                return null;
            }

            decimal bought = home.Purchase.AgreedUnitPrice;
            HomeValueDefinition? definition = Definition(content, player);
            if (definition == null)
            {
                return bought;
            }

            double factor = Factor(world, player.Residence!.CountryId, definition, home.KeysDate, world.Date);
            return Math.Round(bought * (decimal)factor / 10, MidpointRounding.AwayFromZero) * 10;
        }

        /// <summary>Lo menos y lo más que podría valer hoy (el rango que se muestra), en la unidad del país.</summary>
        public static (decimal Low, decimal High) Range(World world, ContentDatabase content, Character player)
        {
            decimal value = Units(world, content, player) ?? 0;
            decimal range = (decimal)(Definition(content, player)?.Range ?? 0);
            return (Round10(value * (1 - range)), Round10(value * (1 + range)));
        }

        /// <summary>Cuánto vale hoy su casa en pesos de hoy (0 sin casa).</summary>
        public static decimal Money(World world, ContentDatabase content, Character player)
        {
            decimal? units = Units(world, content, player);
            return units == null ? 0 : Math.Round(units.Value * PurchaseRules.UnitValue(world, content, player), 0, MidpointRounding.AwayFromZero);
        }

        /// <summary>Lo que todavía le debe al banco por su casa, en pesos de hoy (0 si la pagó al contado o ya terminó).</summary>
        public static decimal Owed(ContentDatabase content, Character player) =>
            HomeKeysRules.Mortgage(content, player)?.Balance ?? 0;

        /// <summary>Lo que es suyo de la casa: lo que vale menos lo que le debe al banco (puede ser negativo si bajó mucho).</summary>
        public static decimal Equity(World world, ContentDatabase content, Character player) =>
            Money(world, content, player) - Owed(content, player);

        /// <summary>Qué parte de la casa es suya, de 0 a 1 (la barra amarilla de Tu casa).</summary>
        public static double EquityShare(World world, ContentDatabase content, Character player)
        {
            decimal value = Money(world, content, player);
            return value <= 0 ? 0 : Math.Max(0, Math.Min(1, (double)(Equity(world, content, player) / value)));
        }

        private static decimal Round10(decimal value) => Math.Round(value / 10, MidpointRounding.AwayFromZero) * 10;
    }
}
