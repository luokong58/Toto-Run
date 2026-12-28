// Toto 快跑 - Pooled modular TrackSegment / Obstacle / Cherry-Pickup view manager synced to RunSimulation.
using System.Collections.Generic;
using UnityEngine;
using Toto.Sim;

namespace Toto.Runtime
{
    public sealed class TrackSegment : MonoBehaviour
    {
        public double startDistance;
        public double endDistance;
        public CampusZone zone;
    }

    public sealed class InfiniteTrackManager : MonoBehaviour
    {
        private readonly Dictionary<ObstacleKind, Stack<GameObject>> _obsPool = new Dictionary<ObstacleKind, Stack<GameObject>>();
        private readonly Dictionary<PickupKind, Stack<GameObject>> _pickPool = new Dictionary<PickupKind, Stack<GameObject>>();

        // Active pooled views keyed by unique sim IDs
        private readonly Dictionary<long, PooledObs> _activeObs = new Dictionary<long, PooledObs>();
        private readonly Dictionary<int, PooledPick> _activePicks = new Dictionary<int, PooledPick>();
        private readonly List<long> _removeObs = new List<long>();
        private readonly List<int> _removePicks = new List<int>();
        private readonly HashSet<long> _seenObs = new HashSet<long>();
        private readonly HashSet<int> _seenPicks = new HashSet<int>();

        private Transform _poolRoot;
        private Transform _activeRoot;
        private float _animClock;
        private int _cartVariant, _goldVariant;
        private readonly List<(PooledPick item, float time)> _flights = new();
        private ParticleSystem _sparks;
        private Transform _runner;

        private void Burst(Vector3 position)
        {
            if(!_sparks)
            {
                var obj=new GameObject("Pickup sparks");
                obj.transform.SetParent(transform,false);
                _sparks=obj.AddComponent<ParticleSystem>();
                _sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=_sparks.main;main.loop=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
                main.startLifetime=.26f;main.startSize=.064f;main.startSpeed=2.1f;main.maxParticles=140;
                var shape=_sparks.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.085f;
                var emission=_sparks.emission;emission.enabled=false;
                var size=_sparks.sizeOverLifetime;size.enabled=true;
                size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
                _sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial=CampusArt.Surface("Star");
            }
            _sparks.transform.position=position;_sparks.Emit(13);
        }
        private void Fly(float dt)
        {
            if(!_runner)_runner=FindFirstObjectByType<TotoPlayerController>()?.transform;
            if(!_runner)return;
            for(int j=_flights.Count-1;j>=0;j--)
            {
                var (p,elapsed)=_flights[j];elapsed+=dt;
                float u=Mathf.Clamp01(elapsed/.166f);
                var to=_runner.position+Vector3.up*.87f;
                p.Go.transform.position=Vector3.Lerp(p.BasePos,to,u)+Vector3.up*(Mathf.Sin(u*Mathf.PI)*.31f);
                p.Go.transform.localScale=Vector3.one*(1-u*u);
                if(u>=1){Burst(to);ReturnPick(p.Kind,p.Go);_flights.RemoveAt(j);}
                else _flights[j]=(p,elapsed);
            }
        }

        private struct PooledObs
        {
            public ObstacleKind Kind;
            public GameObject Go;
        }

        private struct PooledPick
        {
            public PickupKind Kind;
            public GameObject Go;
            public Vector3 BasePos;
        }

        public void Initialize()
        {
            if (_poolRoot == null)
            {
                _poolRoot = new GameObject("ObjectPool_Inactive").transform;
                _poolRoot.SetParent(transform, false);
                _poolRoot.gameObject.SetActive(false);
            }
            if (_activeRoot == null)
            {
                _activeRoot = new GameObject("Track_ActiveItems").transform;
                _activeRoot.SetParent(transform, false);
            }
        }

        public void ClearAll()
        {
            foreach (var kv in _activeObs) ReturnObs(kv.Value.Kind, kv.Value.Go);
            foreach (var kv in _activePicks) ReturnPick(kv.Value.Kind, kv.Value.Go);
            foreach(var f in _flights)ReturnPick(f.item.Kind,f.item.Go);
            _flights.Clear();_cartVariant=_goldVariant=0;
            if(_sparks)_sparks.Clear();
            _activeObs.Clear();
            _activePicks.Clear();
        }

