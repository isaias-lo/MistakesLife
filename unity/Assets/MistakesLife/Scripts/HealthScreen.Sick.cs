#nullable enable

using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Cuando algo anda mal (bocetos 2C y 2D aprobados por Isaias el 27-12-2026): la ventanita para elegir dónde te
    /// atiendes y, después de la consulta, la que dice qué tienes y por qué te pasó.
    /// </summary>
    public sealed partial class HealthScreen
    {
        private RectTransform? _sheet;

        /// <summary>El último diagnóstico que ya se mostró, para no repetirlo.</summary>
        private string _whyShown = string.Empty;

        /// <summary>"¿Dónde te atiendes?": cada lugar con su precio y su espera. Si ya pediste hora, abre Salud, que lo dice.</summary>
        public void AskWhere(LifePresenter presenter)
        {
            HealthView health = presenter.HealthSection();
            var places = health.Places.Where(p => p.CanUse).ToList();
            if (health.Appointment.Length > 0 || places.Count == 0)
            {
                Show(presenter);
                return;
            }

            CloseSheet();
            _sheet = Pieces.CenterSheet(_parent, "Dónde te atiendes", presenter.Text("ui.enfermo.donde"), presenter.Sick()?.Symptom, CloseSheet, out RectTransform body);
            _sheet.SetAsLastSibling();
            foreach (HealthPlaceRowView place in places)
            {
                HealthPlaceRowView chosen = place;
                Pieces.EmojiRow(body, place.Shape == "cesfam" ? "🏥" : "🩺", place.Name, place.Wait, Theme.Ink, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    CloseSheet();
                    ShowPlace(presenter, chosen.Id);
                }, place.Price);
            }
        }

        /// <summary>Lo que te dijo el médico hoy, si te atendiste y todavía no se muestra: qué tienes y por qué.</summary>
        public void ShowWhy(LifePresenter presenter)
        {
            ConsultView? consult = presenter.LastConsult();
            string key = consult == null ? string.Empty : consult.DiagnosisId + "|" + consult.When;
            if (consult == null || !consult.Today || key == _whyShown)
            {
                return;
            }

            _whyShown = key;
            CloseSheet();
            _photos ??= new HousingPhotos(_studioOwner, RoomView);
            // La foto es la del lugar donde te atendieron; si fue en urgencia, que no está en la lista, va sin foto.
            HealthPlaceRowView? place = presenter.HealthSection().Places.FirstOrDefault(p => p.Id == consult.PlaceId);
            Texture? room = place == null ? null : _photos.Get("salida." + place.Shape, "vivienda.casa", "media");
            _sheet = Pieces.CenterSheet(_parent, "Lo que tienes", consult.Title, consult.Doctor, CloseSheet, out RectTransform body, room, place?.Name);
            _sheet.SetAsLastSibling();
            UiFactory.Label(body, presenter.Text("ui.consulta.segun"), TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
            Pieces.WhyList(body, consult.Causes.Select(c => (c.Text, c.Active)).ToList());
            bool care = consult.Rest.Length > 0 || consult.Medicine.Length > 0;
            Pieces.SoftButton(body, presenter.Text(care ? "ui.consulta.tratar" : "ui.consulta.entendido"), true, () =>
            {
                Sounds.Play(Sound.PencilTap);
                CloseSheet();
                if (care)
                {
                    Open(presenter, Page.Consult);
                }
            }, strong: true);
        }

        private void CloseSheet()
        {
            if (_sheet == null)
            {
                return;
            }

            GameObject old = _sheet.gameObject;
            _sheet = null;
            old.SetActive(false);
            if (Application.isPlaying)
            {
                Object.Destroy(old);
            }
            else
            {
                Object.DestroyImmediate(old);
            }
        }
    }
}
