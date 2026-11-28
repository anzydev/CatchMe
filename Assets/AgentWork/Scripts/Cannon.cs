using System.Collections;
using UnityEngine;

namespace CatchMe
{
    /// <summary>
    /// A fixed launch pad at the top of the arena. Aims, charges, then hands the
    /// shot to the GameManager.
    /// </summary>
    public class Cannon : MonoBehaviour
    {
        GameManager _gm;
        int _index;
        Transform _pivot;
        Transform _barrel;
        LineRenderer _laser;
        float _recoil;
        bool _firing;
        Color _color = Pal.Cyan;

        public void Init(GameManager gm, int index, Vector3 pos)
        {
            _gm = gm;
            _index = index;
            transform.position = pos;

            GameObject baseGo = new GameObject("Base");
            baseGo.transform.SetParent(transform, false);
            baseGo.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            baseGo.transform.localScale = new Vector3(0.5f, 0.175f, 0.5f);
            baseGo.AddComponent<MeshFilter>().sharedMesh = MeshLib.Prim("cylinder");
            MeshRenderer br = baseGo.AddComponent<MeshRenderer>();
            br.sharedMaterial = MatLib.Lit(new Color(0.16f, 0.18f, 0.26f));
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            br.receiveShadows = false;

            GameObject pivotGo = new GameObject("Pivot");
            _pivot = pivotGo.transform;
            _pivot.SetParent(transform, false);
            _pivot.localPosition = new Vector3(0f, 0.55f, 0f);

            GameObject barrelGo = new GameObject("Barrel");
            _barrel = barrelGo.transform;
            _barrel.SetParent(_pivot, false);
            _barrel.localPosition = new Vector3(0f, 0.45f, 0f);
            _barrel.localScale = new Vector3(0.16f, 0.45f, 0.16f);
            barrelGo.AddComponent<MeshFilter>().sharedMesh = MeshLib.Prim("cylinder");
            MeshRenderer rr = barrelGo.AddComponent<MeshRenderer>();
            rr.sharedMaterial = MatLib.Lit(Pal.Cyan, 0.45f, Pal.Cyan * 0.6f);
            rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rr.receiveShadows = false;

            GameObject laserGo = new GameObject("Laser");
            laserGo.transform.SetParent(transform, false);
            _laser = laserGo.AddComponent<LineRenderer>();
            _laser.useWorldSpace = true;
            _laser.positionCount = 2;
            _laser.startWidth = 0.03f;
            _laser.endWidth = 0.03f;
            _laser.sharedMaterial = MatLib.Unlit(Color.white);
            _laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _laser.receiveShadows = false;
            _laser.startColor = new Color(1f, 1f, 1f, 0.8f);
            _laser.endColor = new Color(1f, 1f, 1f, 0f);
            laserGo.SetActive(false);
        }

        public Vector3 MuzzlePos()
        {
            return _pivot != null ? _pivot.TransformPoint(new Vector3(0f, 0.9f, 0f)) : transform.position;
        }

        public void Tick(float dt)
        {
            if (_pivot == null) return;
            if (!_firing)
            {
                float bob = Mathf.Sin(Time.time * 1.3f + _index * 1.3f) * 4f;
                _pivot.localRotation = Quaternion.Slerp(_pivot.localRotation, Quaternion.Euler(0f, 0f, bob), 1f - Mathf.Exp(-10f * dt));
            }
            _recoil = Mathf.MoveTowards(_recoil, 0f, 3f * dt);
            if (_barrel != null)
            {
                Vector3 p = _barrel.localPosition;
                p.y = 0.45f - _recoil * 0.25f;
                _barrel.localPosition = p;
            }
        }

        public void Fire(SpawnPlan plan)
        {
            if (_firing) return;
            StartCoroutine(FireRoutine(plan));
        }

        IEnumerator FireRoutine(SpawnPlan plan)
        {
            _firing = true;

            CannonKind kind = RollKind();
            plan.Cannon = kind;
            plan.Phys = PhysForKind(kind);
            _color = KindColor(kind);

            float dx = plan.X - _pivot.position.x;
            float dy = Mathf.Max(0.5f, _pivot.position.y - Cfg.MouthY);
            float angle = Mathf.Clamp(Mathf.Atan2(-dx, dy) * Mathf.Rad2Deg, -30f, 30f);
            _pivot.localRotation = Quaternion.Euler(0f, 0f, angle);

            if (_laser != null)
            {
                _laser.gameObject.SetActive(true);
                _laser.SetPosition(0, MuzzlePos());
                _laser.SetPosition(1, new Vector3(plan.X, Cfg.MouthY, 0f));
                _laser.startColor = new Color(_color.r, _color.g, _color.b, 0.8f);
                _laser.endColor = new Color(_color.r, _color.g, _color.b, 0f);
            }

            if (_gm.Audio != null) _gm.Audio.Play(Sfx.Tick);

            yield return new WaitForSeconds(0.38f);

            if (_laser != null) _laser.gameObject.SetActive(false);

            if (_gm != null && _gm.FiringEnabled && _gm.State == GameState.Playing)
                _gm.SpawnShot(this, plan);

            _recoil = 1f;
            if (_gm.Fx != null) _gm.Fx.MuzzleFlash(MuzzlePos(), _color);

            _firing = false;
        }

        static CannonKind RollKind()
        {
            int r = Random.Range(0, 100);
            if (r < 30) return CannonKind.Standard;
            if (r < 48) return CannonKind.Rapid;
            if (r < 62) return CannonKind.Mortar;
            if (r < 74) return CannonKind.Sniper;
            if (r < 84) return CannonKind.Glitter;
            if (r < 92) return CannonKind.Floater;
            return CannonKind.Chaos;
        }

        public static ShotPhysicsKind PhysForKind(CannonKind kind)
        {
            switch (kind)
            {
                case CannonKind.Rapid: return ShotPhysicsKind.ConstantFast;
                case CannonKind.Mortar: return ShotPhysicsKind.Gravity2G;
                case CannonKind.Sniper: return ShotPhysicsKind.Terminal;
                case CannonKind.Glitter: return ShotPhysicsKind.GravityG;
                case CannonKind.Floater: return ShotPhysicsKind.Feather;
                case CannonKind.Chaos:
                    switch (Random.Range(0, 4))
                    {
                        case 0: return ShotPhysicsKind.GravityG;
                        case 1: return ShotPhysicsKind.Feather;
                        case 2: return ShotPhysicsKind.Constant;
                        default: return ShotPhysicsKind.Drag;
                    }
                default: return ShotPhysicsKind.GravityG;
            }
        }

        public static Color KindColor(CannonKind kind)
        {
            switch (kind)
            {
                case CannonKind.Rapid: return Pal.Gold;
                case CannonKind.Mortar: return Pal.Purple;
                case CannonKind.Sniper: return Pal.Red;
                case CannonKind.Glitter: return Pal.Magenta;
                case CannonKind.Floater: return Pal.Green;
                case CannonKind.Chaos: return new Color(0.6f, 0.65f, 0.8f);
                default: return Pal.Cyan;
            }
        }
    }
}
