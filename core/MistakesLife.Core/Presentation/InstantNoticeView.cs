namespace MistakesLife.Core.Presentation
{
    /// <summary>Un aviso de Instante: alguien de tu vida le dio me gusta a una foto tuya.</summary>
    public sealed class InstantNoticeView
    {
        public InstantNoticeView(int personId, string name, string relation, bool female, string photo, string when, bool isNew, bool canWrite)
        {
            PersonId = personId;
            Name = name;
            Relation = relation;
            Female = female;
            Photo = photo;
            When = when;
            IsNew = isNew;
            CanWrite = canWrite;
        }

        /// <summary>Quién (para abrir su conversación de Mensajito).</summary>
        public int PersonId { get; }

        /// <summary>Cómo lo tienes guardado ("Mamá", o su nombre).</summary>
        public string Name { get; }

        /// <summary>Qué es para ti ("Pareja", "Tu jefa"), o vacío.</summary>
        public string Relation { get; }

        public bool Female { get; }

        /// <summary>Qué se ve en la foto que le gustó.</summary>
        public string Photo { get; }

        public string When { get; }

        /// <summary>Si todavía no lo habías visto.</summary>
        public bool IsNew { get; }

        /// <summary>Si le puedes escribir por Mensajito (tienes la app).</summary>
        public bool CanWrite { get; }
    }
}
