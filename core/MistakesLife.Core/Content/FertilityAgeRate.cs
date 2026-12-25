using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Una probabilidad que depende de la edad de quien se embaraza: vale hasta <see cref="UpToAge"/> años (incluido).</summary>
    public sealed class FertilityAgeRate
    {
        [JsonProperty("hasta")]
        public int UpToAge { get; set; }

        [JsonProperty("valor")]
        public double Value { get; set; }
    }
}
