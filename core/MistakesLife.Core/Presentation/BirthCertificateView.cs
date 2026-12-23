using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu ficha del Registro Civil (pantallas de tu familia, idea 2): el certificado de nacimiento
    /// y con quién naciste.
    /// </summary>
    public sealed class BirthCertificateView
    {
        public BirthCertificateView(string registry, string title, string circumscription, string inscription, string name, string born,
            PersonView? mother, PersonView? father, string atBirth, IReadOnlyList<int> atBirthPeopleIds, string copyCost)
        {
            Registry = registry;
            Title = title;
            Circumscription = circumscription;
            Inscription = inscription;
            Name = name;
            Born = born;
            Mother = mother;
            Father = father;
            AtBirth = atBirth;
            AtBirthPeopleIds = atBirthPeopleIds;
            CopyCost = copyCost;
        }

        /// <summary>Quién inscribe ("Servicio de Registro Civil e Identificación").</summary>
        public string Registry { get; }

        /// <summary>"Certificado de nacimiento" (Chile) o "Partida de nacimiento" (Argentina).</summary>
        public string Title { get; }

        /// <summary>La comuna o el partido donde naciste.</summary>
        public string Circumscription { get; }

        /// <summary>El número de la inscripción ("N° 1.204").</summary>
        public string Inscription { get; }

        public string Name { get; }

        /// <summary>El mes en que naciste ("marzo"), sin día.</summary>
        public string Born { get; }

        public PersonView? Mother { get; }

        /// <summary>Null si tu papá no te reconoció (no está inscrito).</summary>
        public PersonView? Father { get; }

        /// <summary>Con quién naciste, en una frase ("Con tu mamá y tu papá, en la casa de tus abuelos").</summary>
        public string AtBirth { get; }

        /// <summary>Quiénes vivían contigo al nacer (de la foto de tu primer año; vacío si no la hay).</summary>
        public IReadOnlyList<int> AtBirthPeopleIds { get; }

        /// <summary>Cuánto cuesta pedir una copia ("Gratis").</summary>
        public string CopyCost { get; }
    }
}
