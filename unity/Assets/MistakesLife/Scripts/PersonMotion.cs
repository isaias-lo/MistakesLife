#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Mueve a una persona de la escena (D16b): en cada cuadro gira los huesos de su cuerpo según lo que
    /// hace (<see cref="PersonPoses"/>). La cabeza cuelga del cuello, y el celular, el libro o la cuchara,
    /// de la mano. Con "Menos movimiento" (o fuera del juego, como en las capturas) queda quieta en su
    /// postura.
    /// </summary>
    public sealed class PersonMotion : MonoBehaviour
    {
        private readonly BodyPose _pose = new BodyPose();
        private readonly Transform?[] _bones = new Transform?[BodyPose.BoneNames.Length];
        private readonly Quaternion[] _restLocal = new Quaternion[BodyPose.BoneNames.Length];
        private readonly Quaternion[] _parentRest = new Quaternion[BodyPose.BoneNames.Length];
        private readonly Quaternion[] _rest = new Quaternion[BodyPose.BoneNames.Length];
        private Transform _hips = null!;
        private Vector3 _hipsRest;
        private float _scale;
        private BodySize _size = BodySize.Adult;
        private GameObject _body = null!;
        private float _offset;
        private PersonStance _stance = PersonStance.Standing;

        /// <summary>
        /// Le da movimiento a la persona armada en <paramref name="root"/>: busca los huesos en
        /// <paramref name="body"/> y cuelga la cabeza del cuello. Devuelve null, y la persona queda quieta,
        /// si el cuerpo no trae huesos.
        /// </summary>
        public static PersonMotion? Attach(GameObject root, GameObject body, IEnumerable<GameObject> head, float scale, int personId, PersonStance stance)
        {
            var found = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (Transform child in body.GetComponentsInChildren<Transform>(true))
            {
                found[child.name] = child;
            }

            if (!found.TryGetValue(BodyPose.HipsBone, out Transform? hips) || !found.TryGetValue(BodyPose.BoneNames[BodyPose.Neck], out Transform? neck))
            {
                return null;
            }

            PersonMotion motion = root.AddComponent<PersonMotion>();
            motion._hips = hips;
            motion._hipsRest = root.transform.InverseTransformPoint(hips.position);
            motion._scale = scale;
            motion._body = body;
            motion._stance = stance;
            // Cada persona va a su ritmo: dos que hacen lo mismo no se mueven a la vez.
            motion._offset = Mathf.Abs(personId % 97) * 1.37f;
            Quaternion toRoot = Quaternion.Inverse(root.transform.rotation);
            for (int i = 0; i < BodyPose.BoneNames.Length; i++)
            {
                if (found.TryGetValue(BodyPose.BoneNames[i], out Transform? bone))
                {
                    motion._bones[i] = bone;
                    motion._restLocal[i] = bone.localRotation;
                    motion._parentRest[i] = toRoot * bone.parent.rotation;
                    motion._rest[i] = toRoot * bone.rotation;
                }
            }

            motion._size = motion.Measure();
            foreach (GameObject piece in head)
            {
                piece.transform.SetParent(neck, true);
            }

            motion.Apply(motion._offset);
            motion.TakeThings();
            return motion;
        }

        /// <summary>Mide el cuerpo por sus huesos, parado y antes de moverse.</summary>
        private BodySize Measure()
        {
            Vector3? hip = JointAt(BodyPose.LeftThigh);
            Vector3? spine = JointAt(BodyPose.Spine);
            Vector3? shoulder = JointAt(BodyPose.LeftArm);
            Vector3? elbow = JointAt(BodyPose.LeftForearm);
            Vector3? wrist = JointAt(BodyPose.LeftHand);
            if (hip == null || spine == null || shoulder == null || elbow == null || wrist == null)
            {
                return BodySize.Adult;
            }

            return new BodySize(
                hip.Value.y,
                shoulder.Value.y,
                shoulder.Value.y - spine.Value.y,
                Vector3.Distance(shoulder.Value, elbow.Value),
                Vector3.Distance(elbow.Value, wrist.Value));
        }

        /// <summary>Dónde empieza un hueso, medido desde los pies en un cuerpo de 1,70 m.</summary>
        private Vector3? JointAt(int bone) =>
            _bones[bone] == null ? (Vector3?)null : transform.InverseTransformPoint(_bones[bone]!.position) / _scale;

        /// <summary>Cuánto bajó o subió el cuello con la postura, en metros (para la marca sobre la cabeza).</summary>
        public float NeckDrop { get; private set; }

        private void Update()
        {
            if (Moves.Enabled)
            {
                Apply(UnityEngine.Time.time + _offset);
            }
        }

        private void Apply(float time)
        {
            PersonPoses.Sample(_stance.Doing, time, _stance.Seat / _scale, _stance.Table / _scale, _stance.Look, _size, _pose);
            Transform? neck = _bones[BodyPose.Neck];
            float before = neck == null ? 0f : neck.position.y;
            _hips.position = transform.TransformPoint(_hipsRest + (_pose.Hips * _scale));
            for (int i = 0; i < _bones.Length; i++)
            {
                Transform? bone = _bones[i];
                if (bone != null)
                {
                    // El giro viene medido como lo ve la persona: se pasa a los ejes del hueso del que cuelga.
                    Quaternion turn = Quaternion.Euler(_pose.Turns[i]);
                    bone.localRotation = Quaternion.Inverse(_parentRest[i]) * turn * _parentRest[i] * _restLocal[i];
                }
            }

            if (neck != null)
            {
                NeckDrop += neck.position.y - before;
            }
        }

        // ─── Lo que lleva en las manos ───

        /// <summary>Del comienzo de la mano (la muñeca) a su medio, en un cuerpo de 1,70 m.</summary>
        private const float PalmLength = 0.08f;

        private void TakeThings()
        {
            switch (_stance.Doing)
            {
                case PersonDoing.Phone:
                    Grip("agarra_der");
                    Hold("gente.mano_celular", BodyPose.RightHand, Palm(BodyPose.RightHand), new Vector3(-38f, 0f, 0f));
                    break;
                case PersonDoing.Cook:
                    Grip("agarra_der");
                    Hold("gente.mano_cuchara", BodyPose.RightHand, Palm(BodyPose.RightHand), new Vector3(-8f, 0f, 0f));
                    break;
                case PersonDoing.Check:
                    Grip("agarra_izq");
                    Grip("agarra_der");
                    Hold("gente.mano_tabla", BodyPose.LeftHand, Palm(BodyPose.LeftHand), new Vector3(-40f, 0f, 0f));
                    break;
                case PersonDoing.Tray:
                    // Sobre la palma abierta, un poco más arriba que la mano.
                    Hold("gente.mano_bandeja", BodyPose.RightHand, Palm(BodyPose.RightHand) + new Vector3(0f, 0.03f * _scale, 0f), Vector3.zero);
                    break;
                case PersonDoing.Shovel:
                    // El mango va de una mano a la otra.
                    Grip("agarra_izq");
                    Grip("agarra_der");
                    Vector3 grip = Palm(BodyPose.RightHand);
                    Hold("gente.mano_pala", BodyPose.RightHand, grip, Quaternion.FromToRotation(Vector3.down, Palm(BodyPose.LeftHand) - grip).eulerAngles);
                    break;
                case PersonDoing.Plaster:
                    Grip("agarra_der");
                    Hold("gente.mano_llana", BodyPose.RightHand, Palm(BodyPose.RightHand), Vector3.zero);
                    break;
                case PersonDoing.Read:
                    // El libro va entre las dos manos.
                    Grip("agarra_izq");
                    Grip("agarra_der");
                    Hold("gente.mano_libro", BodyPose.LeftHand, (Palm(BodyPose.LeftHand) + Palm(BodyPose.RightHand)) / 2f, new Vector3(-42f, 0f, 0f));
                    break;
            }
        }

        /// <summary>Cierra los dedos de una mano sobre lo que sostiene (una llave de forma del cuerpo).</summary>
        private void Grip(string key)
        {
            foreach (SkinnedMeshRenderer skinned in _body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Mesh? mesh = skinned.sharedMesh;
                for (int i = 0; mesh != null && i < mesh.blendShapeCount; i++)
                {
                    if (mesh.GetBlendShapeName(i).EndsWith(key, StringComparison.Ordinal))
                    {
                        skinned.SetBlendShapeWeight(i, 100f);
                    }
                }
            }
        }

        /// <summary>El medio de la mano, medido desde la persona.</summary>
        private Vector3 Palm(int hand)
        {
            Transform? bone = _bones[hand];
            if (bone == null)
            {
                return Vector3.zero;
            }

            Quaternion turned = Quaternion.Inverse(transform.rotation) * bone.rotation * Quaternion.Inverse(_rest[hand]);
            return transform.InverseTransformPoint(bone.position) + (turned * Vector3.down * (PalmLength * _scale));
        }

        private void Hold(string id, int hand, Vector3 at, Vector3 turn)
        {
            GameObject? model = Models.Find(id);
            Transform? bone = _bones[hand];
            if (model == null || bone == null)
            {
                return;
            }

            GameObject thing = Object.Instantiate(model, transform, false);
            thing.name = id;
            Surfaces.Dress(thing);
            thing.transform.localPosition = at;
            thing.transform.localRotation = Quaternion.Euler(turn) * model.transform.localRotation;
            thing.transform.SetParent(bone, true);
        }
    }
}
