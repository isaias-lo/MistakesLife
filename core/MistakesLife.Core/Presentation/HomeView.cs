using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La casa del jugador lista para dibujar en 3D: quiénes están, qué tan acomodado es el
    /// hogar y, si arrienda, qué arrendó (pieza, departamento o casa).
    /// </summary>
    public sealed class HomeView
    {
        public HomeView(string communeId, int householdLevel, LifeStage playerStage, IReadOnlyList<HomeMemberView> members)
            : this(communeId, householdLevel, playerStage, members, new string[0])
        {
        }

        public HomeView(string communeId, int householdLevel, LifeStage playerStage, IReadOnlyList<HomeMemberView> members, IReadOnlyList<string> sceneObjects)
            : this(communeId, householdLevel, playerStage, members, sceneObjects, null)
        {
        }

        public HomeView(string communeId, int householdLevel, LifeStage playerStage, IReadOnlyList<HomeMemberView> members, IReadOnlyList<string> sceneObjects, string? housingTypeId)
            : this(communeId, householdLevel, playerStage, members, sceneObjects, housingTypeId, null)
        {
        }

        public HomeView(string communeId, int householdLevel, LifeStage playerStage, IReadOnlyList<HomeMemberView> members, IReadOnlyList<string> sceneObjects, string? housingTypeId, StreetView? street)
            : this(communeId, householdLevel, playerStage, members, sceneObjects, housingTypeId, street, null)
        {
        }

        public HomeView(string communeId, int householdLevel, LifeStage playerStage, IReadOnlyList<HomeMemberView> members, IReadOnlyList<string> sceneObjects, string? housingTypeId, StreetView? street, string? dwellingId)
        {
            DwellingId = dwellingId;
            Street = street;
            HousingTypeId = housingTypeId;
            SceneObjects = sceneObjects;
            CommuneId = communeId;
            HouseholdLevel = householdLevel;
            PlayerStage = playerStage;
            Members = members;
        }

        /// <summary>Comuna donde está la casa (para elegir el estilo del barrio más adelante).</summary>
        public string CommuneId { get; }

        /// <summary>Nivel socioeconómico del hogar, de 0 a 100: más alto, casa más amplia y con más muebles.</summary>
        public int HouseholdLevel { get; }

        /// <summary>
        /// La forma de lo que arrienda el jugador (la vivienda genérica de <c>economia.vivienda</c>:
        /// "vivienda.pieza", "vivienda.departamento" o "vivienda.casa", también para las viviendas con
        /// aviso de D7a), o null si vive en la casa de su familia. La pantalla dibuja una pieza chica,
        /// un departamento o una casa según esto.
        /// </summary>
        public string? HousingTypeId { get; }

        /// <summary>
        /// La vivienda con aviso que arrienda el jugador ("vivienda.depto_block", D7a), o null si vive
        /// con su familia o arrienda una vivienda genérica. La pantalla dibuja su interior
        /// (interior.&lt;nombre&gt; en Blender) si existe; si no, la pieza de siempre según <see cref="HousingTypeId"/>.
        /// </summary>
        public string? DwellingId { get; }

        /// <summary>La calle de su comuna (D7a-5d), o null si el paquete no la describe: se dibuja la calle de siempre.</summary>
        public StreetView? Street { get; }

        /// <summary>
        /// El banco donde el jugador tiene su cuenta ("banco.chile.tapp"), o null si no tiene: la escena
        /// pone su logo en la tarjeta de débito y en la de crédito (idea 9 de los logos, aprobada por Isaias
        /// el 07-12-2026: lo que se puede ver, se ve en 3D).
        /// </summary>
        public string? BankId { get; set; }

        /// <summary>Etapa del jugador: decide cuna, cama o escritorio en su pieza.</summary>
        public LifeStage PlayerStage { get; }

        /// <summary>Las personas en la casa, empezando por el jugador.</summary>
        public IReadOnlyList<HomeMemberView> Members { get; }

        /// <summary>
        /// Los objetos de la escena que se ven ahora según la vida del jugador (ids
        /// <c>escena.casa.*</c>, <c>escena.barrio.*</c>, <c>escena.trabajo.*</c> de los paquetes, en orden).
        /// La pantalla dibuja los que conoce y salta los demás.
        /// </summary>
        public IReadOnlyList<string> SceneObjects { get; }

        /// <summary>La estación del año: decide la luz de la escena (D16b). No obliga a dibujar la casa de nuevo.</summary>
        public Season Season { get; set; }

        /// <summary>Si en la casa hay sillón: en la de la familia desde cierto nivel, y al arrendar un departamento o una casa.</summary>
        public bool HasSofa => HasOwnFurniture || (HousingTypeId == null && HouseholdLevel >= SofaFrom);

        /// <summary>Si hay tele.</summary>
        public bool HasTv => HasOwnFurniture || (HousingTypeId == null && HouseholdLevel >= TvFrom);

        /// <summary>
        /// Si se ve una cocina donde cocinar: en el departamento, en la casa y en las viviendas de las
        /// familias con interior propio. En la pieza arrendada no.
        /// </summary>
        public bool HasKitchen => HasOwnFurniture || (HousingTypeId == null && DwellingId != null);

        /// <summary>Un departamento o una casa que lleva el jugador, con lo suyo adentro.</summary>
        private bool HasOwnFurniture => HousingTypeId == "vivienda.departamento" || HousingTypeId == "vivienda.casa";

        /// <summary>Desde qué nivel del hogar la familia tiene sillón y tele.</summary>
        public const int SofaFrom = 25;
        public const int TvFrom = 40;

        /// <summary>
        /// Resumen corto para saber si la casa cambió y hay que volver a dibujarla
        /// (lo que hace cada uno cambia una vez al mes, así que no se redibuja siempre).
        /// </summary>
        public string Signature
        {
            get
            {
                var parts = new List<string> { CommuneId, (HouseholdLevel / 10).ToString(), PlayerStage.ToString(), HousingTypeId ?? "familia", DwellingId ?? "-" };
                foreach (HomeMemberView member in Members)
                {
                    parts.Add(member.Id + ":" + member.Stage + ":" + member.Activity);
                }

                parts.AddRange(SceneObjects);
                if (Street != null)
                {
                    parts.Add(Street.Signature);
                }

                return string.Join("|", parts);
            }
        }
    }
}
