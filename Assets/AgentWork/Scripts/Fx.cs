using UnityEngine;

namespace CatchMe
{
    /// <summary>
    /// Juice layer: pooled additive sparks, floating score text and the rival's
    /// speech bubble. Everything is created procedurally and driven by the
    /// GameManager's unscaled tick so pausing does not freeze feedback.
    /// </summary>
    public class FxManager : MonoBehaviour
    {
        GameManager _gm;
        SparkPool _sparks;
        PopupPool _popups;
        SpeechBubble _speech;

        static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public void Init(GameManager gm)
        {
            _gm = gm;
            _sparks = new SparkPool(transform, 160);
            _popups = new PopupPool(transform, 16);
            _speech = new SpeechBubble(transform);
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) dt = Time.unscaledDeltaTime;
            if (_sparks != null) _sparks.Tick(dt);
            if (_popups != null) _popups.Tick(dt);
            if (_speech != null) _speech.Tick(dt, _gm != null ? _gm.Rival : null);
        }

        public void CatchBurst(Vector3 pos, Color color, int count = 14)
        {
            if (_sparks == null) return;
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.85f + 0.35f, Random.Range(-0.15f, 0.15f));
                Color c = Color.Lerp(color, Color.white, Random.Range(0f, 0.35f));
                _sparks.Spawn(pos + Random.insideUnitSphere * 0.12f, dir.normalized,
                    Random.Range(3.2f, 7.2f), c, Random.Range(0.35f, 0.7f), Random.Range(0.16f, 0.38f));
            }
        }

        public void MuzzleFlash(Vector3 pos, Color color)
        {
            if (_sparks == null) return;
            for (int i = 0; i < 6; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), Random.Range(-0.2f, 0.2f));
                _sparks.Spawn(pos, dir.normalized, Random.Range(1.5f, 3.5f),
                    Color.Lerp(color, Color.white, 0.4f), Random.Range(0.2f, 0.35f), Random.Range(0.12f, 0.24f));
            }
        }

        public void Popup(string text, float x, float y, Color color)
        {
            if (_popups != null) _popups.Show(text, x, y, color);
        }

        public void RivalSays(string text)
        {
            if (_speech != null) _speech.Say(text);
        }
    }

    /// <summary>Round-robin pool of additive glow quads.</summary>
    class SparkPool
    {
        class Spark
        {
            public Transform T;
            public MeshRenderer R;
            public Vector3 Vel;
            public Color Color;
            public float Life;
            public float MaxLife;
            public float Size;
            public bool On;
        }

        readonly Spark[] _items;
        readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();
        int _next;

        public SparkPool(Transform parent, int count)
        {
            _items = new Spark[count];
            Material mat = MatLib.Glow(Color.white);

            Transform root = new GameObject("Sparks").transform;
            root.SetParent(parent, false);

            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("Spark" + i);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = MeshLib.Quad;
                MeshRenderer r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.SetActive(false);
                _items[i] = new Spark { T = go.transform, R = r };
            }
        }

        public void Spawn(Vector3 pos, Vector3 dir, float speed, Color color, float life, float size)
        {
            Spark s = _items[_next];
            _next = (_next + 1) % _items.Length;

            s.On = true;
            s.T.gameObject.SetActive(true);
            s.T.position = pos;
            s.T.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            s.T.localScale = Vector3.one * size;
            s.Vel = dir * speed;
            s.Color = color;
            s.Life = life;
            s.MaxLife = life;
            s.Size = size;

            _mpb.Clear();
            _mpb.SetColor("_Color", color);
            s.R.SetPropertyBlock(_mpb);
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < _items.Length; i++)
            {
                Spark s = _items[i];
                if (!s.On) continue;

                s.Life -= dt;
                if (s.Life <= 0f)
                {
                    s.On = false;
                    s.T.gameObject.SetActive(false);
                    continue;
                }

                s.T.position += s.Vel * dt;
                s.Vel *= 1f / (1f + 2f * dt);

                float k = s.Life / s.MaxLife;
                s.T.localScale = Vector3.one * (s.Size * (0.4f + 0.6f * k));

                Color c = s.Color;
                c.a = k * k;
                _mpb.Clear();
                _mpb.SetColor("_Color", c);
                s.R.SetPropertyBlock(_mpb);
            }
        }
    }

    /// <summary>Round-robin pool of floating 3D score labels.</summary>
    class PopupPool
    {
        class Popup
        {
            public Transform T;
            public TextMesh Tm;
            public Color Base;
            public float Life;
            public float MaxLife;
            public bool On;
        }

        readonly Popup[] _items;
        int _next;

        public PopupPool(Transform parent, int count)
        {
            Transform root = new GameObject("Popups").transform;
            root.SetParent(parent, false);
            _items = new Popup[count];
            for (int i = 0; i < count; i++) _items[i] = Make(root, i);
        }

        static Popup Make(Transform root, int index)
        {
            GameObject go = new GameObject("Popup" + index);
            go.transform.SetParent(root, false);

            TextMesh tm = go.AddComponent<TextMesh>();
            tm.font = FxManager.Font;
            tm.fontSize = 64;
            tm.characterSize = 0.1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.white;

            MeshRenderer r = go.GetComponent<MeshRenderer>();
            if (r == null) r = go.AddComponent<MeshRenderer>();
            if (tm.font != null) r.sharedMaterial = tm.font.material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            go.SetActive(false);
            return new Popup { T = go.transform, Tm = tm };
        }

        public void Show(string text, float x, float y, Color color)
        {
            Popup p = _items[_next];
            _next = (_next + 1) % _items.Length;

            p.On = true;
            p.Life = p.MaxLife = 1f;
            p.Base = color;
            p.Tm.text = text;
            p.Tm.color = color;
            p.T.gameObject.SetActive(true);
            p.T.position = new Vector3(x, y, -1.2f);
            p.T.localScale = Vector3.one * 0.9f;
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < _items.Length; i++)
            {
                Popup p = _items[i];
                if (!p.On) continue;

                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    p.On = false;
                    p.T.gameObject.SetActive(false);
                    continue;
                }

                float e = 1f - p.Life / p.MaxLife;

                Vector3 pos = p.T.position;
                pos.y += 1.6f * dt;
                p.T.position = pos;

                float pop = 0.9f + 0.2f * Mathf.Min(1f, e * 4f);
                p.T.localScale = Vector3.one * pop;

                Color c = p.Base;
                c.a = Mathf.Clamp01(p.Life / 0.35f);
                p.Tm.color = c;
            }
        }
    }

    /// <summary>Short-lived line that follows the rival catcher.</summary>
    class SpeechBubble
    {
        readonly Transform _t;
        readonly TextMesh _tm;
        float _life;
        float _maxLife;

        public SpeechBubble(Transform parent)
        {
            GameObject go = new GameObject("Speech");
            _t = go.transform;
            _t.SetParent(parent, false);

            _tm = go.AddComponent<TextMesh>();
            _tm.font = FxManager.Font;
            _tm.fontSize = 48;
            _tm.characterSize = 0.07f;
            _tm.anchor = TextAnchor.MiddleCenter;
            _tm.alignment = TextAlignment.Center;
            _tm.color = Pal.Magenta;

            MeshRenderer r = go.GetComponent<MeshRenderer>();
            if (r == null) r = go.AddComponent<MeshRenderer>();
            if (_tm.font != null) r.sharedMaterial = _tm.font.material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            go.SetActive(false);
        }

        public void Say(string text)
        {
            _tm.text = text;
            _life = _maxLife = 2f;
            _t.gameObject.SetActive(true);
        }

        public void Tick(float dt, RivalAI rival)
        {
            if (_life <= 0f) return;

            _life -= dt;
            if (_life <= 0f)
            {
                _t.gameObject.SetActive(false);
                return;
            }

            float x = rival != null ? rival.X : _t.position.x;
            float bob = Mathf.Sin(Time.time * 6f) * 0.06f;
            _t.position = new Vector3(x, Cfg.MouthY + 1.75f + bob, -0.6f);

            float e = 1f - _life / _maxLife;
            _t.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, Mathf.Min(1f, e * 8f));

            Color c = Pal.Magenta;
            c.a = Mathf.Clamp01(_life / 0.4f);
            _tm.color = c;
        }
    }
}
