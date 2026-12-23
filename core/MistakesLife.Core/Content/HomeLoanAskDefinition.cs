using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "pedir_plata" de "remate_casa" (D7b-3d-3, idea 7 aprobada por Isaias el 12-12-2026): pedirle a tu
    /// gente lo que necesitas para ponerte al día con el dividendo. Te presta quien te quiere y confía en ti, y
    /// solo si le alcanza con lo que gana. Después te pide que le devuelvas. Las cifras son estimaciones marcadas
    /// en SOURCES.md.
    /// </summary>
    public sealed class HomeLoanAskDefinition
    {
        /// <summary>A quiénes les puedes pedir (lugares en tu vida, como en los chats: "madre", "padre", "pareja", "amigo").</summary>
        [JsonProperty("a_quien")]
        public List<string> Roles { get; set; } = new List<string>();

        /// <summary>El cariño que debe tenerte para prestarte.</summary>
        [JsonProperty("carino")]
        public int Affection { get; set; } = 60;

        /// <summary>La confianza que debe tenerte para prestarte.</summary>
        [JsonProperty("confianza")]
        public int Trust { get; set; } = 50;

        /// <summary>Hasta cuántos meses de lo que gana te presta tu familia (madre, padre o pareja).</summary>
        [JsonProperty("meses_sueldo_familia")]
        public double FamilyMonths { get; set; }

        /// <summary>Hasta cuántos meses de lo que gana te presta un amigo.</summary>
        [JsonProperty("meses_sueldo_amigo")]
        public double FriendMonths { get; set; }

        /// <summary>La edad mínima de quien presta.</summary>
        [JsonProperty("edad_minima")]
        public int MinAge { get; set; } = 25;
    }
}
