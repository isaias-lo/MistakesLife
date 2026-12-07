using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.bolsa" de country.json: la bolsa del país para la app Mercado.
    /// Su horario, lo que cobra la corredora, el impuesto, cómo se mueven los precios en
    /// cada fase del ciclo económico y qué se puede comprar (acciones de empresas del
    /// juego, fondos y dólares). Las empresas de la bolsa son empresas del mundo: en
    /// ellas trabaja gente del juego (ver Economy.StockMarketRules). Si falta, el país
    /// no tiene bolsa.
    /// </summary>
    public sealed class StockMarketDefinition
    {
        /// <summary>Edad mínima para abrir una cuenta en una corredora.</summary>
        [JsonProperty("edad_minima")]
        public int MinAge { get; set; } = 18;

        /// <summary>Minuto del día en que abre el remate (570 = 9:30).</summary>
        [JsonProperty("abre_minuto", Required = Required.Always)]
        public int OpensMinute { get; set; }

        /// <summary>Minuto del día en que cierra (960 = 16:00).</summary>
        [JsonProperty("cierra_minuto", Required = Required.Always)]
        public int ClosesMinute { get; set; }

        /// <summary>Minuto del día en que cierra en los meses de verano (1020 = 17:00).</summary>
        [JsonProperty("cierra_minuto_verano")]
        public int? SummerClosesMinute { get; set; }

        /// <summary>Los meses (1 a 12) en que rige el cierre de verano.</summary>
        [JsonProperty("meses_verano")]
        public List<int> SummerMonths { get; set; } = new List<int>();

        /// <summary>Lo que cobra la corredora por cada compra o venta, como parte del monto (0.005 = 0,5 %).</summary>
        [JsonProperty("comision", Required = Required.Always)]
        public double Commission { get; set; }

        /// <summary>El IVA que se suma a la comisión (0.19 en Chile).</summary>
        [JsonProperty("iva_comision")]
        public double CommissionVat { get; set; }

        /// <summary>
        /// Cuántas semanas espera una orden con precio límite antes de vencer si el precio no
        /// llega (cada corredora pone su plazo al recibir la orden).
        /// </summary>
        [JsonProperty("vigencia_orden_semanas")]
        public int OrderWeeks { get; set; } = 4;

        /// <summary>
        /// Semana del año en que las empresas pagan su dividendo anual, después de la
        /// junta de accionistas de abril.
        /// </summary>
        [JsonProperty("semana_dividendo", Required = Required.Always)]
        public int DividendWeek { get; set; }

        /// <summary>
        /// De quienes entran a una empresa grande en una carrera que contrata una empresa de
        /// la bolsa, qué parte llega a una de la bolsa (de 0 a 1).
        /// </summary>
        [JsonProperty("parte_en_bolsa")]
        public double ListedShare { get; set; }

        /// <summary>Puntos con que empieza el índice de la bolsa.</summary>
        [JsonProperty("indice_inicial")]
        public double InitialIndex { get; set; } = 1000;

        /// <summary>Cómo se mueve la bolsa en cada fase del ciclo económico.</summary>
        [JsonProperty("fases", Required = Required.Always)]
        public List<StockMarketPhaseDefinition> Phases { get; set; } = new List<StockMarketPhaseDefinition>();

        /// <summary>Los rubros, en el orden en que se muestran.</summary>
        [JsonProperty("rubros", Required = Required.Always)]
        public List<StockSectorDefinition> Sectors { get; set; } = new List<StockSectorDefinition>();

        /// <summary>Lo que se puede comprar: acciones, fondos y dólares.</summary>
        [JsonProperty("instrumentos", Required = Required.Always)]
        public List<StockInstrumentDefinition> Instruments { get; set; } = new List<StockInstrumentDefinition>();

        /// <summary>El fondo que sigue a la bolsa del país (el que se compra en el desplome si eliges comprar más).</summary>
        [JsonProperty("fondo_indice")]
        public string? IndexFund { get; set; }

        /// <summary>Qué parte de la plata de tu cuenta se usa si eliges comprar más en el desplome (de 0 a 1).</summary>
        [JsonProperty("compra_en_desplome")]
        public double CrashBuyShare { get; set; } = 0.1;

        /// <summary>Lo que les puede pasar a las empresas y mueve su precio ese día.</summary>
        /// <summary>Los datos que cuenta tu gente y lo que hace la CMF con quien usa uno de adentro (null: nadie cuenta nada).</summary>
        [JsonProperty("datos")]
        public StockTipDefinition? Tips { get; set; }

        /// <summary>La junta ordinaria de accionistas de cada año, o null si el país no la tiene.</summary>
        [JsonProperty("junta")]
        public StockMeetingDefinition? Meeting { get; set; }

        /// <summary>Cómo se elige y qué no puede hacer el gerente general (Mercado parte 4c), o null si el país no lo tiene.</summary>
        [JsonProperty("gerencia")]
        public GeneralManagerDefinition? GeneralManager { get; set; }

        [JsonProperty("hechos")]
        public List<StockEventDefinition> Events { get; set; } = new List<StockEventDefinition>();

        public StockMarketPhaseDefinition? Phase(string? phaseId) => Phases.FirstOrDefault(p => p.PhaseId == phaseId);

        public StockInstrumentDefinition? Instrument(string id) => Instruments.FirstOrDefault(i => i.Id == id);

        /// <summary>La acción de la empresa con ese nombre, o null si no está en la bolsa.</summary>
        public StockInstrumentDefinition? ListedCompany(string? companyNameId) =>
            companyNameId == null ? null : Instruments.FirstOrDefault(i => i.CompanyNameId == companyNameId);
    }
}
