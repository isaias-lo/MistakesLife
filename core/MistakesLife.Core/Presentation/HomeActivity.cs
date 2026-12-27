namespace MistakesLife.Core.Presentation
{
    /// <summary>Lo que hace una persona en la casa cuando la miras (D16b, idea 1). Lo elige <see cref="HomeActivityRules"/>.</summary>
    public enum HomeActivity
    {
        /// <summary>De pie, sin hacer nada en especial.</summary>
        Around,

        Talk,
        Phone,
        Cook,
        WatchTv,
        Read,
        Study,
        Play,

        /// <summary>En cama, enfermo (B3, 27-12-2026).</summary>
        Rest,
    }
}
