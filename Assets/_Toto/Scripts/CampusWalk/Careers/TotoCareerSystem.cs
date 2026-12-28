// Toto 快跑 V2.4 - TotoCareerSystem: unified career identity coordinator (Default, Pilot, PoliceOfficer, BadmintonPlayer, HongQuanFighter).
using System;
using UnityEngine;

namespace Toto.Runtime
{
    public sealed class TotoCareerSystem : MonoBehaviour
    {
        public static CareerRole ActiveCareer { get; private set; }
        public static event Action<CareerRole> OnCareerChanged;

        public CareerCostumeController Costume { get; private set; }
        public CareerAnimationController CareerAnim { get; private set; }
        public TotoRigRefs BoundRig { get; private set; }

        public static void SetActiveCareer(CareerRole role)
        {
            if (ActiveCareer == role) return;
            ActiveCareer = role;
            if (OnCareerChanged != null) OnCareerChanged(role);
        }

        /// <summary>Binds onto an existing Toto character without recreating Toto's skeleton or Animator.</summary>
        public void BindToToto(TotoRigRefs rig, CareerRole initialRole = CareerRole.Default, bool equipHandProp = true)
        {
            if (rig == null) return;
            BoundRig = rig;

            Costume = gameObject.GetComponent<CareerCostumeController>();
            if (Costume == null) Costume = gameObject.AddComponent<CareerCostumeController>();
            Costume.Bind(rig);

            CareerAnim = gameObject.GetComponent<CareerAnimationController>();
            if (CareerAnim == null) CareerAnim = gameObject.AddComponent<CareerAnimationController>();
            CareerAnim.Bind(rig);

            SwitchCareer(initialRole, equipHandProp);
        }

        public void SwitchCareer(CareerRole role, bool equipHandProp = true)
        {
            SetActiveCareer(role);
            if (Costume != null) Costume.ApplyCareer(role, equipHandProp);
        }

        public void RestoreCampusDefault()
        {
            SwitchCareer(CareerRole.Default, false);
        }

        public CareerDefinition GetCurrentDefinition()
        {
            return CareerCatalog.Get(ActiveCareer);
        }
    }
}
