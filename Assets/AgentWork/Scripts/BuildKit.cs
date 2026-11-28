using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CatchMe
{
    public static class BuildKit
    {
        public static GameManager Build()
        {
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();

            BuildCamera(gm);
            BuildPostFx();
            BuildArena();
            BuildLights(gm);
            BuildAudioFx(gm);
            BuildProjectilePool(gm);
            BuildCatchers(gm);
            BuildCannons(gm);
            BuildDirectors(gm);
            BuildUi(gm);

            gm.Begin();
            return gm;
        }

        static void BuildCamera(GameManager gm)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = Cfg.CamPos;

            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = Cfg.CamFov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Pal.Bg;
            cam.allowHDR = true;
            cam.allowMSAA = true;

            go.AddComponent<AudioListener>();

            var rig = go.AddComponent<CameraRig>();
            rig.Init(cam);

            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;

            gm.Cam = cam;
            gm.Rig = rig;
        }

        static void BuildPostFx()
        {
            var go = new GameObject("PostFX");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "CatchMePostProfile";

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 1.15f;
            bloom.threshold.value = 0.9f;
            bloom.scatter.value = 0.6f;
            bloom.highQualityFiltering.value = false;

            var vig = profile.Add<Vignette>(true);
            vig.intensity.value = 0.34f;
            vig.smoothness.value = 0.42f;
            vig.color.value = Color.black;

            var ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.value = 0.12f;

            var grain = profile.Add<FilmGrain>(true);
            grain.intensity.value = 0.18f;
            grain.type.value = FilmGrainLookup.Thin1;

            var adj = profile.Add<ColorAdjustments>(true);
            adj.postExposure.value = 0.15f;
            adj.contrast.value = 8f;
            adj.saturation.value = 12f;

            vol.sharedProfile = profile;
        }

        static void BuildArena()
        {
            var root = new GameObject("Arena").transform;

            AddMesh(root, "Floor", MeshLib.Prim("cube"), MatLib.Floor(),
                new Vector3(0f, -0.1f, 2.5f), new Vector3(21f, 0.2f, 11f));

            var backdropMat = new Material(Shader.Find("Sprites/Default"));
            backdropMat.name = "Backdrop";
            backdropMat.mainTexture = TexLib.Gradient;
            backdropMat.SetColor("_Color", new Color(0.07f, 0.22f, 0.42f, 0.55f));
            AddMesh(root, "Backdrop", MeshLib.Quad, backdropMat,
                new Vector3(0f, 5.3f, 8.2f), new Vector3(30f, 14f, 1f));

            BuildStars(root);

            AddMesh(root, "NeonLeft", MeshLib.Prim("cube"),
                MatLib.Lit(new Color(0.05f, 0.5f, 0.6f), 0.6f, Pal.Cyan * 2.2f),
                new Vector3(-Cfg.WallX, 5.3f, 0f), new Vector3(0.08f, 10.6f, 0.08f));
            AddMesh(root, "NeonRight", MeshLib.Prim("cube"),
                MatLib.Lit(new Color(0.6f, 0.12f, 0.35f), 0.6f, Pal.Magenta * 2.2f),
                new Vector3(Cfg.WallX, 5.3f, 0f), new Vector3(0.08f, 10.6f, 0.08f));
            AddMesh(root, "NeonTop", MeshLib.Prim("cube"),
                MatLib.Lit(new Color(0.4f, 0.2f, 0.7f), 0.6f, Pal.Purple * 2f),
                new Vector3(0f, 10.5f, 0f), new Vector3(17f, 0.08f, 0.08f));
            AddMesh(root, "NeonFront", MeshLib.Prim("cube"),
                MatLib.Lit(new Color(0.6f, 0.12f, 0.35f), 0.6f, Pal.Magenta * 1.6f),
                new Vector3(0f, 0.05f, -1.5f), new Vector3(17f, 0.06f, 0.06f));

            BuildPlatform(root, "PlatformL", -6.9f, 7.9f);
            BuildPlatform(root, "PlatformR", 6.9f, 7.9f);
            BuildPlatform(root, "PlatformML", -2.4f, 8.55f);
            BuildPlatform(root, "PlatformMR", 2.4f, 8.55f);
        }

        static void BuildStars(Transform root)
        {
            var starRoot = new GameObject("Stars").transform;
            starRoot.SetParent(root, false);

            var mat = MatLib.Glow(Color.white);
            Color[] cols = { Pal.Cyan, Pal.Magenta, Pal.Gold, Color.white };

            for (int i = 0; i < 90; i++)
            {
                float x = Random.Range(-14f, 14f);
                float y = Random.Range(0.5f, 12f);
                float z = Random.Range(6.5f, 8f);
                float s = Random.Range(0.05f, 0.18f);

                var go = AddMesh(starRoot, "Star" + i, MeshLib.Quad, mat,
                    new Vector3(x, y, z), new Vector3(s, s, 1f));

                Color c = cols[Random.Range(0, cols.Length)];
                c.a = Random.Range(0.25f, 0.7f);
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_Color", c);
                go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
            }
        }

        static void BuildPlatform(Transform root, string name, float x, float y)
        {
            AddMesh(root, name, MeshLib.Prim("cylinder"),
                MatLib.Lit(new Color(0.12f, 0.14f, 0.22f), 0.5f),
                new Vector3(x, y - 0.42f, 0.15f), new Vector3(1.35f, 0.16f, 1.35f));

            var glow = AddMesh(root, name + "Glow", MeshLib.QuadXZ, MatLib.Glow(Color.white),
                new Vector3(x, y - 0.25f, 0.15f), new Vector3(1.9f, 1f, 1.9f));

            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_Color", new Color(0.2f, 0.7f, 1f, 0.28f));
            glow.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
        }

        static void BuildLights(GameManager gm)
        {
            var keyGo = new GameObject("Key Light");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            key.intensity = 0.55f;
            key.color = Color.white;
            key.shadows = LightShadows.None;
            gm.KeyLight = key;

            AddPointLight("Rim Cyan", new Vector3(-7f, 6f, -4f), Pal.Cyan, 22f, 20f);
            AddPointLight("Rim Magenta", new Vector3(7f, 6f, -4f), Pal.Magenta, 22f, 20f);
            AddPointLight("Fill", new Vector3(0f, 8f, -8f), new Color(0.5f, 0.7f, 1f), 12f, 24f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.08f, 0.09f, 0.14f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 22f;
            RenderSettings.fogEndDistance = 50f;
            RenderSettings.fogColor = Pal.Bg;
        }

        static void AddPointLight(string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        static void BuildAudioFx(GameManager gm)
        {
            var audioGo = new GameObject("Audio");
            gm.Audio = audioGo.AddComponent<AudioManager>();
            gm.Audio.Init(gm);

            var fxGo = new GameObject("FX");
            gm.Fx = fxGo.AddComponent<FxManager>();
            gm.Fx.Init(gm);
        }

        static void BuildProjectilePool(GameManager gm)
        {
            var root = new GameObject("Projectiles").transform;
            gm.ProjectilesRoot = root;

            for (int i = 0; i < 72; i++)
            {
                var go = new GameObject("Shot" + i);
                go.transform.SetParent(root, false);
                var p = go.AddComponent<Projectile>();
                p.Build(gm);
                go.SetActive(false);
                gm.Pool.Add(p);
            }
        }

        static void BuildCatchers(GameManager gm)
        {
            var pGo = new GameObject("Player");
            gm.Player = pGo.AddComponent<PlayerCatcher>();
            gm.Player.Init(gm, Team.Player);

            var rGo = new GameObject("Rival");
            gm.Rival = rGo.AddComponent<RivalAI>();
            gm.Rival.Init(gm, Team.Rival);

            var dGo = new GameObject("Decoy");
            gm.Decoy = dGo.AddComponent<DecoyCatcher>();
            gm.Decoy.Init(gm, Team.Player);
            gm.Decoy.Deactivate();
        }

        static void BuildCannons(GameManager gm)
        {
            var root = new GameObject("Cannons").transform;
            Vector3[] positions =
            {
                new Vector3(-6.9f, 7.9f, 0f),
                new Vector3(6.9f, 7.9f, 0f),
                new Vector3(-2.4f, 8.55f, 0f),
                new Vector3(2.4f, 8.55f, 0f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                var go = new GameObject("Cannon" + i);
                go.transform.SetParent(root, false);
                var c = go.AddComponent<Cannon>();
                c.Init(gm, i, positions[i]);
                gm.Cannons.Add(c);
            }
        }

        static void BuildDirectors(GameManager gm)
        {
            var go = new GameObject("Directors");
            gm.Spawner = go.AddComponent<SpawnDirector>();
            gm.Spawner.Init(gm);
            gm.Events = go.AddComponent<EventDirector>();
            gm.Events.Init(gm);
        }

        static void BuildUi(GameManager gm)
        {
            var go = new GameObject("UI Manager");
            gm.UI = go.AddComponent<UIManager>();
            gm.UI.Init(gm);
        }

        static GameObject AddMesh(Transform parent, string name, Mesh mesh, Material mat,
            Vector3 localPos, Vector3 localScale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            return go;
        }
    }
}
