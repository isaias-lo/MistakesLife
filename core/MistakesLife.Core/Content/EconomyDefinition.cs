using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia" de country.json: cómo funciona el dinero en ese país.
    /// Inflación, sueldos, impuestos, gastos, pensiones y deudas.
    /// </summary>
    public sealed class EconomyDefinition
    {
        /// <summary>Cómo genera el juego la inflación del país.</summary>
        [JsonProperty("inflacion", Required = Required.Always)]
        public InflationDefinition Inflation { get; set; } = new InflationDefinition();

        /// <summary>El ciclo económico (normal, recesión, crisis). Si falta, el país no tiene crisis.</summary>
        [JsonProperty("ciclo")]
        public EconomicCycleDefinition? Cycle { get; set; }

        /// <summary>Sueldos de referencia (mínimo y típico). Si falta, nadie gana sueldo en este país.</summary>
        [JsonProperty("sueldos")]
        public SalaryDefinition? Salaries { get; set; }

        /// <summary>Cuánto gana la gente que trabaja en el país, por tramos (encuesta oficial). Si falta, la liquidación no te compara con el país.</summary>
        [JsonProperty("ingresos_del_pais")]
        public IncomeDistributionDefinition? IncomeDistribution { get; set; }

        /// <summary>Descuentos e impuesto de la liquidación de sueldo. Si falta, el sueldo llega entero.</summary>
        [JsonProperty("liquidacion")]
        public PayrollDefinition Payroll { get; set; } = new PayrollDefinition();

        /// <summary>Gastos de cada mes del hogar. Si falta, no hay gastos.</summary>
        [JsonProperty("gastos")]
        public ExpensesDefinition? Expenses { get; set; }

        /// <summary>Cómo se arrienda una vivienda (tipos, plazo, garantía y reajuste). Si falta, nadie arrienda.</summary>
        [JsonProperty("vivienda")]
        public HousingDefinition? Housing { get; set; }

        /// <summary>Las compras de comida que se pueden elegir al vivir por su cuenta. Si falta, la comida no se cobra aparte.</summary>
        [JsonProperty("supermercado")]
        public GroceriesDefinition? Groceries { get; set; }

        /// <summary>Servicios que el jugador puede contratar (el plan del celular...). Si falta, no hay.</summary>
        [JsonProperty("servicios")]
        public List<ServiceDefinition> Services { get; set; } = new List<ServiceDefinition>();

        /// <summary>La declaración anual de impuestos. Si falta, nadie declara.</summary>
        [JsonProperty("declaracion_anual")]
        public AnnualTaxDefinition? AnnualTax { get; set; }

        /// <summary>Pensiones: cuenta individual y pensión del Estado. Si falta, nadie recibe pensión.</summary>
        [JsonProperty("jubilacion")]
        public PensionsDefinition? Pensions { get; set; }

        /// <summary>Tipos de deuda y registro de morosos. Si falta, nadie puede endeudarse.</summary>
        [JsonProperty("deudas")]
        public DebtsDefinition? Debts { get; set; }

        /// <summary>Herencia de bienes y deudas al morir. Si falta, lo que deja se pierde.</summary>
        [JsonProperty("herencia")]
        public InheritanceDefinition? Inheritance { get; set; }

        /// <summary>Tamaños de empresa y cómo viven. Si falta, los trabajos no tienen empresa.</summary>
        [JsonProperty("empresas")]
        public CompaniesDefinition? Companies { get; set; }

        /// <summary>El sistema de salud: previsión pública con tramos, planes privados y atenciones. Si falta, la salud no cuesta.</summary>
        [JsonProperty("salud")]
        public HealthCareDefinition? HealthCare { get; set; }

        /// <summary>Cómo se busca trabajo en el país (formas de buscar, entrevistas y ofertas), o null.</summary>
        [JsonProperty("busqueda_trabajo")]
        public JobSearchDefinition? JobSearch { get; set; }

        /// <summary>Los contratos a plazo fijo del país (paso 1b), o null si todo contrato es indefinido.</summary>
        [JsonProperty("contratos")]
        public FixedTermContractsDefinition? Contracts { get; set; }

        /// <summary>Las vacaciones legales de quien trabaja con contrato, o null si el país no las tiene cargadas.</summary>
        [JsonProperty("vacaciones")]
        public VacationsDefinition? Vacations { get; set; }

        /// <summary>Cómo le va a un negocio chico entre socios, o null si en el país no se puede armar uno.</summary>
        [JsonProperty("negocios")]
        public VenturesDefinition? Ventures { get; set; }

        /// <summary>El seguro que paga al perder un trabajo con contrato (el Seguro de Cesantía en Chile), o null si el país no lo tiene cargado.</summary>
        [JsonProperty("seguro_desempleo")]
        public UnemploymentInsuranceDefinition? UnemploymentInsurance { get; set; }

        /// <summary>Los bancos donde se abre una cuenta, o null si el país no los tiene cargados (se maneja solo efectivo).</summary>
        [JsonProperty("bancos")]
        public BanksDefinition? Banks { get; set; }

        /// <summary>Lo de MiTubo que depende del país (los montos para apoyar a un creador), o null.</summary>
        [JsonProperty("mitubo")]
        public MiTuboEconomyDefinition? MiTubo { get; set; }

        /// <summary>La bolsa del país (la app Mercado), o null si el país no la tiene cargada.</summary>
        [JsonProperty("bolsa")]
        public StockMarketDefinition? StockMarket { get; set; }
    }
}
