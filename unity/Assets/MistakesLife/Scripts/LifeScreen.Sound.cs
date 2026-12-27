#nullable enable

namespace MistakesLife.Unity
{
    /// <summary>La música y el sonido del lugar siguen a esta pantalla (D16b, ver <see cref="SoundScape"/>).</summary>
    public sealed partial class LifeScreen
    {
        /// <summary>El menú suena con su tema; al vivir, se oye el lugar que muestra el 3D.</summary>
        private void FollowSound()
        {
            SoundScape.Follow(
                () => _menu == null || _menu.IsOpen || _presenter == null,
                () => _home == null ? null : _home.Heard);
        }
    }
}
