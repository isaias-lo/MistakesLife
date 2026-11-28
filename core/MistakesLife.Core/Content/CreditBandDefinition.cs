using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Un tramo del puntaje: desde qué número va y su frase ("Buen pagador").</summary>
    public sealed class CreditBandDefinition
    {
        /// <summary>Desde qué puntaje empieza el tramo.</summary>
        [JsonProperty("desde", Required = Required.Always)]
        public int From { get; set; }

        /// <summary>Clave de su frase (puntaje.tramo.buen_pagador).</summary>
        [JsonProperty("frase", Required = Required.Always)]
        public string Phrase { get; set; } = "";
    }
}
