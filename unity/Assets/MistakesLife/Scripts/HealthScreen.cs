#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.Events;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Salud (D8-1c, bocetos D8-1 aprobados por Isaias el 29-11-2026:
    /// https://claude.ai/artifact/EhZqs14ioCrcFASc2z6kSe), en el orden que pidió: la entrada (boceto C)
    /// con tu salud en grande, tu previsión, tu comuna y los lugares donde atenderte; al tocar un lugar
    /// (boceto A) se ven sus médicos con lo que cobra cada uno con tu previsión y se pide hora; y "Tu
    /// ficha médica" (boceto B) abre la ficha con los diagnósticos, los remedios, las alergias y los
    /// riesgos. La misma ficha se abre desde el correo que la trae adjunta, tal como estaba ese día.
    /// Solo dibuja lo que da el núcleo (LifePresenter.HealthSection, OpenHealthPlace, MedicalRecord):
    /// nada se calcula aquí.
    /// </summary>
    public sealed partial class HealthScreen
    {
        private enum Page
        {
            Home,
            Place,
            Record,
            Leave,
            Disability,
            Room,
            Aid,
            Consult,
            Therapy,
            Therapists,
            Fertility,
        }

        /// <summary>Alto de la foto de tu pieza, antes y ahora.</summary>
        private const int RoomPhoto = 500;

        /// <summary>Alto de la foto del consultorio por dentro.</summary>
        private const int PlacePhoto = 520;

        /// <summary>El consultorio se mira desde adelante y la derecha: sus muros están al fondo y a la izquierda.</summary>
        private static readonly Vector3 RoomView = new Vector3(0.45f, 0.42f, -1f);

        private readonly Transform _parent;
        private readonly Transform _studioOwner;
        private HousingPhotos? _photos;
        private RoomAidPhotos? _roomPhotos;
        private PeoplePhotos? _people;

        // Si se está preguntando "¿dejar la terapia a medias?" (D8-4b).
        private bool _askingQuit;

        // La ayuda técnica cuya hoja se está mirando (D8-3b parte 3).
        private string _aidId = string.Empty;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private LifePresenter? _presenter;

        // Por dónde vas: la pila de páginas para volver atrás, y lo que se está mirando.
        private readonly Stack<Page> _history = new Stack<Page>();
        private Page _page;
        private string _placeId = string.Empty;
        private int? _doctorId;
        private bool _booked;

        // La ficha que llegó adjunta en un correo (como estaba ese día); null es la ficha de hoy.
        private MedicalRecordView? _mailRecord;

        // La licencia que llegó adjunta en un correo (como estaba ese día); null es la licencia de hoy.
        private SickLeaveView? _mailLeave;

        // El dictamen que llegó adjunto en un correo (como era ese día); null es tu invalidez de hoy.
        private DisabilityView? _mailDisability;

        /// <param name="parent">Dónde va la pantalla.</param>
        /// <param name="studioOwner">Dueño del estudio donde se saca la foto 3D de cada consultorio.</param>
        public HealthScreen(Transform parent, Transform studioOwner)
        {
            _parent = parent;
            _studioOwner = studioOwner;
        }

        /// <summary>Se llama al pedir hora: gasta una tarde libre, así que la vida se redibuja.</summary>
        public System.Action? Changed { get; set; }

        /// <summary>Lo demás que puedes hacer en Salud (las acciones de siempre del grupo), si hay.</summary>
        public System.Action? OpenActions { get; set; }

        /// <summary>Se pidió un momento (el chequeo): la pantalla principal lo muestra.</summary>
        public System.Action? Requested { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Abre la entrada de Salud (boceto C).</summary>
        public void Show(LifePresenter presenter)
        {
            Open(presenter, Page.Home);
        }

        /// <summary>Abre directo un lugar de salud (boceto A), por ejemplo al tocarlo en el mapa del barrio.</summary>
        public void ShowPlace(LifePresenter presenter, string placeId)
        {
            _placeId = placeId;
            Open(presenter, Page.Place);
        }

        /// <summary>Abre la ficha que llegó adjunta en un correo, tal como estaba ese día.</summary>
        public void ShowRecord(LifePresenter presenter, MedicalRecordView record)
        {
            Open(presenter, Page.Record);
            _mailRecord = record;
            Redraw();
        }

        /// <summary>
        /// Abre el expediente de la licencia (boceto D de D8-2): la de hoy, o la que llegó adjunta en un
        /// correo tal como estaba ese día.
        /// </summary>
        public void ShowLeave(LifePresenter presenter, SickLeaveView? fromMail = null)
        {
            Open(presenter, Page.Leave);
            _mailLeave = fromMail;
            Redraw();
        }

        /// <summary>
        /// Abre el expediente "Tu invalidez" (D8-3b, boceto F) o el dictamen que llegó adjunto en un
        /// correo, como era ese día (boceto D).
        /// </summary>
        public void ShowDisability(LifePresenter presenter, DisabilityView? fromMail = null)
        {
            Open(presenter, Page.Disability);
            _mailDisability = fromMail;
            Redraw();
        }

        /// <summary>Abre la hoja de una ayuda técnica, por ejemplo desde la resolución de Senadis del correo.</summary>
        public void ShowAid(LifePresenter presenter, string aidId)
        {
            _aidId = aidId;
            Open(presenter, Page.Aid);
        }

        /// <summary>Para las capturas: abre "entrada", "lugar" (el primer lugar donde atenderse, con su primer médico elegido), "ficha", "licencia" o "invalidez".</summary>
        public void OpenForCapture(LifePresenter presenter, string page)
        {
            if (page == "donde")
            {
                AskWhere(presenter);
                return;
            }

            if (page == "porque")
            {
                ShowWhy(presenter);
                return;
            }

            HealthView health = presenter.HealthSection();
            if (page == "lugar" && health.Places.Count > 0)
            {
                ShowPlace(presenter, health.Places[0].Id);
                HealthPlaceView place = presenter.OpenHealthPlace(health.Places[0].Id);
                if (place.CanBook && place.Doctors.Count > 0)
                {
                    _doctorId = place.Doctors[0].Id;
                    Redraw();
                }

                return;
            }

            if (page == "terapia" || page == "terapia_elegir")
            {
                TherapyView? therapy = presenter.Therapy();
                Open(presenter, therapy == null ? Page.Home : page == "terapia" ? Page.Therapy : Page.Therapists);
                return;
            }

            if (page.StartsWith("fertilidad", System.StringComparison.Ordinal))
            {
                Open(presenter, presenter.Fertility() != null ? Page.Fertility : Page.Home);
                if (page.IndexOf(':') is int cut && cut > 0)
                {
                    // "fertilidad:<clave>": la misma página, bajada hasta ese título.
                    Pieces.ScrollToText(_body, presenter.Text(page.Substring(cut + 1)));
                }

                return;
            }

            if (page == "consulta")
            {
                Open(presenter, presenter.LastConsult() != null ? Page.Consult : Page.Home);
                return;
            }

            if (page == "ayuda")
            {
                // La hoja de la primera ayuda que todavía se puede elegir.
                DisabilityAidRowView? first = presenter.DisabilityHome()?.Aids.FirstOrDefault(a => a.CanChoose);
                _aidId = first?.Id ?? string.Empty;
                Open(presenter, first != null ? Page.Aid : Page.Room);
                return;
            }

            Open(presenter, page == "ficha" ? Page.Record : page == "licencia" ? Page.Leave : page == "invalidez" ? Page.Disability
                : page == "pieza" ? Page.Room : Page.Home);
        }

        public void Close()
        {
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
            }
        }

        private void Open(LifePresenter presenter, Page page)
        {
            Ensure();
            _presenter = presenter;
            _history.Clear();
            _page = page;
            _doctorId = null;
            _booked = false;
            _mailRecord = null;
            _mailLeave = null;
            _mailDisability = null;
            _askingQuit = false;
            _askingPath = string.Empty;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Redraw();
        }

        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Salud", Theme.Background);
            RectTransform frame = UiFactory.Column(_layer, "Hoja", 0, 0);
            UiFactory.Stretch(frame);
            _top = UiFactory.Column(frame, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(frame, "Contenido", 40, 28);
        }

        private void Go(Page page)
        {
            Sounds.Play(Sound.PageTurn);
            _history.Push(_page);
            _page = page;
            _doctorId = null;
            _booked = false;
            _askingQuit = false;
            _askingPath = string.Empty;
            Redraw();
        }

        /// <summary>Vuelve a la página anterior; desde la primera, cierra.</summary>
        private void Back()
        {
            if (_history.Count == 0)
            {
                Close();
                return;
            }

            Sounds.Play(Sound.PageTurn);
            _page = _history.Pop();
            _doctorId = null;
            _booked = false;
            Redraw();
        }

        private void Redraw()
        {
            LifePresenter presenter = _presenter!;
            UiFactory.Clear(_top);
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            switch (_page)
            {
                case Page.Place:
                    DrawPlace(presenter);
                    break;
                case Page.Record:
                    DrawRecord(presenter, _mailRecord ?? presenter.MedicalRecord());
                    break;
                case Page.Leave:
                    SickLeaveView? leave = _mailLeave ?? presenter.SickLeave();
                    if (leave != null)
                    {
                        DrawLeave(presenter, leave);
                    }
                    else
                    {
                        DrawHome(presenter);
                    }

                    break;
                case Page.Disability:
                    DisabilityView? disability = _mailDisability ?? presenter.Disability();
                    if (disability != null)
                    {
                        DrawDisability(presenter, disability);
                    }
                    else
                    {
                        DrawHome(presenter);
                    }

                    break;
                case Page.Room:
                    DisabilityHomeView? room = presenter.DisabilityHome();
                    if (room != null)
                    {
                        DrawRoom(presenter, room);
                    }
                    else
                    {
                        DrawHome(presenter);
                    }

                    break;
                case Page.Consult:
                    ConsultView? consult = presenter.LastConsult();
                    if (consult != null)
                    {
                        DrawConsult(presenter, consult);
                    }
                    else
                    {
                        DrawHome(presenter);
                    }

                    break;
                case Page.Therapy:
                case Page.Therapists:
                    TherapyView? therapy = presenter.Therapy();
                    if (therapy == null)
                    {
                        DrawHome(presenter);
                    }
                    else if (_page == Page.Therapy)
                    {
                        DrawTherapy(presenter, therapy);
                    }
                    else
                    {
                        DrawTherapists(presenter, therapy);
                    }

                    break;
                case Page.Fertility:
                    FertilityView? fertility = presenter.Fertility();
                    if (fertility != null)
                    {
                        DrawFertility(presenter, fertility);
                    }
                    else
                    {
                        DrawHome(presenter);
                    }

                    break;
                case Page.Aid:
                    DisabilityAidSheetView? sheet = presenter.DisabilityAidSheet(_aidId);
                    if (sheet != null)
                    {
                        DrawAid(presenter, sheet);
                    }
                    else
                    {
                        DrawHome(presenter);
                    }

                    break;
                default:
                    DrawHome(presenter);
                    break;
            }

            // Cada página empieza arriba: sin esto, la hoja larga quedaba mirando el final.
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
            if (_body.GetComponentInParent<UnityEngine.UI.ScrollRect>() is UnityEngine.UI.ScrollRect scroll)
            {
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        /// <summary>
        /// La entrada (boceto C): tu salud en grande, tu previsión, tu hora si tienes, la salud de tu
        /// comuna con su fuente, dónde atenderte (cada lugar con lo que cuesta y cuánto esperas) y tu ficha.
        /// </summary>
        private void DrawHome(LifePresenter presenter)
        {
            Pieces.TopBar(_top, presenter.Text("ui.grupo.salud"), Back);
            HealthView health = presenter.HealthSection();
            LifeBarView bar = health.Health;
            RowTone tone = bar.Level == LifeBarLevel.Low ? RowTone.Bad : bar.Level == LifeBarLevel.Good ? RowTone.Good : RowTone.Normal;
            Pieces.BigNumber(_body, bar.Label, presenter.Text("ui.salud.de_100", bar.Value), health.Coverage, tone);

            // Con licencia, toda la pantalla lo dice (boceto C de D8-2): la franja roja con la palabra y el día.
            SickLeaveView? leave = presenter.SickLeave();
            if (leave != null && leave.Band.Length > 0)
            {
                Pieces.Band(_body, leave.Band, BandKind.Breaking);
                UiFactory.Label(_body, leave.BandNote, TextSize.Body, Theme.Ink);
            }
            SickView? sick = presenter.Sick();
            if (sick != null)
            {
                // Vienes del aviso "Ir al médico" (B3): aquí se dice por qué estás en esta pantalla y abajo eliges dónde.
                Pieces.Band(_body, sick.Text, BandKind.Breaking);
            }

            if (health.Appointment.Length > 0)
            {
                Pieces.Band(_body, presenter.Text("ui.salud.hora_pedida"), BandKind.Good);
                UiFactory.Label(_body, health.Appointment, TextSize.Body, Theme.Ink);
            }

            if (health.Places.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.salud.donde_atenderte"));
                foreach (HealthPlaceRowView place in health.Places)
                {
                    string id = place.Id;
                    RectTransform row = Pieces.Row(_body, place.Name, "›", place.Line, RowTone.Normal, () =>
                    {
                        _placeId = id;
                        Go(Page.Place);
                    });
                    if (!place.CanUse)
                    {
                        // Con tu previsión no te atiendes ahí: se ve apagado, pero igual se puede mirar.
                        Pieces.Dim(row);
                    }
                }
            }

            DrawCare(presenter);
            Pieces.Section(_body, presenter.Text("ui.salud.tu_ficha"));
            Pieces.Row(_body, presenter.Text("ui.ficha.titulo"), "›", health.RecordLine, RowTone.Normal, () => Go(Page.Record));
            ConsultView? lastConsult = presenter.LastConsult();
            if (lastConsult != null)
            {
                Pieces.Row(_body, presenter.Text("ui.consulta.titulo"), "›", lastConsult.Title + " · " + lastConsult.When, RowTone.Normal, () => Go(Page.Consult));
            }

            TherapyView? therapyRow = presenter.Therapy();
            if (therapyRow != null)
            {
                RectTransform row = Pieces.Row(_body, therapyRow.Title, "›", therapyRow.Summary, therapyRow.Referred ? RowTone.Bad : RowTone.Normal,
                    () => Go(therapyRow.Referred ? Page.Therapists : Page.Therapy));
                if (therapyRow.Referred)
                {
                    // Lo que tienes pendiente se ve como tuyo: la raya amarilla.
                    Pieces.MarkYours(row);
                }
            }

            FertilityView? fertilityRow = presenter.Fertility();
            if (fertilityRow != null)
            {
                RectTransform row = Pieces.Row(_body, fertilityRow.Title, "›", fertilityRow.Summary, RowTone.Normal, () => Go(Page.Fertility));
                if (fertilityRow.CanAskExams || fertilityRow.Paths.Count > 0)
                {
                    // Hay algo que pueden hacer hoy: la raya amarilla.
                    Pieces.MarkYours(row);
                }
            }

            if (leave != null)
            {
                Pieces.Row(_body, presenter.Text("ui.licencia.tu_licencia"), "›", leave.Summary, RowTone.Normal, () => Go(Page.Leave));
            }

            DisabilityView? disabilityRow = presenter.Disability();
            if (disabilityRow != null)
            {
                Pieces.Row(_body, presenter.Text("ui.invalidez.tu_invalidez"), "›", disabilityRow.Summary, RowTone.Normal, () => Go(Page.Disability));
            }

            if (health.Commune.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.salud.tu_comuna", health.CommuneName));
                foreach (ProfileRowView row in health.Commune)
                {
                    Pieces.Row(_body, row.Label, row.Value, row.Detail);
                }
            }

            if (OpenActions != null && presenter.Actions("salud").Count > 0)
            {
                Pieces.Button(_body, presenter.Text("ui.salud.que_mas"), ButtonKind.Secondary, () =>
                {
                    Close();
                    OpenActions.Invoke();
                });
            }
        }

        /// <summary>Lo que puedes hacer por ti sin estar enfermo (B3, idea 27): el chequeo del año, dejar de fumar.</summary>
        private void DrawCare(LifePresenter presenter)
        {
            IReadOnlyList<ActionView> actions = presenter.CareActions();
            if (actions.Count == 0)
            {
                return;
            }

            Pieces.Section(_body, presenter.Text("ui.salud.cuidarte"));
            RectTransform card = Pieces.SoftCard(_body, "Cuidarte");
            foreach (ActionView action in actions)
            {
                string eventId = action.EventId;
                var gives = new List<(string Text, bool Good)>();
                if (action.Note != null)
                {
                    gives.Add((action.Note, true));
                }

                Pieces.DeedRow(card, Icons.Action(action.Icon), action.Label, 0, null, gives, null, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    if (presenter.Session.Request(eventId))
                    {
                        Close();
                        Requested?.Invoke();
                    }
                });
            }
        }

        /// <summary>
        /// Un lugar de salud (boceto A): qué es, cuánto esperas la hora y sus médicos, cada uno con lo
        /// que te cobra con tu previsión y si ya te conoce. Eliges con quién y pides hora con tu bono.
        /// </summary>
        private void DrawPlace(LifePresenter presenter)
        {
            HealthPlaceView place = presenter.OpenHealthPlace(_placeId);
            Pieces.TopBar(_top, place.Name, Back);

            // Primero una imagen: el consultorio por dentro, hecho en Blender (tools/blender/modelos/salida.<forma>.py).
            _photos ??= new HousingPhotos(_studioOwner, RoomView);
            Pieces.Photo(_body, _photos.Get("salida." + place.Shape, "vivienda.casa", "media"), false, PlacePhoto);
            Pieces.Header(_body, presenter.Text("ui.salud.lugar"), place.Name);
            UiFactory.Label(_body, place.Description, TextSize.Body, Theme.MutedInk);
            Pieces.Row(_body, presenter.Text("ui.salud.espera"), null, place.Wait);

            if (_booked || place.Appointment.Length > 0)
            {
                Pieces.Band(_body, presenter.Text("ui.salud.hora_pedida"), BandKind.Good);
                UiFactory.Label(_body, place.Appointment, TextSize.Body, Theme.Ink);
            }

            Pieces.Section(_body, presenter.Text("ui.salud.elige_medico"));
            foreach (DoctorView doctor in place.Doctors)
            {
                int id = doctor.Id;
                string note = doctor.FamilyDoctor ? presenter.Text("ui.salud.de_cabecera") + " · " + doctor.Detail : doctor.Detail;
                UnityAction? choose = null;
                if (place.CanBook)
                {
                    choose = () =>
                    {
                        _doctorId = id;
                        Redraw();
                    };
                }

                RectTransform row = Pieces.Row(_body, doctor.Name, doctor.Price, note, RowTone.Normal, choose);
                if (_doctorId == id)
                {
                    Pieces.MarkYours(row);
                }
            }

            if (!place.CanBook)
            {
                // Por qué no puedes pedir hora, en palabras (el color nunca va solo).
                UiFactory.Label(_body, place.WhyNot, TextSize.Body, Theme.MutedInk);
                return;
            }

            if (_doctorId is int chosen)
            {
                string name = place.Doctors.FirstOrDefault(d => d.Id == chosen)?.Name ?? string.Empty;
                Pieces.WithFreeTime(Pieces.Button(_body, presenter.Text("ui.salud.pedir_hora_con", name), ButtonKind.Primary, () =>
                {
                    try
                    {
                        presenter.BookAppointment(place.Id, chosen);
                    }
                    catch (System.InvalidOperationException)
                    {
                        // Algo cambió mientras mirabas (por ejemplo, un momento quedó pendiente): se redibuja y se ve por qué.
                    }

                    _booked = presenter.HealthSection().Appointment.Length > 0;
                    _doctorId = null;
                    Changed?.Invoke();
                    Redraw();
                }), 1);
            }
            else
            {
                UiFactory.Label(_body, presenter.Text("ui.salud.toca_medico"), TextSize.Note, Theme.MutedInk);
            }
        }

        /// <summary>
        /// La ficha médica (boceto B): el papel con los diagnósticos (cada uno con su estado en palabras
        /// y quién lo dijo), el timbre REGISTRADO si hay alguno, los remedios, las alergias y los riesgos
        /// por hábitos (con palabra y flecha, no solo color).
        /// </summary>
        private void DrawRecord(LifePresenter presenter, MedicalRecordView record)
        {
            Pieces.TopBar(_top, presenter.Text("ui.grupo.salud"), Back);
            RectTransform head = Pieces.Header(_body, record.Subtitle, record.Title);
            if (record.Diagnoses.Count > 0)
            {
                Pieces.Stamp(head, presenter.Text("ui.ficha.registrado"), new Vector2(1f, 0f), new Vector2(-12f, 8f));
            }

            Pieces.Section(_body, presenter.Text("ui.ficha.diagnosticos"));
            if (record.Diagnoses.Count == 0)
            {
                UiFactory.Label(_body, record.EmptyLine, TextSize.Body, Theme.MutedInk);
            }

            foreach (MedicalLineView line in record.Diagnoses)
            {
                Line(line);
            }

            if (record.Medicines.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.ficha.remedios"));
                foreach (MedicalLineView line in record.Medicines)
                {
                    Line(line);
                }
            }

            Pieces.Section(_body, presenter.Text("ui.ficha.alergias"));
            Line(record.Allergies);

            if (record.Risks.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.ficha.riesgos"));
                foreach (MedicalLineView line in record.Risks)
                {
                    Line(line);
                }
            }
        }

        /// <summary>
        /// El expediente de la licencia (boceto D de D8-2): el papel con su folio y el timbre con su
        /// estado en palabras (rojo si te la rechazaron o no tiene subsidio, verde si la autorizaron),
        /// la franja mientras dura, y los días, quién paga, cuánto, tu pega y el reclamo.
        /// </summary>
        private void DrawLeave(LifePresenter presenter, SickLeaveView leave)
        {
            Pieces.TopBar(_top, presenter.Text("ui.grupo.salud"), Back);
            if (leave.Band.Length > 0 && _mailLeave == null)
            {
                Pieces.Band(_body, leave.Band, BandKind.Breaking);
            }

            RectTransform head = Pieces.Header(_body, leave.Subtitle, leave.Title);
            Color ink = leave.StampTone == MedicalLineView.ToneBad ? Theme.Bad : leave.StampTone == MedicalLineView.ToneGood ? Theme.Good : Theme.StampClosed;
            Pieces.Stamp(head, leave.Stamp, new Vector2(1f, 0f), new Vector2(-12f, 8f), ink, Theme.StampBack, Face.Mono);

            foreach (MedicalLineView line in leave.Lines)
            {
                Line(line);
            }

            if (leave.BandNote.Length > 0 && _mailLeave == null)
            {
                UiFactory.Label(_body, leave.BandNote, TextSize.Body, Theme.MutedInk);
            }
        }

        /// <summary>
        /// "Tu invalidez" (D8-3b, boceto F con las ideas que eligió Isaias el 05-12-2026): el papel con
        /// su timbre, los pasos del trámite como un envío (1), la regla del porcentaje del dictamen (5),
        /// antes y ahora (6), quién te paga en cada etapa (7) y lo demás del expediente. El dictamen
        /// del correo es el mismo papel, sin los pasos ni lo que pasa hoy. Todo va en meses, nunca en días.
        /// </summary>
        private void DrawDisability(LifePresenter presenter, DisabilityView view)
        {
            Pieces.TopBar(_top, presenter.Text("ui.grupo.salud"), Back);
            RectTransform head = Pieces.Header(_body, view.Subtitle, view.Title);
            Color ink = view.StampTone == MedicalLineView.ToneBad ? Theme.Bad : view.StampTone == MedicalLineView.ToneGood ? Theme.Good : Theme.StampClosed;
            Pieces.Stamp(head, view.Stamp, new Vector2(1f, 0f), new Vector2(-12f, 8f), ink, Theme.StampBack, Face.Mono);

            if (view.Steps.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.invalidez.el_tramite"));
                Pieces.Track(_body, view.Steps.Select(s => (s.Label, s.Detail, StepState(s.State))).ToList());
                if (view.StepNote.Length > 0)
                {
                    UiFactory.Label(_body, view.StepNote, TextSize.Body, Theme.Ink);
                }
            }

            if (_mailDisability == null && presenter.DisabilityHome() is DisabilityHomeView room)
            {
                // Tu pieza (D8-3b parte 3): las ayudas técnicas y lo que puedes y no puedes hacer.
                Pieces.Section(_body, room.Title);
                Pieces.Row(_body, presenter.Text("ui.ayuda.lo_que_ayudaria"), "›",
                    string.Join(" · ", room.Aids.Select(a => a.Have ? "✓ " + a.Name : a.Name)), room.Changed ? RowTone.Good : RowTone.Normal, () => Go(Page.Room));
            }

            if (view.Folder.Count > 0)
            {
                // La carpeta que llevas (idea 3): ✓ lo que ya tienes; los exámenes, si hacen falta, los pide la comisión.
                Pieces.Section(_body, presenter.Text("ui.invalidez.la_carpeta"));
                foreach (DisabilityStepView paper in view.Folder)
                {
                    bool brought = paper.State == DisabilityStepView.Done;
                    Pieces.Row(_body, paper.Label, presenter.Text(brought ? "ui.invalidez.carpeta.llevas" : "ui.invalidez.carpeta.si_falta"), paper.Detail,
                        brought ? RowTone.Good : RowTone.Normal);
                }

                UiFactory.Label(_body, view.FolderNote, TextSize.Note, Theme.MutedInk);
            }

            if (view.Record.Count > 0)
            {
                // Lo que quedó en el acta (idea 4), con letra de máquina.
                Pieces.Section(_body, presenter.Text("ui.invalidez.el_acta"));
                Pieces.Record(_body, view.RecordTitle, view.Record, view.RecordNote);
            }

            if (view.ScaleLabel.Length > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.invalidez.la_regla"));
                Pieces.Scale(_body, view.LossPercent, view.PartialFrom, view.TotalFrom,
                    presenter.Text("ui.invalidez.corte", view.PartialFrom), presenter.Text("ui.invalidez.corte", view.TotalFrom), view.ScaleLabel, view.ScaleNote);
            }

            if (view.Compare.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.invalidez.antes_y_ahora"));
                Pieces.Compare(_body, view.Compare, view.CompareNote, view.CompareTone == MedicalLineView.ToneBad);
            }

            if (view.Payers.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.invalidez.quien_te_paga"));
                Pieces.Track(_body, view.Payers.Select(s => (s.Label, s.Detail, StepState(s.State))).ToList());
            }

            Pieces.Rule(_body);
            foreach (MedicalLineView line in view.Lines)
            {
                Line(line);
            }
        }

        /// <summary>
        /// Tu pieza (D8-3b parte 3, boceto A con las ideas 15 y 17): la pieza en 3D antes y ahora (con
        /// la raya que se arrastra), las ayudas que sirven para tu secuela con su estado en palabras, y
        /// las fichas de lo que puedes y no puedes hacer. Antes de tener alguna ayuda, una sola foto.
        /// </summary>
        private void DrawRoom(LifePresenter presenter, DisabilityHomeView room)
        {
            Pieces.TopBar(_top, presenter.Text("ui.invalidez.tu_invalidez"), Back);
            Pieces.Header(_body, room.Sequel, room.Title);
            _roomPhotos ??= new RoomAidPhotos(_studioOwner);
            Texture before = _roomPhotos.Get(new string[0]);
            if (room.Changed)
            {
                Texture after = _roomPhotos.Get(room.Aids.Where(a => a.Have).Select(a => a.SceneId).ToList());
                Pieces.BeforeAfter(_body, before, after, presenter.Text("ui.ayuda.antes"), presenter.Text("ui.ayuda.ahora"), RoomPhoto);
            }
            else
            {
                Pieces.Photo(_body, before, false, RoomPhoto);
            }

            Pieces.Section(_body, presenter.Text("ui.ayuda.lo_que_ayudaria"));
            foreach (DisabilityAidRowView aid in room.Aids)
            {
                string id = aid.Id;
                string mark = aid.Stamp.Length > 0 ? aid.Stamp : presenter.Text("ui.ayuda.elegir") + " ›";
                UnityAction? open = aid.CanChoose ? new UnityAction(() => { _aidId = id; Go(Page.Aid); }) : null;
                Pieces.Row(_body, aid.Name, mark, aid.Detail, aid.Have ? RowTone.Good : RowTone.Normal, open);
            }

            Pieces.Section(_body, presenter.Text("ui.ayuda.puedes_y_no"));
            Pieces.AbilityChips(_body, room.Chips.Select(c => (c.Label, ChipKind(c.Kind))).ToList());
            if (room.ChipsNote.Length > 0)
            {
                UiFactory.Label(_body, room.ChipsNote, TextSize.Note, Theme.MutedInk);
            }
        }

        private static int ChipKind(string kind) =>
            kind == DisabilityChipView.Can ? 0 : kind == DisabilityChipView.Cannot ? 1 : 2;

        /// <summary>
        /// Tu última consulta (enfermedades comunes, parte 1, boceto B): el papel con el nombre de lo
        /// que tienes, el reposo y el remedio, y abajo por qué te pasó, con lo que vio tu médico.
        /// </summary>
        /// <summary>
        /// "Tu terapia" (D8-4b, boceto E): la consulta de tu psicóloga por dentro (Blender), con quién vas
        /// y cuánto avanzaste, tu ánimo mes a mes (idea 72), lo que te pesa y lo que te ayuda (ideas 73 y
        /// 78), lo que aprendiste (idea 74) y dónde pedir ayuda. Abajo, cambiarte (idea 76) o dejarla.
        /// </summary>
        private void DrawTherapy(LifePresenter presenter, TherapyView view)
        {
            Pieces.TopBar(_top, view.Title, Back);
            _photos ??= new HousingPhotos(_studioOwner, RoomView);
            Pieces.Photo(_body, _photos.Get(view.RoomModel, "vivienda.casa", "media"), false, PlacePhoto);

            if (view.TherapistId is int therapistId)
            {
                RowTone tone = view.StampBad ? RowTone.Bad : RowTone.Good;
                Pieces.PersonHead(_body, People.Of(presenter, therapistId), false, view.TherapistName, view.TherapistLine, view.ProgressLabel,
                    view.Progress / 100f, tone);
            }

            if (_askingQuit)
            {
                DrawQuitQuestion(presenter, view);
                return;
            }

            if (view.Months.Count > 0)
            {
                Pieces.Section(_body, view.MonthsTitle);
                Pieces.MoodStrip(_body, view.Months.Select(m => (MoodFace(m.Mood), m.MoodWord, m.Mood - TherapyMonthView.Middle, m.Month, m.Sessions, m.Now)).ToList());
            }

            if (view.Note.Length > 0)
            {
                RectTransform paper = Pieces.Record(_body, view.NoteTitle, new List<string> { view.Note }, string.Empty);
                if (view.Stamp.Length > 0)
                {
                    RectTransform stamp = Pieces.ReceiptStamp(paper, view.Stamp, view.StampBad);
                    Moves.StampHit(stamp, 0.35f);
                }
            }

            if (view.Learned.Count > 0)
            {
                Pieces.Section(_body, view.LearnedTitle);
                Pieces.CauseList(_body, view.Learned.Select(l => (l, false)).ToList());
            }

            if (view.Causes.Count > 0)
            {
                Pieces.Section(_body, view.CausesTitle);
                Pieces.CauseList(_body, view.Causes.Select(c => (c.Text, c.Active)).ToList());
                UiFactory.Label(_body, presenter.Text("ui.terapia.causas.nota"), TextSize.Note, Theme.MutedInk);
            }

            Pieces.Record(_body, presenter.Text("ui.terapia.ayuda.titulo"), new List<string> { view.Help }, string.Empty);

            if (view.CanChange)
            {
                Pieces.Button(_body, presenter.Text("ui.terapia.cambiar"), ButtonKind.Secondary, () => Go(Page.Therapists));
                UiFactory.Label(_body, presenter.Text("ui.terapia.cambiar.nota"), TextSize.Note, Theme.MutedInk);
            }

            if (view.CanQuit)
            {
                Pieces.Button(_body, presenter.Text("ui.terapia.dejar"), ButtonKind.Secondary, () =>
                {
                    _askingQuit = true;
                    Redraw();
                });
                UiFactory.Label(_body, view.QuitNote, TextSize.Note, Theme.MutedInk);
            }
        }

        /// <summary>La pregunta antes de dejar la terapia a medias: lo que pasa, y seguir es lo que se destaca.</summary>
        private void DrawQuitQuestion(LifePresenter presenter, TherapyView view)
        {
            Pieces.Record(_body, presenter.Text("ui.terapia.dejar.pregunta"), new List<string> { view.QuitNote }, string.Empty);
            Pieces.Button(_body, presenter.Text("ui.terapia.dejar.no"), ButtonKind.Primary, () =>
            {
                _askingQuit = false;
                Redraw();
            });
            Pieces.Button(_body, presenter.Text("ui.terapia.dejar.si"), ButtonKind.Urgent, () =>
            {
                presenter.QuitTherapy();
                _askingQuit = false;
                Sounds.Play(Sound.PageTurn);
                Changed?.Invoke();
                Redraw();
            });
        }

        /// <summary>
        /// Elegir a tu psicóloga (D8-4b, boceto C): cada una es una persona con cara, dónde atiende, su
        /// estilo, la nota de sus pacientes (idea 76) y lo que cuesta. La que conviene lleva la raya
        /// amarilla, sin palabras; la que no puedes usar se ve apagada con el porqué.
        /// </summary>
        private void DrawTherapists(LifePresenter presenter, TherapyView view)
        {
            Pieces.TopBar(_top, presenter.Text("ui.terapia.elegir.titulo"), Back);
            if (view.Lead.Length > 0)
            {
                UiFactory.Label(_body, view.Lead, TextSize.Body, Theme.Ink);
            }
            else
            {
                UiFactory.Label(_body, presenter.Text("ui.terapia.cambiar.nota"), TextSize.Body, Theme.Ink);
            }

            foreach (TherapistChoiceView choice in presenter.TherapistChoices())
            {
                string formId = choice.FormId;
                RectTransform card = Pieces.PersonRow(_body, People.Of(presenter, choice.PersonId), false, choice.Name, choice.Tag, -1f, RowTone.Normal, null);
                UiFactory.Label(_body, choice.Style, TextSize.Body, Theme.MutedInk);
                Pieces.Stars(_body, choice.Stars, presenter.Text("ui.terapia.estrellas", choice.Stars));
                Pieces.Row(_body, choice.Price, null, choice.Why);
                if (choice.CanChoose)
                {
                    string first = choice.Name.Split(' ')[0];
                    Pieces.Button(_body, presenter.Text("ui.terapia.elegir.boton", first), choice.Recommended ? ButtonKind.Primary : ButtonKind.Secondary, () =>
                    {
                        presenter.ChooseTherapist(formId);
                        Sounds.Play(Sound.PageTurn);
                        Changed?.Invoke();
                        _history.Clear();
                        _page = Page.Therapy;
                        Redraw();
                    });
                }
                else
                {
                    Pieces.Dim(card);
                }

                if (choice.Recommended)
                {
                    Pieces.MarkYours(card);
                }
            }
        }

        /// <summary>Las fotos carnet de la gente (tu psicóloga), sacadas en su propio estudio.</summary>
        private PeoplePhotos People => _people ??= new PeoplePhotos(_studioOwner);

        /// <summary>La cara del ánimo de un mes: mal, más o menos o bien (la palabra va al lado).</summary>
        private static string MoodFace(int mood) => mood == TherapyMonthView.Low ? "\U0001F61E" : mood == TherapyMonthView.Good ? "\U0001F642" : "\U0001F610";

        private void DrawConsult(LifePresenter presenter, ConsultView consult)
        {
            Pieces.TopBar(_top, presenter.Text("ui.consulta.titulo"), Back);
            Pieces.Header(_body, consult.Doctor + " · " + consult.When, consult.Title);
            var lines = new List<string>();
            if (consult.Rest.Length > 0)
            {
                lines.Add(consult.Rest);
            }

            if (consult.Medicine.Length > 0)
            {
                lines.Add(consult.Medicine);
            }

            // La fecha va arriba, con el médico: en el papel el timbre la taparía.
            RectTransform paper = Pieces.Record(_body, presenter.Text("ui.ficha.titulo"),
                lines.Count > 0 ? lines : new List<string> { consult.Title }, string.Empty);
            Pieces.ReceiptStamp(paper, presenter.Text("ui.consulta.timbre"), bad: true);
            DrawMedicine(presenter, consult);
            Pieces.Section(_body, presenter.Text("ui.consulta.por_que"), presenter.Text("ui.consulta.lo_dice"));
            Pieces.CauseList(_body, consult.Causes.Select(c => (c.Text, c.Active)).ToList());
            UiFactory.Label(_body, consult.Advice, TextSize.Note, Theme.MutedInk);
        }

        /// <summary>
        /// La hoja de una ayuda (D8-3b parte 3, boceto B, idea 16 "pagar o esperar"): cada forma de
        /// conseguirla en su papel con el precio, lo que pesa en tu mes y, si la da el Estado, lo que
        /// piden con ✓ o ✗. Al elegir, vuelve a tu pieza.
        /// </summary>
        /// <summary>
        /// Tu remedio (D8-E1c, idea 29): dónde sacar la receta, cada forma con su precio y para qué
        /// sirve; o, si ya la sacaste, dónde y cuánto pagaste.
        /// </summary>
        private void DrawMedicine(LifePresenter presenter, ConsultView consult)
        {
            if (consult.MedicineBought.Length > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.remedio.titulo"), consult.Medicine);
                Pieces.Row(_body, consult.MedicineBought, null, null, RowTone.Normal);
                return;
            }

            if (consult.MedicineChoices.Count == 0)
            {
                return;
            }

            Pieces.Section(_body, presenter.Text("ui.remedio.donde"), consult.MedicineBox);
            foreach (MedicineChoiceView choice in consult.MedicineChoices)
            {
                string formId = choice.FormId;
                string note = choice.CanBuy ? choice.Detail : choice.Note;
                Pieces.Row(_body, choice.Name, choice.Price, note, choice.CanBuy ? RowTone.Normal : RowTone.Bad,
                    choice.CanBuy ? () => BuyMedicine(presenter, formId) : (UnityEngine.Events.UnityAction?)null);
            }
        }

        private void BuyMedicine(LifePresenter presenter, string formId)
        {
            presenter.BuyMedicine(formId);
            Sounds.Play(Sound.Stamp);
            Changed?.Invoke();
            Redraw();
        }

        private void DrawAid(LifePresenter presenter, DisabilityAidSheetView sheet)
        {
            Pieces.TopBar(_top, presenter.Text("ui.ayuda.tu_pieza"), Back);
            Pieces.Header(_body, presenter.Text("ui.ayuda.como_la_consigues"), sheet.Name);
            UiFactory.Label(_body, sheet.Detail, TextSize.Body, Theme.Ink);
            if (sheet.Status.Length > 0)
            {
                UiFactory.Label(_body, sheet.Status, TextSize.Body, Theme.YoursInk, TMPro.FontStyles.Bold);
            }

            foreach (DisabilityAidWayView way in sheet.Ways)
            {
                string chosen = way.Way;
                string button = presenter.Text(chosen == "nueva" ? "ui.ayuda.comprar_nueva" : chosen == "usada" ? "ui.ayuda.comprar_usada" : "ui.ayuda.postular");
                Pieces.OptionCard(_body, way.Title, way.Price, null, new[] { way.Detail },
                    way.Enabled ? new string[0] : new[] { way.DisabledNote }, way.Enabled ? button : null,
                    way.Enabled ? new UnityAction(() => Choose(presenter, sheet.Id, chosen)) : null);
            }

            if (sheet.Weight.Length > 0)
            {
                UiFactory.Label(_body, sheet.Weight, TextSize.Note, Theme.MutedInk);
            }

            if (sheet.Requirements.Count > 0)
            {
                Pieces.Section(_body, presenter.Text("ui.ayuda.requisitos"));
                foreach (string requirement in sheet.Requirements)
                {
                    UiFactory.Label(_body, requirement, TextSize.Body, Theme.Ink);
                }
            }
        }

        private void Choose(LifePresenter presenter, string aidId, string way)
        {
            if (way == "estado")
            {
                presenter.ApplyDisabilityAid(aidId);
            }
            else
            {
                presenter.BuyDisabilityAid(aidId, way == "usada");
            }

            Sounds.Play(Sound.Stamp);
            Changed?.Invoke();
            Back();
        }

        private static int StepState(string state) =>
            state == DisabilityStepView.Done ? 0 : state == DisabilityStepView.Now ? 1 : 2;

        /// <summary>Una línea de la ficha: el nombre, su marca a la derecha (en rojo solo lo malo, siempre con palabra) y el detalle.</summary>
        private void Line(MedicalLineView line)
        {
            RowTone tone = line.Tone == MedicalLineView.ToneBad ? RowTone.Bad : line.Tone == MedicalLineView.ToneGood ? RowTone.Good : RowTone.Normal;
            Pieces.Row(_body, line.Title, line.Mark, line.Detail.Length > 0 ? line.Detail : null, tone);
        }
    }
}
