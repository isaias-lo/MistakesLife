using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>Desde qué edad vale una probabilidad de complicarse (<see cref="UntreatedDefinition"/>).</summary>
    public sealed class UntreatedRisk
    {
        [JsonProperty("desde", Required = Required.Always)]
        public int FromAge { get; set; }

        [JsonProperty("prob", Required = Required.Always)]
        public double Chance { get; set; }
    }
}
