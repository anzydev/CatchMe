using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CatchMe
{
    internal static class UIF
    {
        static Sprite _white;
        static Sprite _rounded;
        static Font _font;

        public static Sprite White
        {
            get
            {
                if (_white == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    var px = new Color32[16];
                    for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                    tex.SetPixels32(px);
                    tex.Apply();
                    tex.hideFlags = HideFlags.HideAndDontSave;
                    _white = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
                    _white.hideFlags = HideFlags.HideAndDontSave;
                }
                return _white;
            }
        }

        public static Sprite Rounded
        {
            get
            {
                if (_rounded == null) _rounded = TexLib.Rounded();
                return _rounded;
            }
        }

        public static Font Font
        {
            get
            {
                if (_font == null)
                    _font = Resources.GetBuiltinResource<UnityEngine.Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static GameObject Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        public static RectTransform Anchor(GameObject go, float ax, float ay, float px, float py, float w, float h)
        {
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(ax, ay);
            rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(px, py);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static void Stretch(GameObject go, float pad = 0f)
        {
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        public static Image Img(GameObject go, Color color, Sprite sprite = null, bool sliced = false)
        {
            var img = go.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : White;
            img.color = color;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            return img;
        }

        public static Image Fill(GameObject go, Color color)
        {
            var img = Img(go, color);
            Stretch(go);
            return img;
        }

        public static Image Dim(Transform parent, float alpha)
        {
            return Fill(Node("Dim", parent), new Color(0.01f, 0.02f, 0.05f, alpha));
        }

        public static Text Txt(GameObject go, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal, bool wrap = false)
        {
            var t = go.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = wrap ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;
            return t;
        }

        public static Outline Stroke(GameObject go, Color color, float dist)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(dist, -dist);
            return o;
        }

        public static UIButton Btn(GameObject go, string label, System.Action action, int size = 26)
        {
            var img = go.AddComponent<Image>();
            img.sprite = White;
            img.raycastTarget = false;
            var btn = go.AddComponent<UIButton>();
            var labelGo = Node("Label", go.transform);
            Stretch(labelGo, 4f);
            var txt = Txt(labelGo, label, size, Color.white);
            btn.Init(img, txt, action);
            return btn;
        }

        public static GameObject Panel(Transform parent, string name, float w, float h)
        {
            var go = Node(name, parent);
            Anchor(go, 0.5f, 0.5f, 0f, 0f, w, h);
            Img(go, Pal.Panel, Rounded, true);
            return go;
        }
    }

    public class UIButton : MonoBehaviour
    {
        public Image Img;
        public Text Label;
        public System.Action Action;

        static readonly Color BaseColor = new Color(0.08f, 0.12f, 0.22f, 0.92f);
        static readonly Color HoverColor = new Color(0.13f, 0.22f, 0.36f, 0.98f);
        static readonly Color PressColor = new Color(0.18f, 0.3f, 0.48f, 1f);
        static readonly Color SelectedColor = new Color(0.1f, 0.3f, 0.42f, 0.95f);

        bool _hover;
        bool _selected;
        float _pressUntil;

        public void Init(Image img, Text label, System.Action action)
        {
            Img = img;
            Label = label;
            Action = action;
            ApplyColor();
        }

        public void SetHover(bool v)
        {
            if (_hover == v) return;
            _hover = v;
            ApplyColor();
        }

        public void SetSelected(bool v)
        {
            if (_selected == v) return;
            _selected = v;
            ApplyColor();
        }

        public void Press()
        {
            _pressUntil = Time.unscaledTime + 0.14f;
            ApplyColor();
            var gm = GameManager.I;
            if (gm != null && gm.Audio != null) gm.Audio.Play(Sfx.Button, 0.8f);
            if (Action != null) Action();
        }

        void Update()
        {
            if (_pressUntil > 0f && Time.unscaledTime >= _pressUntil)
            {
                _pressUntil = 0f;
                ApplyColor();
            }
        }

        void ApplyColor()
        {
            if (Img == null) return;
            Color c;
            if (_pressUntil > 0f && Time.unscaledTime < _pressUntil) c = PressColor;
            else if (_hover) c = HoverColor;
            else if (_selected) c = SelectedColor;
            else c = BaseColor;
            Img.color = c;
            if (Label != null)
                Label.color = _selected ? Pal.Gold : (_hover ? Color.white : Pal.Dim);
        }
    }

    public class UIManager : MonoBehaviour
    {
        GameManager _gm;

        GameObject _menu, _hud, _pause, _roundOver, _howTo, _settings;
        GameObject _banner, _toast, _countdown;
        Text _bannerText, _toastText, _countdownText;
        RectTransform _bannerRt, _countdownRt;
        Color _bannerColor;
        float _bannerTimer, _toastTimer, _countdownTimer;

        Image _flash;
        Color _flashColor;
        float _flashTimer;
        float _clickGuardUntil;

        Text _score, _rival, _timer, _lives, _mode, _comboText, _dashLabel, _best;
        Image[] _chipBg;
        Text[] _chipText;
        RectTransform _comboFillRt, _dashFillRt;
        GameObject _comboBarBg;

        Text _roTitle, _roReason, _roStats;

        int _lastScore = int.MinValue;
        int _lastRival = int.MinValue;
        int _lastLives = int.MinValue;
        int _lastLevel = int.MinValue;
        int _lastCombo = int.MinValue;

        readonly List<UIButton> _buttons = new List<UIButton>();
        readonly List<UIButton> _diffButtons = new List<UIButton>();
        readonly List<Text> _muteLabels = new List<Text>();

        const float BannerLife = 2f;
        const float ToastLife = 1.6f;
        const float CountdownPop = 0.22f;
        const float FlashLife = 0.25f;
        const float ScreenClickGuard = 0.25f;

        const string HowToText =
            "CATCH\n" +
            "Move with the mouse, arrow keys or left stick. Coins landing in your basket " +
            "score points. Chain catches within 3.5s to build a combo up to x5. " +
            "Dash with SPACE or the A button for a burst of speed.\n\n" +
            "DANGER\n" +
            "Bombs cost a life in Endless and -20 in Duel. Cursed coins drain your score. " +
            "A stunned basket cannot catch anything.\n\n" +
            "POWERUPS\n" +
            "Magnet pulls coins to you, Grow widens the basket, Double doubles points, " +
            "SlowMo slows falling, Shield blocks one bomb, Freeze stalls your rival, " +
            "Repel pushes bombs away, Surge boosts everything, CoinRain showers coins, " +
            "Decoy distracts the rival.\n\n" +
            "MODES\n" +
            "Duel: 90 seconds against a rival - the highest score wins.\n" +
            "Endless: 3 lives, level up every 20s, survive as long as you can.";

        public void Init(GameManager gm)
        {
            _gm = gm;
            var canvasGo = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = gm.Cam;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGo.transform;

            BuildMenu(root);
            BuildHud(root);
            BuildPause(root);
            BuildRoundOver(root);
            BuildHowTo(root);
            BuildSettings(root);
            BuildFlash(root);

            RefreshDifficulty();
            RefreshMute();
            ShowMenu();
        }

        void BuildMenu(RectTransform root)
        {
            _menu = UIF.Node("Menu", root);
            UIF.Stretch(_menu);

            var titleGo = UIF.Node("Title", _menu.transform);
            UIF.Anchor(titleGo, 0.5f, 0.5f, 0f, 286f, 1100f, 110f);
            UIF.Txt(titleGo, "COIN CATCHER", 64, Pal.Cyan,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UIF.Stroke(titleGo, Pal.Magenta, 4f);

            MakeButton(_menu.transform, "START DUEL // 90 SEC", 88f, 420f, 64f,
                () => _gm.StartMatch(MatchMode.Duel, _gm.Diff), 22);
            MakeButton(_menu.transform, "ENDLESS // 3 LIVES", 18f, 420f, 58f,
                () => _gm.StartMatch(MatchMode.Endless), 20);
            MakeButton(_menu.transform, "HOW TO PLAY", -48f, 420f, 52f, ShowHowTo, 18);
            MakeButton(_menu.transform, "SETTINGS", -108f, 420f, 52f, ShowSettings, 18);
            MakeButton(_menu.transform, "QUIT", -168f, 420f, 48f, QuitGame, 17);

            var diffLabelGo = UIF.Node("DiffLabel", _menu.transform);
            UIF.Anchor(diffLabelGo, 0.5f, 0.5f, 0f, -246f, 600f, 26f);
            UIF.Txt(diffLabelGo, "DIFFICULTY", 18, Pal.Dim);

            MakeDiffButtons(_menu.transform, -282f, 130f, 42f, 150f);

            var bestGo = UIF.Node("Best", _menu.transform);
            UIF.Anchor(bestGo, 0.5f, 0.5f, 0f, -350f, 900f, 24f);
            _best = UIF.Txt(bestGo, "", 16, Pal.Dim);

            var controlsGo = UIF.Node("Controls", _menu.transform);
            UIF.Anchor(controlsGo, 0.5f, 0.5f, 0f, -402f, 1100f, 24f);
            UIF.Txt(controlsGo, "MOVE: MOUSE OR ARROWS     DASH: SPACE", 14,
                new Color(Pal.Dim.r, Pal.Dim.g, Pal.Dim.b, 0.82f));
        }

        void BuildHud(RectTransform root)
        {
            _hud = UIF.Node("Hud", root);
            UIF.Stretch(_hud);

            _score = HudText("Score", 0f, 1f, 160f, -44f, 300f, 64f, 42, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            _rival = HudText("Rival", 1f, 1f, -160f, -44f, 300f, 64f, 38, Pal.Magenta, TextAnchor.MiddleRight, FontStyle.Bold);
            _timer = HudText("Timer", 0.5f, 1f, 0f, -46f, 500f, 80f, 52, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            _lives = HudText("Lives", 0f, 1f, 190f, -96f, 340f, 30f, 18, Pal.Dim, TextAnchor.MiddleLeft, FontStyle.Normal);
            _mode = HudText("Mode", 1f, 1f, -150f, -96f, 300f, 30f, 18, Pal.Dim, TextAnchor.MiddleRight, FontStyle.Normal);
            _comboText = HudText("Combo", 0.5f, 1f, 0f, -118f, 500f, 46f, 32, Pal.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);

            var comboBg = UIF.Node("ComboBarBg", _hud.transform);
            UIF.Anchor(comboBg, 0.5f, 1f, 0f, -148f, 220f, 8f);
            UIF.Img(comboBg, new Color(Pal.Gold.r, Pal.Gold.g, Pal.Gold.b, 0.15f));
            _comboBarBg = comboBg;
            var comboFill = UIF.Node("ComboBarFill", comboBg.transform);
            UIF.Img(comboFill, Pal.Gold);
            _comboFillRt = (RectTransform)comboFill.transform;
            _comboFillRt.anchorMin = Vector2.zero;
            _comboFillRt.anchorMax = Vector2.one;
            _comboFillRt.offsetMin = Vector2.zero;
            _comboFillRt.offsetMax = Vector2.zero;

            var dashBg = UIF.Node("DashBarBg", _hud.transform);
            UIF.Anchor(dashBg, 0f, 0f, 150f, 34f, 220f, 10f);
            UIF.Img(dashBg, new Color(0.3f, 0.6f, 0.8f, 0.18f));
            var dashFill = UIF.Node("DashBarFill", dashBg.transform);
            UIF.Img(dashFill, Pal.Cyan);
            _dashFillRt = (RectTransform)dashFill.transform;
            _dashFillRt.anchorMin = Vector2.zero;
            _dashFillRt.anchorMax = Vector2.one;
            _dashFillRt.offsetMin = Vector2.zero;
            _dashFillRt.offsetMax = Vector2.zero;
            _dashLabel = HudText("DashLabel", 0f, 0f, 150f, 56f, 220f, 24f, 16, Pal.Dim, TextAnchor.MiddleCenter, FontStyle.Normal);

            _chipBg = new Image[5];
            _chipText = new Text[5];
            for (int i = 0; i < 5; i++)
            {
                var chip = UIF.Node("Chip" + i, _hud.transform);
                UIF.Anchor(chip, 0f, 0.5f, 86f, 78f - i * 46f, 150f, 36f);
                _chipBg[i] = UIF.Img(chip, new Color(1f, 1f, 1f, 0f), UIF.Rounded, true);
                var labelGo = UIF.Node("Label", chip.transform);
                UIF.Stretch(labelGo, 6f);
                _chipText[i] = UIF.Txt(labelGo, "", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                chip.SetActive(false);
            }

            _banner = UIF.Node("Banner", _hud.transform);
            UIF.Anchor(_banner, 0.5f, 0.5f, 0f, 120f, 1000f, 90f);
            _bannerRt = (RectTransform)_banner.transform;
            _bannerText = UIF.Txt(_banner, "", 54, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            _banner.SetActive(false);

            _toast = UIF.Node("Toast", _hud.transform);
            UIF.Anchor(_toast, 0.5f, 0.5f, 0f, -40f, 800f, 60f);
            _toastText = UIF.Txt(_toast, "", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            _toast.SetActive(false);

            _countdown = UIF.Node("Countdown", _hud.transform);
            UIF.Anchor(_countdown, 0.5f, 0.5f, 0f, 40f, 600f, 260f);
            _countdownRt = (RectTransform)_countdown.transform;
            _countdownText = UIF.Txt(_countdown, "", 200, Pal.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _countdown.SetActive(false);
        }

        void BuildPause(RectTransform root)
        {
            _pause = UIF.Node("Pause", root);
            UIF.Stretch(_pause);
            UIF.Dim(_pause.transform, 0.62f);
            var panel = UIF.Panel(_pause.transform, "Panel", 560f, 480f);
            PanelText(panel.transform, "PAUSED", 170f, 56, Color.white, FontStyle.Bold, 500f, 80f);
            MakeButton(panel.transform, "RESUME", 80f, 380f, 60f, _gm.Resume);
            MakeButton(panel.transform, "RESTART", 10f, 380f, 60f, _gm.Restart);
            MakeButton(panel.transform, "MAIN MENU", -60f, 380f, 60f, _gm.ToMenu);
            MakeMuteButton(panel.transform, -130f);
        }

        void BuildRoundOver(RectTransform root)
        {
            _roundOver = UIF.Node("RoundOver", root);
            UIF.Stretch(_roundOver);
            UIF.Dim(_roundOver.transform, 0.62f);
            var panel = UIF.Panel(_roundOver.transform, "Panel", 700f, 560f);
            _roTitle = PanelText(panel.transform, "VICTORY", 200f, 64, Pal.Green, FontStyle.Bold, 620f, 90f);
            _roReason = PanelText(panel.transform, "", 138f, 24, Pal.Dim, FontStyle.Normal, 620f, 40f);
            var statsGo = UIF.Node("Stats", panel.transform);
            UIF.Anchor(statsGo, 0.5f, 0.5f, 0f, 40f, 640f, 130f);
            _roStats = UIF.Txt(statsGo, "", 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Normal, true);
            _roStats.lineSpacing = 1.25f;
            MakeButton(panel.transform, "REMATCH", -150f, 300f, 60f, _gm.Rematch);
            MakeButton(panel.transform, "MAIN MENU", -225f, 300f, 60f, _gm.ToMenu);
        }

        void BuildHowTo(RectTransform root)
        {
            _howTo = UIF.Node("HowTo", root);
            UIF.Stretch(_howTo);
            UIF.Dim(_howTo.transform, 0.7f);
            var panel = UIF.Panel(_howTo.transform, "Panel", 900f, 640f);
            PanelText(panel.transform, "HOW TO PLAY", 268f, 44, Pal.Cyan, FontStyle.Bold, 800f, 70f);
            var bodyGo = UIF.Node("Body", panel.transform);
            UIF.Anchor(bodyGo, 0.5f, 0.5f, 0f, 20f, 800f, 420f);
            var body = UIF.Txt(bodyGo, HowToText, 20, Color.white, TextAnchor.UpperLeft, FontStyle.Normal, true);
            body.lineSpacing = 1.2f;
            MakeButton(panel.transform, "BACK", -268f, 260f, 56f, _gm.ToMenu);
        }

        void BuildSettings(RectTransform root)
        {
            _settings = UIF.Node("Settings", root);
            UIF.Stretch(_settings);
            UIF.Dim(_settings.transform, 0.7f);
            var panel = UIF.Panel(_settings.transform, "Panel", 600f, 480f);
            PanelText(panel.transform, "SETTINGS", 170f, 48, Pal.Cyan, FontStyle.Bold, 540f, 80f);
            MakeMuteButton(panel.transform, 80f);
            PanelText(panel.transform, "DIFFICULTY", 16f, 18, Pal.Dim, FontStyle.Normal, 540f, 30f);
            MakeDiffButtons(panel.transform, -40f, 130f, 46f, 150f);
            MakeButton(panel.transform, "BACK", -170f, 260f, 56f, _gm.ToMenu);
        }

        void BuildFlash(RectTransform root)
        {
            var go = UIF.Node("Flash", root);
            _flash = UIF.Fill(go, new Color(1f, 1f, 1f, 0f));
        }

        Text HudText(string name, float ax, float ay, float px, float py, float w, float h,
            int size, Color color, TextAnchor anchor, FontStyle style)
        {
            var go = UIF.Node(name, _hud.transform);
            UIF.Anchor(go, ax, ay, px, py, w, h);
            return UIF.Txt(go, "", size, color, anchor, style);
        }

        Text PanelText(Transform parent, string text, float y, int size, Color color, FontStyle style,
            float w, float h, bool wrap = false)
        {
            var go = UIF.Node("T_" + text, parent);
            UIF.Anchor(go, 0.5f, 0.5f, 0f, y, w, h);
            return UIF.Txt(go, text, size, color, TextAnchor.MiddleCenter, style, wrap);
        }

        UIButton MakeButton(Transform parent, string label, float y, float w, float h,
            System.Action action, int size = 26, float x = 0f)
        {
            var go = UIF.Node("Btn_" + label, parent);
            UIF.Anchor(go, 0.5f, 0.5f, x, y, w, h);
            var btn = UIF.Btn(go, label, action, size);
            _buttons.Add(btn);
            return btn;
        }

        void MakeDiffButtons(Transform parent, float y, float w, float h, float spacing)
        {
            string[] names = { "EASY", "NORMAL", "HARD" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var btn = MakeButton(parent, names[i], y, w, h,
                    () => _gm.SetDifficulty((Difficulty)idx), 18, (i - 1) * spacing);
                _diffButtons.Add(btn);
            }
        }

        void MakeMuteButton(Transform parent, float y)
        {
            var btn = MakeButton(parent, "SOUND: ON", y, 320f, 56f, () => _gm.SetMuted(!_gm.IsMuted()));
            _muteLabels.Add(btn.Label);
        }

        void Show(GameObject screen)
        {
            _menu.SetActive(screen == _menu);
            _hud.SetActive(screen == _hud);
            _pause.SetActive(screen == _pause);
            _roundOver.SetActive(screen == _roundOver);
            _howTo.SetActive(screen == _howTo);
            _settings.SetActive(screen == _settings);
            // Ignore the focus click that opened a screen before accepting menu input.
            _clickGuardUntil = Time.unscaledTime + ScreenClickGuard;
        }

        public void ShowMenu()
        {
            Show(_menu);
            RefreshDifficulty();
            RefreshBest();
            RefreshMute();
            HideBannerToast();
            _countdown.SetActive(false);
        }

        public void ShowHUD(MatchMode mode)
        {
            Show(_hud);
            _mode.text = mode == MatchMode.Duel ? "DUEL" : "ENDLESS";
            _lives.text = mode == MatchMode.Duel ? "FIRST TO " + Cfg.DuelTarget : "LIVES " + _gm.Lives;
            _lastScore = int.MinValue;
            _lastRival = int.MinValue;
            _lastLives = int.MinValue;
            _lastLevel = int.MinValue;
            _lastCombo = int.MinValue;
            HideBannerToast();
            _countdown.SetActive(false);
            _comboFillRt.anchorMax = new Vector2(0f, 1f);
            UpdateHud();
        }

        public void ShowPause()
        {
            Show(_pause);
            RefreshMute();
        }

        public void ShowRoundOver(bool win, string reason)
        {
            Show(_roundOver);
            _roTitle.text = win ? "VICTORY" : "DEFEAT";
            _roTitle.color = win ? Pal.Green : Pal.Red;
            _roReason.text = reason;
            _roStats.text =
                "SCORE " + _gm.ScorePlayer + " : " + _gm.ScoreRival + "\n" +
                "CATCHES " + _gm.Catches + "   PERFECT " + _gm.Perfects + "   STOLEN " + _gm.Steals + "\n" +
                "MAX COMBO " + _gm.MaxCombo + "\n" +
                "BEST " + (_gm.Mode == MatchMode.Duel ? _gm.BestDuel : _gm.BestEndless);
            Flash(win ? Pal.Gold : Pal.Red, 0.5f);
        }

        public void ShowHowTo()
        {
            Show(_howTo);
            _gm.State = GameState.HowTo;
        }

        public void ShowSettings()
        {
            Show(_settings);
            _gm.State = GameState.Settings;
            RefreshDifficulty();
            RefreshMute();
        }

        public void SetCountdown(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                _countdown.SetActive(false);
                return;
            }
            _countdown.SetActive(true);
            _countdownText.text = s;
            _countdownText.color = Pal.Gold;
            _countdownTimer = 0f;
            _countdownRt.localScale = Vector3.one;
        }

        public void Banner(string text, Color color)
        {
            _banner.SetActive(true);
            _bannerText.text = text;
            _bannerColor = color;
            _bannerTimer = 0f;
            _bannerRt.localScale = Vector3.one;
        }

        public void Toast(string text)
        {
            _toast.SetActive(true);
            _toastText.text = text;
            _toastText.color = Color.white;
            _toastTimer = 0f;
        }

        public void RefreshMute()
        {
            string s = _gm != null && _gm.IsMuted() ? "SOUND: OFF" : "SOUND: ON";
            for (int i = 0; i < _muteLabels.Count; i++)
                if (_muteLabels[i] != null) _muteLabels[i].text = s;
        }

        public void RefreshDifficulty()
        {
            int d = _gm != null ? (int)_gm.Diff : 1;
            for (int i = 0; i < _diffButtons.Count; i++)
                _diffButtons[i].SetSelected(i % 3 == d);
        }

        void RefreshBest()
        {
            if (_best != null)
                _best.text = "BEST DUEL " + _gm.BestDuel + "     BEST ENDLESS " + _gm.BestEndless;
        }

        public void Flash(Color color, float strength)
        {
            _flashColor = color;
            _flashColor.a = Mathf.Clamp01(strength);
            _flashTimer = FlashLife;
            _flash.color = _flashColor;
        }

        public void Tick(float dt)
        {
            TickButtons();
            if (_hud.activeSelf) UpdateHud();
            TickFx(dt);
        }

        void TickButtons()
        {
            Vector2 p = InputProxy.Pointer;
            bool clicked = InputProxy.ClickPressed && Time.unscaledTime >= _clickGuardUntil;
            for (int i = 0; i < _buttons.Count; i++)
            {
                var b = _buttons[i];
                if (b == null || !b.isActiveAndEnabled) continue;
                var rt = (RectTransform)b.transform;
                bool over = RectTransformUtility.RectangleContainsScreenPoint(rt, p, _gm.Cam);
                b.SetHover(over);
                if (over && clicked)
                {
                    b.Press();
                    break;
                }
            }
        }

        void UpdateHud()
        {
            if (_gm.ScorePlayer != _lastScore)
            {
                _lastScore = _gm.ScorePlayer;
                _score.text = _gm.ScorePlayer.ToString();
            }
            if (_gm.ScoreRival != _lastRival)
            {
                _lastRival = _gm.ScoreRival;
                _rival.text = _gm.ScoreRival.ToString();
            }
            if (_gm.Lives != _lastLives)
            {
                _lastLives = _gm.Lives;
                _lives.text = _gm.Mode == MatchMode.Duel
                    ? "FIRST TO " + Cfg.DuelTarget
                    : "LIVES " + _gm.Lives;
            }
            _lastLevel = _gm.Level;

            if (_gm.Mode == MatchMode.Duel)
            {
                if (_gm.Overtime)
                {
                    if (_timer.text != "OVERTIME") _timer.text = "OVERTIME";
                    _timer.color = Pal.Gold;
                }
                else
                {
                    int secs = Mathf.Max(0, Mathf.CeilToInt(_gm.TimeLeft));
                    string t = (secs / 60) + ":" + (secs % 60).ToString("00");
                    if (_timer.text != t) _timer.text = t;
                    _timer.color = secs <= 10 ? Pal.Red : Color.white;
                }
            }
            else
            {
                string t = "LEVEL " + _gm.Level;
                if (_timer.text != t) _timer.text = t;
                _timer.color = Pal.Gold;
            }

            int cc = _gm.Combo.Count;
            if (cc != _lastCombo)
            {
                _lastCombo = cc;
                _comboText.text = cc > 0
                    ? "COMBO " + cc + "   x" + _gm.Combo.Multiplier.ToString("0")
                    : "";
            }
            float comboFrac = Mathf.Clamp01(_gm.Combo.Timer / Cfg.ComboWindow);
            _comboFillRt.anchorMax = new Vector2(comboFrac, 1f);
            bool comboOn = cc > 0;
            if (_comboBarBg.activeSelf != comboOn) _comboBarBg.SetActive(comboOn);

            float df = _gm.Player != null ? _gm.Player.DashReady01 : 1f;
            _dashFillRt.anchorMax = new Vector2(df, 1f);
            string dl;
            if (_gm.Player != null && _gm.Player.Dashing) dl = "DASHING";
            else if (df >= 1f) dl = "DASH  SPACE";
            else dl = "DASH " + Mathf.CeilToInt((1f - df) * Cfg.DashCooldown) + "s";
            if (_dashLabel.text != dl) _dashLabel.text = dl;

            int used = 0;
            var all = PowerTable.All;
            for (int i = 0; i < all.Length && used < _chipText.Length; i++)
            {
                var def = all[i];
                float rem = _gm.Powers.Remaining(def.Kind);
                if (rem <= 0f) continue;
                var bg = _chipBg[used];
                var label = _chipText[used];
                if (!bg.gameObject.activeSelf) bg.gameObject.SetActive(true);
                Color rc = Pal.RarityColor(def.Rarity);
                bg.color = new Color(rc.r, rc.g, rc.b, 0.16f);
                label.color = rc;
                string txt = def.Name.ToUpperInvariant() + " " + rem.ToString("0.0") + "s";
                if (label.text != txt) label.text = txt;
                used++;
            }
            for (int i = used; i < _chipText.Length; i++)
                if (_chipBg[i].gameObject.activeSelf) _chipBg[i].gameObject.SetActive(false);
        }

        void TickFx(float dt)
        {
            if (_banner.activeSelf)
            {
                _bannerTimer += dt;
                float t = _bannerTimer / BannerLife;
                if (t >= 1f)
                {
                    _banner.SetActive(false);
                }
                else
                {
                    float pop = Mathf.LerpUnclamped(0.75f, 1f, MX.OutBack(Mathf.Clamp01(t * 4f)));
                    _bannerRt.localScale = new Vector3(pop, pop, 1f);
                    float a = Mathf.Clamp01((BannerLife - _bannerTimer) / 0.35f);
                    _bannerText.color = new Color(_bannerColor.r, _bannerColor.g, _bannerColor.b, a);
                }
            }

            if (_toast.activeSelf)
            {
                _toastTimer += dt;
                if (_toastTimer >= ToastLife) _toast.SetActive(false);
                else
                {
                    float a = Mathf.Clamp01((ToastLife - _toastTimer) / 0.3f);
                    _toastText.color = new Color(1f, 1f, 1f, a);
                }
            }

            if (_countdown.activeSelf)
            {
                _countdownTimer += dt;
                float t = Mathf.Clamp01(_countdownTimer / CountdownPop);
                float s = 1f + 0.35f * (1f - MX.OutCubic(t));
                _countdownRt.localScale = new Vector3(s, s, 1f);
                float a = Mathf.Clamp01((1f - _countdownTimer) / 0.25f);
                var c = _countdownText.color;
                c.a = a;
                _countdownText.color = c;
                if (_countdownTimer > 1f) _countdown.SetActive(false);
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                float a = _flashColor.a * Mathf.Clamp01(_flashTimer / FlashLife);
                _flash.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, a);
            }
        }

        void HideBannerToast()
        {
            _banner.SetActive(false);
            _toast.SetActive(false);
            _bannerTimer = BannerLife;
            _toastTimer = ToastLife;
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
