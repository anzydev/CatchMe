using System.Collections.Generic;
using UnityEngine;

namespace CatchMe
{
    public static class MatLib
    {
        static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        static Shader _glowShader;

        public static Shader GlowShader
        {
            get
            {
                if (_glowShader == null) _glowShader = Shader.Find("CatchMe/Glow");
                if (_glowShader == null) _glowShader = Shader.Find("Sprites/Default");
                return _glowShader;
            }
        }

        static string Key(string prefix, Color c, float extra = 0f)
        {
            return prefix + ColorUtility.ToHtmlStringRGBA(c) + ":" + extra.ToString("F3");
        }

        public static Material Lit(Color color, float smoothness = 0.35f, Color? emission = null)
        {
            string key = Key("L", color, smoothness) + (emission.HasValue ? ColorUtility.ToHtmlStringRGBA(emission.Value) : "-");
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;

            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            m.name = "Lit_" + ColorUtility.ToHtmlStringRGB(color);

            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            else if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            else if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);

            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            Cache[key] = m;
            return m;
        }

        public static Material Unlit(Color color)
        {
            string key = Key("U", color);
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;

            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            m = new Material(sh);
            m.name = "Unlit_" + ColorUtility.ToHtmlStringRGBA(color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            Cache[key] = m;
            return m;
        }

        public static Material Glow(Color color)
        {
            string key = Key("G", color);
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;

            m = new Material(GlowShader);
            m.name = "Glow_" + ColorUtility.ToHtmlStringRGBA(color);
            m.SetColor("_Color", color);
            m.mainTexture = TexLib.SoftCircleTex;
            Cache[key] = m;
            return m;
        }

        public static Material EmissiveWhite()
        {
            return Lit(Color.white, 0.55f, Color.white);
        }

        public static Material Shadow()
        {
            const string key = "S";
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;

            Shader sh = Shader.Find("Sprites/Default");
            m = new Material(sh);
            m.name = "Shadow";
            m.mainTexture = TexLib.SoftCircleTex;
            m.renderQueue = 3000;
            m.SetColor("_Color", new Color(0f, 0f, 0f, 0.45f));
            Cache[key] = m;
            return m;
        }

        public static Material Floor()
        {
            const string key = "Floor";
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;

            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            m.name = "FloorGrid";
            if (m.HasProperty("_BaseMap"))
            {
                m.SetTexture("_BaseMap", TexLib.Grid);
                m.SetTextureScale("_BaseMap", new Vector2(10f, 5f));
            }
            else if (m.HasProperty("_MainTex"))
            {
                m.SetTexture("_MainTex", TexLib.Grid);
                m.SetTextureScale("_MainTex", new Vector2(10f, 5f));
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.10f, 0.45f, 0.55f));
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.55f);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", TexLib.Grid);
            if (m.HasProperty("_EmissionColor"))
                m.SetColor("_EmissionColor", new Color(0.15f, 0.5f, 0.6f) * 0.6f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            Cache[key] = m;
            return m;
        }
    }

    public static class MeshLib
    {
        static readonly Dictionary<string, Mesh> Prims = new Dictionary<string, Mesh>();
        static Mesh _quad, _quadXZ, _gem;

        public static Mesh Prim(string type)
        {
            Mesh m;
            if (Prims.TryGetValue(type, out m) && m != null) return m;

            PrimitiveType pt = PrimitiveType.Cube;
            if (type == "sphere") pt = PrimitiveType.Sphere;
            else if (type == "capsule") pt = PrimitiveType.Capsule;
            else if (type == "cylinder") pt = PrimitiveType.Cylinder;

            GameObject go = GameObject.CreatePrimitive(pt);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
            Prims[type] = m;
            return m;
        }

        public static Mesh Quad
        {
            get
            {
                if (_quad != null) return _quad;
                Mesh m = new Mesh();
                m.name = "Quad";
                m.vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f),
                    new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f)
                };
                m.uv = new[]
                {
                    new Vector2(0f, 0f), new Vector2(1f, 0f),
                    new Vector2(0f, 1f), new Vector2(1f, 1f)
                };
                m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                m.RecalculateNormals();
                m.RecalculateBounds();
                _quad = m;
                return m;
            }
        }

        public static Mesh QuadXZ
        {
            get
            {
                if (_quadXZ != null) return _quadXZ;
                Mesh m = new Mesh();
                m.name = "QuadXZ";
                m.vertices = new[]
                {
                    new Vector3(-0.5f, 0f, -0.5f),
                    new Vector3(0.5f, 0f, -0.5f),
                    new Vector3(-0.5f, 0f, 0.5f),
                    new Vector3(0.5f, 0f, 0.5f)
                };
                m.uv = new[]
                {
                    new Vector2(0f, 0f), new Vector2(1f, 0f),
                    new Vector2(0f, 1f), new Vector2(1f, 1f)
                };
                m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
                m.RecalculateNormals();
                m.RecalculateBounds();
                _quadXZ = m;
                return m;
            }
        }

        public static Mesh Gem
        {
            get
            {
                if (_gem != null) return _gem;
                Mesh m = new Mesh();
                m.name = "Gem";
                Vector3 top = new Vector3(0f, 1f, 0f);
                Vector3 bottom = new Vector3(0f, -1f, 0f);
                Vector3[] ring =
                {
                    new Vector3(1f, 0f, 0f),
                    new Vector3(0f, 0f, 1f),
                    new Vector3(-1f, 0f, 0f),
                    new Vector3(0f, 0f, -1f)
                };

                Vector3[] v = new Vector3[6];
                v[0] = top;
                v[1] = bottom;
                for (int i = 0; i < 4; i++) v[2 + i] = ring[i];

                int[] tris = new int[24];
                int t = 0;
                for (int i = 0; i < 4; i++)
                {
                    int a = 2 + i;
                    int b = 2 + ((i + 1) % 4);
                    tris[t++] = 0; tris[t++] = b; tris[t++] = a;
                    tris[t++] = 1; tris[t++] = a; tris[t++] = b;
                }

                m.vertices = v;
                m.triangles = tris;
                m.RecalculateNormals();
                m.RecalculateBounds();
                _gem = m;
                return m;
            }
        }
    }

    public static class TexLib
    {
        static Texture2D _circle, _softCircle, _roundedTex, _grid, _gradient;
        static Sprite _rounded;

        public static Texture2D CircleTex
        {
            get
            {
                if (_circle != null) return _circle;
                const int s = 128;
                Texture2D t = New(s);
                float half = s * 0.5f;
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        float dx = x + 0.5f - half;
                        float dy = y + 0.5f - half;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01((half - d) / 2f);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                t.Apply(false, false);
                _circle = t;
                return t;
            }
        }

        public static Texture2D SoftCircleTex
        {
            get
            {
                if (_softCircle != null) return _softCircle;
                const int s = 128;
                Texture2D t = New(s);
                float half = s * 0.5f;
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        float dx = x + 0.5f - half;
                        float dy = y + 0.5f - half;
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / half;
                        float a = Mathf.Clamp01(1f - d);
                        a *= a;
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                t.Apply(false, false);
                _softCircle = t;
                return t;
            }
        }

        public static Texture2D RoundedTex
        {
            get
            {
                if (_roundedTex != null) return _roundedTex;
                const int s = 64;
                const float r = 18f;
                const float half = s * 0.5f;
                Texture2D t = New(s);
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        float px = Mathf.Abs(x + 0.5f - half) - (half - r);
                        float py = Mathf.Abs(y + 0.5f - half) - (half - r);
                        float qx = Mathf.Max(px, 0f);
                        float qy = Mathf.Max(py, 0f);
                        float dist = Mathf.Sqrt(qx * qx + qy * qy) + Mathf.Min(Mathf.Max(px, py), 0f) - r;
                        float a = Mathf.Clamp01(0.5f - dist);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                t.Apply(false, false);
                _roundedTex = t;
                return t;
            }
        }

        public static Sprite Rounded()
        {
            if (_rounded != null) return _rounded;
            _rounded = Sprite.Create(RoundedTex, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(18f, 18f, 18f, 18f));
            _rounded.name = "RoundedRect";
            return _rounded;
        }

        public static Texture2D Grid
        {
            get
            {
                if (_grid != null) return _grid;
                const int s = 256;
                Texture2D t = New(s);
                t.wrapMode = TextureWrapMode.Repeat;
                t.filterMode = FilterMode.Bilinear;
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        bool major = x == 0 || y == 0;
                        bool minor = (x % 32) == 0 || (y % 32) == 0;
                        float g = major ? 1f : minor ? 0.35f : 0.05f;
                        t.SetPixel(x, y, new Color(g, g, g, 1f));
                    }
                }
                t.Apply(false, false);
                _grid = t;
                return t;
            }
        }

        public static Texture2D Gradient
        {
            get
            {
                if (_gradient != null) return _gradient;
                const int w = 4;
                const int h = 128;
                Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t.name = "BackdropGradient";
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Bilinear;
                for (int y = 0; y < h; y++)
                {
                    float a = y / (h - 1f);
                    for (int x = 0; x < w; x++) t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                t.Apply(false, false);
                _gradient = t;
                return t;
            }
        }

        static Texture2D New(int s)
        {
            Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            t.name = "CatchMeTex" + s;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }
    }
}
