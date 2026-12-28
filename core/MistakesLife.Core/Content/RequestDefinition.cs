using MistakesLife.Core.Scripting;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Un momento que pide el jugador (el bloque "a_pedido" de un evento): no pasa solo, lo
    /// empieza el jugador con un botón cuando quiere (pedir un aumento, tomar vacaciones,
    /// renunciar). Es la iniciativa del rediseño: no esperar a que la vida te llame.
    /// </summary>
    public sealed class RequestDefinition
    {
        /// <summary>Clave del texto del botón ("accion.pega.pedir_aumento").</summary>
        [JsonProperty("texto", Required = Required.Always)]
        public string TextKey { get; set; } = string.Empty;

        /// <summary>
        /// Su dibujo en el botón ("subir", "puerta"): el nombre de un "accion.*" de Icons.cs en Unity. Toda acción va con
        /// ícono (regla de Isaias del 27-12-2026); la prueba <c>TodoLoQueElJugadorPuedePedir_TraeUnDibujoQueExiste</c> lo revisa.
        /// </summary>
        [JsonProperty("icono")]
        public string? Icon { get; set; }

        /// <summary>
        /// Cuántas veces al año lo pediría alguien con esta personalidad, para el simulador de
        /// vidas (que no tiene a nadie apretando botones). Una expresión: "0.3 + jugador.extraversion / 200".
        /// </summary>
        [JsonProperty("por_ano", Required = Required.Always)]
        public string PerYear { get; set; } = "0";

        [JsonIgnore]
        internal Expression? CompiledPerYear { get; set; }

        /// <summary>Cuántas veces al año lo pediría esa persona (0 si no se puede calcular).</summary>
        public double PerYearFor(IScriptScope scope) => CompiledPerYear?.Evaluate(scope).AsNumber("a_pedido.por_ano") ?? 0;
    }
}
