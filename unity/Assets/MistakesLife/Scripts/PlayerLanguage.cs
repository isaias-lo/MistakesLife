#nullable enable

using MistakesLife.Core.Content;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El idioma del jugador (P5). Es del celular, no de la partida: se recuerda en las preferencias
    /// del teléfono. Quién decide es el núcleo (<see cref="LanguageChoice"/>): el que eligió el jugador,
    /// si no el del celular si ya está traducido, si no español. Aquí solo se lee el celular.
    /// </summary>
    public static class PlayerLanguage
    {
        /// <summary>Preferencia del teléfono con el idioma elegido en Configuración (vacía si nunca eligió).</summary>
        public const string SavedKey = "idioma";

        private static string? _current;

        /// <summary>El idioma que ven las pantallas (<c>es</c>, <c>en</c>, <c>pt</c>).</summary>
        public static string Of(ContentDatabase content) =>
            _current ??= LanguageChoice.Choose(content, PlayerPrefs.GetString(SavedKey, string.Empty), Device());

        /// <summary>Guarda el idioma elegido en Configuración; rige desde la próxima pantalla que se arme.</summary>
        public static void Save(string language)
        {
            PlayerPrefs.SetString(SavedKey, language);
            PlayerPrefs.Save();
            _current = null;
        }

        /// <summary>El idioma del celular como código (<c>en</c>), o null si es uno que el juego no tiene.</summary>
        private static string? Device() => Application.systemLanguage switch
        {
            SystemLanguage.Spanish => "es",
            SystemLanguage.English => "en",
            SystemLanguage.Portuguese => "pt",
            _ => null,
        };
    }
}
