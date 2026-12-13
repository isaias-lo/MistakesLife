using System.Collections.Generic;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// La carpeta de papeles (D15-5c, idea 19 aprobada por Isaias el 05-12-2026): los papeles de
    /// verdad que deja la vida, cada uno con su mes y año. Solo existen si el jugador hizo algo que
    /// en la vida real los produce: firmar un contrato con una empresa (no hay contrato en un
    /// trabajo informal ni a honorarios), irse de esa pega (el finiquito), titularse, terminar el
    /// colegio, arrendar, recibir las llaves de su casa, una licencia médica o el dictamen de la
    /// pensión de invalidez, o ir a una junta de accionistas. Los anota <see cref="PaperSystem"/>.
    /// </summary>
    public static class PaperRules
    {
        public const string Contract = "contrato";
        public const string Severance = "finiquito";
        public const string Degree = "titulo";
        public const string School = "licencia_escolar";
        public const string Lease = "arriendo";
        public const string Deed = "escritura";
        public const string SickLeave = "licencia_medica";
        public const string Disability = "invalidez";

        /// <summary>La credencial de una junta de accionistas a la que fuiste en persona (Mercado 4b, idea 14).</summary>
        public const string Meeting = "junta";

        /// <summary>La ficha "Lo que heredaste" de cada herencia que te tocó (herencia F2c-2); su número es el lugar en tus herencias.</summary>
        public const string Inheritance = "herencia";

        /// <summary>El cobro por escrito a tu arrendatario, con tu firma (D7b-3b-2, idea 5).</summary>
        public const string RentDemand = "cobro_arriendo";

        /// <summary>La demanda contra tu arrendatario que no paga (D7b-3b-2).</summary>
        public const string RentLawsuit = "demanda_arriendo";

        /// <summary>La demanda del banco porque dejaste de pagar el dividendo de tu casa (D7b-3d).</summary>
        public const string MortgageLawsuit = "demanda_hipotecaria";

        /// <summary>Todos los papeles que puede haber.</summary>
        public static readonly string[] Kinds = { Contract, Severance, Degree, School, Lease, Deed, SickLeave, Disability, Meeting, Inheritance, RentDemand, RentLawsuit, MortgageLawsuit };

        /// <summary>Las pestañas de la carpeta, en orden.</summary>
        public static readonly string[] Groups = { "trabajo", "estudios", "casa", "dinero", "salud" };

        /// <summary>En qué pestaña va cada papel.</summary>
        public static string GroupOf(string kind)
        {
            switch (kind)
            {
                case Contract:
                case Severance:
                    return "trabajo";
                case Degree:
                case School:
                    return "estudios";
                case Lease:
                case Deed:
                case RentDemand:
                case RentLawsuit:
                case MortgageLawsuit:
                    return "casa";
                case Meeting:
                case Inheritance:
                    return "dinero";
                default:
                    return "salud";
            }
        }

        /// <summary>Los papeles de una pestaña (o todos con null), del más nuevo al más viejo.</summary>
        public static IReadOnlyList<int> Indexes(IReadOnlyList<Characters.Paper> papers, string? group)
        {
            var indexes = new List<int>();
            for (int i = papers.Count - 1; i >= 0; i--)
            {
                if (group == null || GroupOf(papers[i].Kind) == group)
                {
                    indexes.Add(i);
                }
            }

            return indexes;
        }
    }
}
