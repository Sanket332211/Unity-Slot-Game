using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Jackpot
{
    // All positions use the supplied cabinet's native pixel grid, measured from top left.
    public sealed class SlotView
    {
        private const string Ink = "#100D31", Gold = "#FFD05B", Ice = "#BCB9FC";
        private readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        private readonly Texture2D[] symbols = new Texture2D[4];
        private readonly RawImage[,] tiles = new RawImage[3, 5];
        private readonly Image[] prizes = new Image[4];
        private readonly RectTransform root, lever;
        private readonly Text credits, status, action, sound, cost;
        private readonly Button spin, handle;

        public SlotView(Transform parent, UnityAction play, UnityAction mute)
        {
            var canvas = new GameObject("Arcade", typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(parent, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1120, 660);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            new GameObject("Input", typeof(EventSystem), typeof(StandaloneInputModule));

            root = Rect(canvas.transform, "Playfield", 0, 0, 1120, 660);
            root.anchorMin = root.anchorMax = root.pivot = Vector2.one * 0.5f;
            root.anchoredPosition = Vector2.zero;
            Box(-3000, -3000, 7120, 6660, Ink);
            for (int i = 0; i < 85; i++)
            {
                int size = i % 3 + 1;
                Box(i * 173 % 1120, i * 113 % 660, size, size, "#595392");
            }
            for (int i = 0; i < symbols.Length; i++)
                symbols[i] = Load("slot-symbol" + (i + 1));

            Picture(root, Load("slot-machine1"), -80, 36, 816, 624);
            lever = Picture(root, Load("slot-machine2"), -80, 36, 816, 624).rectTransform;
            handle = ButtonAt(590, 320, 105, 300, "#FFFFFF00", play);
            for (int i = 0; i < 3; i++)
            {
                var window = Rect(root, "Reel " + (i + 1), 149 + 130 * i, 282, 108, 210);
                window.gameObject.AddComponent<RectMask2D>();
                for (int j = 0; j < 5; j++)
                    tiles[i, j] = Picture(window, symbols[0], 6, 0, 96, 96);
            }
            Box(117, 384, 22, 6, Gold);
            Box(527, 384, 22, 6, Gold);
            Box(143, 532, 380, 44, Ink);
            status = Label(143, 532, 380, 44, "", 22, Gold);

            Box(732, 39, 340, 486, "#494275");
            Box(734, 41, 336, 482, "#201B4A");
            Label(758, 60, 130, 36, "CREDITS", 18, Ice, TextAnchor.MiddleLeft);
            credits = Label(886, 52, 160, 52, "", 38, Gold, TextAnchor.MiddleRight);
            Box(758, 118, 288, 2, "#494275");
            Label(758, 130, 288, 36, "THREE OF A KIND", 19, "#FFFFFF");
            int[] order = { 0, 3, 2, 1 };
            for (int i = 0; i < 4; i++)
            {
                int id = order[i], y = 180 + i * 62;
                prizes[id] = Box(750, y, 304, 56, Ink);
                for (int j = 0; j < 3; j++)
                    Picture(root, symbols[id], 763 + j * 48, y + 8, 40, 40);
                Label(918, y, 118, 56, "+" + SlotGame.Award((Symbol)id), 25, Gold, TextAnchor.MiddleRight);
            }
            Label(746, 429, 312, 36, "777 ALSO AWARDS 2 FREE SPINS", 16, Ice);
            cost = Label(744, 470, 178, 36, "", 16, "#FFFFFF");
            ButtonAt(924, 470, 130, 36, "#403774", mute);
            sound = Label(924, 470, 130, 36, "SOUND ON", 15, "#FFFFFF");

            Box(732, 551, 340, 78, "#BC5A28");
            spin = ButtonAt(732, 544, 340, 78, Gold, play);
            action = Label(732, 544, 340, 78, "", 30, Ink);
        }

        public void ShowSound(bool enabled) { sound.text = enabled ? "SOUND ON" : "SOUND OFF"; }

        public void Refresh(SlotGame game, string message)
        {
            credits.text = game.Credits.ToString();
            status.text = message;
            spin.interactable = handle.interactable = !game.Spinning;
            action.text = game.Spinning ? "SPINNING..." : game.Empty ? "PLAY AGAIN" :
                game.FreeSpins > 0 ? "FREE SPIN" : "SPIN";
            cost.text = game.FreeSpins > 0 ? game.FreeSpins + " FREE LEFT" : "1 CREDIT / SPIN";
            for (int i = 0; i < prizes.Length; i++)
                prizes[i].color = Tint(game.LastWin > 0 && (int)game.Stop(0) == i ? "#25675E" : Ink);
        }

        public void Draw(ReelMotion[] reels, float seconds)
        {
            lever.anchoredPosition = new Vector2(-80, -36 - 185 * Mathf.Sin(Mathf.PI * Mathf.Clamp01(seconds / 0.52f)));
            for (int i = 0; i < reels.Length; i++)
            {
                float pos = (float)reels[i].Position;
                int whole = Mathf.FloorToInt(pos);
                // Recycle the five tiles outside each mask as the strip moves down.
                for (int j = -2; j <= 2; j++)
                {
                    RawImage tile = tiles[i, j + 2];
                    tile.texture = symbols[(whole - j + symbols.Length) % symbols.Length];
                    tile.rectTransform.anchoredPosition = new Vector2(6, -57 - (pos - whole + j) * 96);
                }
            }
        }

        private static Color Tint(string hex)
        {
            Color color;
            ColorUtility.TryParseHtmlString(hex, out color);
            return color;
        }

        private static Texture2D Load(string name)
        {
            Texture2D art = Resources.Load<Texture2D>(name);
            art.filterMode = FilterMode.Point;
            return art;
        }

        private static RectTransform Rect(Transform parent, string name, int x, int y, int w, int h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }

        private Image Box(int x, int y, int w, int h, string color)
        {
            var image = Rect(root, "Panel", x, y, w, h).gameObject.AddComponent<Image>();
            image.color = Tint(color);
            image.raycastTarget = false;
            return image;
        }

        private Button ButtonAt(int x, int y, int w, int h, string color, UnityAction callback)
        {
            var image = Box(x, y, w, h, color);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(callback);
            return button;
        }

        private static RawImage Picture(Transform parent, Texture texture, int x, int y, int w, int h)
        {
            var image = Rect(parent, texture.name, x, y, w, h).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        private Text Label(int x, int y, int w, int h, string value, int size, string color,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            var text = Rect(root, "Label", x, y, w, h).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontStyle = FontStyle.Bold;
            text.fontSize = size;
            text.alignment = align;
            text.color = Tint(color);
            text.text = value;
            text.raycastTarget = false;
            return text;
        }
    }
}
