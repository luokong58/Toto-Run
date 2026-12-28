// Toto 快跑 - Smooth third-person follow camera along curved Haizhu Campus roads.
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class RunnerCameraController : MonoBehaviour
    {
        public float followBack = 5.45f;
        public float followHeight = 3.08f;
        public float lookAhead = 8.7f;
        public float lookHeight = 1.17f;
        public float lateralFollowRatio = 0.52f;
        public float smoothTime = 11f;

        public static bool ShakeEnabled
        {
            get=>PlayerPrefs.GetInt("TotoCameraShake",1)!=0;
            set=>PlayerPrefs.SetInt("TotoCameraShake",value?1:0);
        }
        float _lift,_finish;
        Vector3 _shake;
        public void Lift(){ _lift=1; }
        private Camera _cam;
        private float _shakeTimer;
        private float _shakeIntensity;
        private bool _initialized;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        public void TriggerShake(float duration = 0.30f, float intensity = 0.28f)
        {
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
        }

        public void SnapToRoute(RunSimulation sim, RoutePath path)
        {
            _initialized = false;_finish=0;_lift=0;_shake=Vector3.zero;_shakeTimer=0;_shakeIntensity=0;
            UpdateCamera(sim, path, 1f);
        }

        public void UpdateCamera(RunSimulation sim, RoutePath path, float dt)
        {
            if (path == null) return;

            Vec2 posBack, tanBack;
            path.Sample(sim.Distance - followBack, out posBack, out tanBack);
            Vec2 posAhead, tanAhead;
            path.Sample(sim.Distance + lookAhead, out posAhead, out tanAhead);

            float lat = sim.Player.LateralPos * lateralFollowRatio;
            Vec2 camXZ = posBack + tanBack.Right * lat;
            Vec2 lookXZ = posAhead + tanAhead.Right * (lat * 0.45f);

            // Bias the look direction back to the player tangent through tight corners.
            path.Sample(sim.Distance,out var pivot,out var forward);
            Vec2 offset=pivot+forward.Right*lat;
            lookXZ=lookXZ*.39+(offset+forward*lookAhead)*.61;
            camXZ=camXZ*.35+(offset-forward*followBack)*.65;
            float targetY = followHeight + sim.Player.Height * 0.38f;
            Vector3 desiredPos = new Vector3((float)camXZ.X, targetY, (float)camXZ.Z);
            Vector3 lookTarget = new Vector3((float)lookXZ.X, lookHeight + sim.Player.Height * 0.25f, (float)lookXZ.Z);

            transform.position-=_shake;_shake=Vector3.zero;
            _lift=Mathf.Max(0,_lift-dt*3);
            desiredPos.y+=.12f*_lift;
            path.Sample(sim.Distance,out var now,out var axis);
            var focus=now+axis.Right*sim.Player.LateralPos;
            var center=new Vector3((float)focus.X,1.03f+sim.Player.Height,(float)focus.Z);
            if(sim.State==GameState.GameOver)
            {
                _finish=Mathf.Clamp01(_finish+dt*.89f);
                var turn=Quaternion.Euler(0,Mathf.SmoothStep(0,sim.Player.IsCelebrating?156:128,_finish),0);
                desiredPos=center+turn*new Vector3(-(float)axis.X*4.3f,.72f,-(float)axis.Z*4.3f);
                lookTarget=center+Vector3.Cross(Vector3.up,center-desiredPos).normalized*1.12f;
            }
            if (!_initialized)
            {
                transform.position = desiredPos;
                transform.LookAt(lookTarget, Vector3.up);
                _initialized = true;
            }
            else
            {
                float lerp = 1f - Mathf.Exp(-smoothTime * Mathf.Max(0.001f, dt));
                transform.position = Vector3.Lerp(transform.position, desiredPos, lerp);
                Quaternion desiredRot = Quaternion.LookRotation((lookTarget - transform.position).normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, lerp * 1.15f);
            }

            var line=transform.position-center;
            if(Physics.SphereCast(center,.19f,line.normalized,out var hit,line.magnitude,1<<26,QueryTriggerInteraction.Ignore))
                transform.position=center+line.normalized*Mathf.Max(.4f,hit.distance-.1f);
            if (_shakeTimer > 0f && ShakeEnabled)
            {
                _shakeTimer -= dt;
                float s = _shakeIntensity * Mathf.Clamp01(_shakeTimer / 0.30f);
                _shake = new Vector3(
                    Mathf.Sin(Time.unscaledTime * 65f) * s,
                    Mathf.Cos(Time.unscaledTime * 78f) * s * 0.7f,
                    0f);
            }

            else {_shakeTimer=0;_shakeIntensity=0;}
            transform.position+=_shake;
            if (_cam != null)
            {
                float speedNorm = Mathf.InverseLerp(sim.Config.StartSpeed, sim.Config.MaxSpeed, sim.Speed);
                float targetFov = Mathf.Lerp(55f, 63f, speedNorm)+2*_lift-13*_finish;
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, dt * 4f);
            }
        }
    }
}
