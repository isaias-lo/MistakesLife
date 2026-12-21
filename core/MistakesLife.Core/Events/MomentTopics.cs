using System;
using MistakesLife.Core.Content;

namespace MistakesLife.Core.Events
{
    /// <summary>
    /// De qué parte de la vida es cada momento, para "Qué te detiene el tiempo" en Configuración (boceto CF4,
    /// aprobado por Isaias el 06-12-2026): trabajo, plata, salud, amor, familia, estudios y tu gente. Un momento
    /// puede decirlo en su paquete ("tema"); si no, se deduce, en este orden: con quién pasa, el comienzo de su id
    /// y el sello de su lugar. Un momento que no calza con ninguno detiene el tiempo como siempre.
    /// </summary>
    public static class MomentTopics
    {
        public const string Work = "trabajo";
        public const string Money = "plata";
        public const string Health = "salud";
        public const string Love = "amor";
        public const string Family = "familia";
        public const string Studies = "estudios";
        public const string People = "gente";

        /// <summary>Las siete partes, en el orden de la pantalla.</summary>
        public static readonly string[] All = { Work, Money, Health, Love, Family, Studies, People };

        /// <summary>Con quién pasa → de qué parte de la vida es.</summary>
        private static readonly (string Role, string Topic)[] Roles =
        {
            ("pareja", Love), ("ex", Love), ("flechazo", Love), ("match_flechazo", Love), ("alguien_nuevo", Love),
            ("alguien_nuevo_de_tu_pareja", Love),
            ("madre", Family), ("padre", Family), ("hijo", Family), ("hermano", Family), ("abuelo", Family),
            ("jefe", Work), ("equipo", Work), ("colega", Work), ("socio", Work), ("entrevistador", Work),
            ("presidencia_junta", Work),
            ("companero", Studies), ("profe", Studies), ("apoderado", Studies),
            ("amigo", People), ("vecino", People), ("vecino_casa", People), ("companero_casa", People),
            ("conocido", People), ("rival", People), ("cualquiera", People),
            ("medico", Health), ("psicologa", Health),
            ("cobranza", Money), ("receptor", Money), ("coheredero", Money), ("corredor", Money),
        };

        /// <summary>
        /// El tema según la parte del id que dice de qué se trata (la que va después de "evento." y del país):
        /// "evento.chile.colegio.x" → "colegio" → estudios.
        /// </summary>
        private static readonly (string Part, string Topic)[] Parts =
        {
            ("pega", Work), ("busqueda", Work), ("empleo", Work), ("oficio", Work), ("garzon", Work), ("vendedor", Work),
            ("maestro", Work), ("empresa", Work), ("negocio", Work), ("psicologia", Work), ("software", Work),
            ("contabilidad", Work), ("perder_trabajo", Work), ("despido", Work), ("finiquito", Work), ("ascenso", Work),
            ("colegio", Studies), ("universidad", Studies), ("estudios", Studies), ("prueba", Studies), ("paes", Studies),
            ("centro", Studies), ("taller", Studies), ("apoderados", Studies),
            ("casa", Money), ("banco", Money), ("remate", Money), ("herencia", Money), ("testamento", Money),
            ("bolsa", Money), ("desalojo", Money), ("cobro", Money), ("cobranza", Money), ("supermercado", Money),
            ("multa", Money), ("compra", Money), ("armar_compra", Money),
            ("salud", Health), ("enfermedad", Health), ("invalidez", Health), ("accidente", Health), ("infarto", Health),
            ("diagnostico", Health), ("control_medico", Health), ("isapre", Health), ("prevision", Health),
            ("elegir_prevision", Health), ("ofrecen_isapre", Health), ("enfermarse", Health), ("urgencia", Health),
            ("pareja", Love), ("flechazo", Love), ("viudez", Love), ("pareja_se_va", Love), ("divorcio", Love),
            ("pensar_divorcio", Love), ("terminar_auc", Love),
            ("familia", Family), ("duelo", Family), ("alimentos", Family), ("pedir_alimentos", Family),
            ("liquidacion_alimentos", Family), ("cuidado", Family), ("cuidado_hijos", Family), ("ahijado", Family),
            ("noche", People), ("vecino", People), ("amigo", People), ("gente", People), ("invitacion", People), ("roomie", People),
        };

        /// <summary>De qué parte de la vida es el momento; null si no calza con ninguna (entonces detiene como siempre).</summary>
        public static string? Of(EventDefinition definition)
        {
            if (definition.Topic != null)
            {
                return definition.Topic;
            }

            if (definition.With != null)
            {
                foreach ((string role, string topic) in Roles)
                {
                    if (definition.With == role)
                    {
                        return topic;
                    }
                }
            }

            // La parte del id que dice de qué se trata: la segunda ("evento.colegio.x") o, si la segunda es un país
            // u otra palabra sin tema ("evento.chile.colegio.x"), la tercera.
            string[] parts = definition.Id.Split('.');
            for (int index = 1; index <= 2 && index < parts.Length; index++)
            {
                string? topic = TopicOfPart(parts[index]);
                if (topic != null)
                {
                    return topic;
                }
            }

            switch (Presentation.MomentSeals.Of(definition.Place))
            {
                case Presentation.MomentSeals.Work: return Work;
                case Presentation.MomentSeals.School: return Studies;
                case Presentation.MomentSeals.Money: return Money;
                case Presentation.MomentSeals.Health: return Health;
                case Presentation.MomentSeals.Street: return People;
                default: return null;
            }
        }

        private static string? TopicOfPart(string part)
        {
            foreach ((string start, string topic) in Parts)
            {
                if (part == start || part.StartsWith(start + "_", StringComparison.Ordinal))
                {
                    return topic;
                }
            }

            return null;
        }
    }
}