        public void Sync(RunSimulation sim, RoutePath path, float dt)
        {
            if (sim == null || path == null) return;
            Initialize();
            _activeRoot.gameObject.SetActive(sim.State!=GameState.GameOver);
            if(sim.State==GameState.GameOver)return;
            if (sim.State == GameState.Playing) _animClock += dt;

            _seenObs.Clear();
            for (int r = 0; r < sim.ActiveRows.Count; r++)
            {
                var row = sim.ActiveRows[r];
                Vec2 pos2, tan2;
                path.Sample(row.Distance, out pos2, out tan2);
                Vec2 right2 = tan2.Right;
                Quaternion rot = Quaternion.LookRotation(new Vector3((float)tan2.X, 0f, (float)tan2.Z).normalized, Vector3.up);

                for (int i = 0; i < 3; i++)
                {
                    if (row.Smashed[i] || row.Lanes[i] == ObstacleKind.None) continue;
                    long key = ((long)row.Id << 2) | (uint)i;
                    _seenObs.Add(key);
                    if (!_activeObs.ContainsKey(key))
                    {
                        var go = RentObs(row.Lanes[i]);
                        int lane = i - 1;
                        Vec2 xz = pos2 + right2 * (lane * sim.Config.LaneWidth);
                        go.transform.SetParent(_activeRoot, false);
                        go.transform.position = new Vector3((float)xz.X, 0.03f, (float)xz.Z);
                        go.transform.rotation = rot;
                        go.SetActive(true);
                        _activeObs[key] = new PooledObs { Kind = row.Lanes[i], Go = go };
                    }
                }
            }

            _removeObs.Clear();
            foreach (var kv in _activeObs)
                if (!_seenObs.Contains(kv.Key)) _removeObs.Add(kv.Key);
            for (int i = 0; i < _removeObs.Count; i++)
            {
                long k = _removeObs[i];
                ReturnObs(_activeObs[k].Kind, _activeObs[k].Go);
                _activeObs.Remove(k);
            }

            // Pickups (Cherries / Badges / Specials / Hidden Eggs / Power-ups)
            _seenPicks.Clear();
            for (int i = 0; i < sim.ActivePickups.Count; i++)
            {
                var p = sim.ActivePickups[i];
                if(p.Collected)
                {
                    if(_activePicks.TryGetValue(p.Id,out var taken))
                    {
                        _flights.Add((taken,0));
                        _activePicks.Remove(p.Id);
                    }
                    continue;
                }
                _seenPicks.Add(p.Id);

                PooledPick item;
                if (!_activePicks.TryGetValue(p.Id, out item))
                {
                    Vec2 pos2, tan2;
                    path.Sample(p.Distance, out pos2, out tan2);
                    Vec2 xz = pos2 + tan2.Right * (p.Lane * sim.Config.LaneWidth);
                    var go = RentPick(p.Kind);
                    go.transform.SetParent(_activeRoot, false);
                    Vector3 basePos = new Vector3((float)xz.X, p.Height, (float)xz.Z);
                    go.transform.position = basePos;
                    go.SetActive(true);
                    item = new PooledPick { Kind = p.Kind, Go = go, BasePos = basePos };
                    _activePicks[p.Id] = item;
                }

                // Gentle bob & spin animation for cherries and power-ups
                float phase = _animClock * 3.5f + p.Id * 0.45f;
                item.Go.transform.position = item.BasePos + new Vector3(0f, Mathf.Sin(phase) * 0.12f, 0f);
                item.Go.transform.rotation = Quaternion.Euler(0f, (_animClock * 115f + p.Id * 25f) % 360f, 0f);
            }

            Fly(dt);
            _removePicks.Clear();
            foreach (var kv in _activePicks)
                if (!_seenPicks.Contains(kv.Key)) _removePicks.Add(kv.Key);
            for (int i = 0; i < _removePicks.Count; i++)
            {
                int k = _removePicks[i];
                ReturnPick(_activePicks[k].Kind, _activePicks[k].Go);
                _activePicks.Remove(k);
            }
        }

        private GameObject RentObs(ObstacleKind kind)
        {
            Stack<GameObject> stack;
            if (_obsPool.TryGetValue(kind, out stack) && stack.Count > 0) return stack.Pop();
            if(kind==ObstacleKind.Cart)
                return CampusArt.Spawn(new[]{"Obstacle_Cart","Obstacle_Tire","Obstacle_Suitcase","Obstacle_CleaningCart"}[_cartVariant++%4],_activeRoot);
            return ObstacleFactory.CreateObstacle(kind, _activeRoot);
        }

        private void ReturnObs(ObstacleKind kind, GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            go.transform.SetParent(_poolRoot, false);
            Stack<GameObject> stack;
            if (!_obsPool.TryGetValue(kind, out stack)) { stack = new Stack<GameObject>(); _obsPool[kind] = stack; }
            stack.Push(go);
        }

        private GameObject RentPick(PickupKind kind)
        {
            Stack<GameObject> stack;
            if (_pickPool.TryGetValue(kind, out stack) && stack.Count > 0) return stack.Pop();
            if(kind==PickupKind.GoldCherry && _goldVariant++%2==0)return CampusArt.Spawn("Pickup_Star",_activeRoot);
            return PickupFactory.CreatePickup(kind, _activeRoot);
        }

        private void ReturnPick(PickupKind kind, GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            go.transform.SetParent(_poolRoot, false);
            go.transform.localScale=Vector3.one;
            Stack<GameObject> stack;
            if (!_pickPool.TryGetValue(kind, out stack)) { stack = new Stack<GameObject>(); _pickPool[kind] = stack; }
            stack.Push(go);
        }
    }
}
