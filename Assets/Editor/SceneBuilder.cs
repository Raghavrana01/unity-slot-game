using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static SlotGame.EditorTools.EditorBuildHelpers;

namespace SlotGame.EditorTools
{
    /// <summary>Lays out the game scene and connects its parts to the controller.</summary>
    internal static class SceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/SlotMachine.unity";

        private static readonly Vector2 ScreenSize = new Vector2(1920f, 1080f);
        private static readonly Vector2 MachineArtSize = new Vector2(816f, 624f);

        // Centres of the three windows in the machine artwork, measured from its middle.
        private static readonly Vector2[] ReelPositions =
        {
            new Vector2(-125f, -39f), new Vector2(5f, -39f), new Vector2(135f, -39f)
        };

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            RectTransform canvas = CreateCanvas();
            Image background = CreateImage("Background", canvas, Vector2.zero, Vector2.zero, LoadSprite("Machine/Background"));
            StretchToParent(background.rectTransform);

            // Everything in the stage moves when the screen shakes. Questions, coins and big words do not.
            RectTransform stage = CreateRect("Stage", canvas, Vector2.zero, Vector2.zero);
            StretchToParent(stage);
            CreateCity(stage);

            RectTransform machine = CreateRect("Machine", stage, Vector2.zero, MachineArtSize);
            machine.localScale = Vector3.one * (ScreenSize.y / MachineArtSize.y);
            ReelView[] reels = CreateReels(machine);
            MarqueeLights lights = CreateMarquee(machine);
            LeverView lever = CreateLever(machine);
            TMP_Text message = CreateMessageBox(machine);

            HudView hud = CreateHud(stage, message);
            PaytableView paytable = CreatePaytable(stage);
            var popup = CreateHidden<ConfirmPopup>(ProjectAssetBuilder.PopupPrefabPath, canvas);
            var doubleOrNothing = CreateHidden<DoubleOrNothingView>(ProjectAssetBuilder.DoublePrefabPath, canvas);
            SoundPlayer sounds = CreateSounds();
            CasinoEffects effects = CreateEffects(canvas, stage, lights, sounds);

            var controller = new GameObject("GameController").AddComponent<GameController>();
            SetField(controller, "_config", Load<SlotMachineConfig>(ProjectAssetBuilder.ConfigPath));
            SetField(controller, "_reels", reels);
            SetField(controller, "_lever", lever);
            SetField(controller, "_hud", hud);
            SetField(controller, "_paytable", paytable);
            SetField(controller, "_popup", popup);
            SetField(controller, "_double", doubleOrNothing);
            SetField(controller, "_effects", effects);
            SetField(controller, "_sounds", sounds);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static void CreateCamera()
        {
            var camera = new GameObject("Main Camera", typeof(AudioListener)).AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
        }

        private static RectTransform CreateCanvas()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            // Expand keeps the whole layout visible on screens that are not 16:9.
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return canvas.GetComponent<RectTransform>();
        }

        // Spotlights behind a row of buildings.
        private static void CreateCity(Transform stage)
        {
            CreateBeam(stage, -700f, -18f, Pink);
            CreateBeam(stage, 700f, 18f, Cyan);
            CreateBeam(stage, -520f, 12f, Violet);
            CreateBeam(stage, 540f, -12f, Gold);

            Image skyline = CreateImage("Skyline", stage, Vector2.zero, Vector2.zero, LoadSprite("Casino/Skyline"));
            RectTransform rect = skyline.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.right;
            rect.pivot = new Vector2(0.5f, 0f);
            // Reaches past the edges, so shaking never shows a gap.
            rect.sizeDelta = new Vector2(120f, 640f);
            rect.anchoredPosition = new Vector2(0f, -60f);
        }

        private static void CreateBeam(Transform stage, float x, float angle, Color color)
        {
            Image beam = CreateImage(
                "Spotlight", stage, new Vector2(x, -560f), new Vector2(300f, 1200f), LoadSprite("Casino/Beam"));
            beam.rectTransform.pivot = new Vector2(0.5f, 0f);
            beam.color = new Color(color.r, color.g, color.b, 0.4f);
            SetField(beam.gameObject.AddComponent<SwayingLight>(), "_centreAngle", angle);
        }

        private static ReelView[] CreateReels(Transform machine)
        {
            CreateImage("ReelBackground", machine, Vector2.zero, MachineArtSize, LoadSprite("Machine/ReelBackground"));

            var prefab = Load<GameObject>(ProjectAssetBuilder.ReelPrefabPath);
            ReelView[] reels = ReelPositions.Select((position, i) =>
            {
                var reel = (GameObject)PrefabUtility.InstantiatePrefab(prefab, machine);
                reel.name = $"Reel{i + 1}";
                reel.GetComponent<RectTransform>().anchoredPosition = position;
                return reel.GetComponent<ReelView>();
            }).ToArray();

            // Drawn after the reels, so its frame covers their edges.
            CreateImage("Frame", machine, Vector2.zero, MachineArtSize, LoadSprite("Machine/Frame"));
            return reels;
        }

        // The bulbs follow the yellow arch over the word JACKPOT in the artwork.
        private static MarqueeLights CreateMarquee(Transform machine)
        {
            const int BulbCount = 21;
            var centre = new Vector2(4f, 142f);
            var radius = new Vector2(262f, 157f);

            RectTransform root = CreateRect("Marquee", machine, Vector2.zero, MachineArtSize);
            Image[] bulbs = Enumerable.Range(0, BulbCount).Select(i =>
            {
                float angle = Mathf.PI * i / (BulbCount - 1);
                var position = centre + new Vector2(radius.x * Mathf.Cos(angle), radius.y * Mathf.Sin(angle));
                return CreateImage($"Bulb{i + 1}", root, position, Vector2.one * 28f, LoadSprite("Casino/Bulb"));
            }).ToArray();

            var lights = root.gameObject.AddComponent<MarqueeLights>();
            SetField(lights, "_bulbs", bulbs);
            SetField(lights, "_colors", new[] { Pink, Cyan, Gold });
            return lights;
        }

        private static LeverView CreateLever(Transform machine)
        {
            Image image = CreateImage("Lever", machine, Vector2.zero, MachineArtSize, LoadSprite("Machine/LeverUp"));
            var animator = image.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController =
                Load<RuntimeAnimatorController>(ProjectAssetBuilder.LeverControllerPath);

            // The lever picture is as large as the machine, so an invisible area marks where to click.
            Image clickArea = CreateImage("ClickArea", image.transform, new Vector2(311f, -119f), new Vector2(100f, 280f), null);
            clickArea.color = Color.clear;
            clickArea.raycastTarget = true;
            var button = clickArea.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            DisableKeyboardSelection(button);

            var lever = image.gameObject.AddComponent<LeverView>();
            SetField(lever, "_button", button);
            SetField(lever, "_animator", animator);
            return lever;
        }

        private static TMP_Text CreateMessageBox(Transform machine)
        {
            var size = new Vector2(330f, 62f);
            Image box = CreateImage("MessageBox", machine, new Vector2(5f, -210f), size, LoadSprite("Panels/DisplayBox"));
            return CreateText("Message", box.transform, Vector2.zero, size, 26f, Color.white);
        }

        private static HudView CreateHud(Transform stage, TMP_Text message)
        {
            const float LeftX = -735f;
            const float RightX = 782f;
            const float ArrowOffset = 142f;
            var arrowSize = Vector2.one * 84f;

            RectTransform root = CreateRect("Hud", stage, Vector2.zero, ScreenSize);
            Image sign = CreateImage(
                "Sign", root, new Vector2(LeftX, 470f), new Vector2(400f, 110f), LoadSprite("Casino/NeonFrame"));
            sign.color = Pink;
            CreateText("Words", sign.transform, Vector2.zero, new Vector2(360f, 80f), 42f,
                new Color(1f, 0.7f, 0.87f), "NIGHT CASINO");

            TMP_Text balance = CreateNumberBox(root, "CHIPS", new Vector2(LeftX, 285f));
            TMP_Text bet = CreateNumberBox(root, "BET", new Vector2(LeftX, 95f));
            TMP_Text win = CreateNumberBox(root, "WIN", new Vector2(LeftX, -235f));

            // Keeps the small text readable in front of the lit windows.
            Image shade = CreateImage("Shade", root, new Vector2(LeftX, -372f), new Vector2(390f, 140f), null);
            shade.color = new Color(0.04f, 0.02f, 0.12f, 0.8f);
            TMP_Text net = CreateText("Net", shade.transform, new Vector2(0f, 40f), new Vector2(380f, 50f), 36f, Color.white);
            CreateText("Help", shade.transform, new Vector2(0f, -26f), new Vector2(386f, 80f), 22f, Color.white,
                "Click the lever or press Space.\nHold Space to keep spinning.");
            TMP_Text streak = CreateText(
                "Streak", root, new Vector2(RightX, -190f), new Vector2(350f, 60f), 30f, Cyan);

            Transform betBox = bet.transform.parent;
            var hud = root.gameObject.AddComponent<HudView>();
            SetField(hud, "_balanceText", balance);
            SetField(hud, "_betText", bet);
            SetField(hud, "_winText", win);
            SetField(hud, "_netText", net);
            SetField(hud, "_streakText", streak);
            SetField(hud, "_messageText", message);
            SetField(hud, "_gainColor", new Color(0.43f, 1f, 0.59f));
            SetField(hud, "_lowerBetButton",
                CreateButton("LowerBet", betBox, new Vector2(-ArrowOffset, 0f), arrowSize, "Previous", true));
            SetField(hud, "_raiseBetButton",
                CreateButton("RaiseBet", betBox, new Vector2(ArrowOffset, 0f), arrowSize, "Next", true));
            SetField(hud, "_newGameButton",
                CreateButton("NewGame", root, new Vector2(890f, 470f), Vector2.one * 90f, "Close", true));
            SetField(hud, "_allInButton", CreateNeonButton(
                "AllIn", root, new Vector2(LeftX, -55f), new Vector2(410f, 120f), Pink, "ALL IN", 54f, out _));
            SetField(hud, "_soundButton", CreateNeonButton(
                "Sound", root, new Vector2(LeftX, -492f), new Vector2(250f, 76f), Cyan, "SOUND: ON", 26f,
                out TMP_Text soundText));
            SetField(hud, "_soundText", soundText);
            return hud;
        }

        private static TMP_Text CreateNumberBox(Transform parent, string label, Vector2 position)
        {
            var size = new Vector2(390f, 120f);
            Image box = CreateImage(label, parent, position, size, LoadSprite("Panels/DisplayBox"));
            CreateText("Label", box.transform, new Vector2(0f, 82f), new Vector2(390f, 46f), 34f, Gold, label);

            // Shrinks long numbers, and leaves room for the arrows beside the bet.
            var textSize = new Vector2(label == "BET" ? 200f : 340f, 100f);
            TMP_Text value = CreateText("Value", box.transform, Vector2.zero, textSize, 60f, Color.white);
            value.enableAutoSizing = true;
            value.fontSizeMin = 20f;
            value.fontSizeMax = 60f;
            return value;
        }

        private static PaytableView CreatePaytable(Transform canvas)
        {
            RectTransform root = CreateRect("Paytable", canvas, new Vector2(782f, 60f), new Vector2(330f, 420f));
            CreateText("Title", root, new Vector2(0f, 180f), new Vector2(330f, 50f), 36f, Gold, "WIN = BET x");

            RectTransform rows = CreateRect("Rows", root, new Vector2(0f, -30f), new Vector2(330f, 330f));
            var layout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlHeight = false;
            layout.childControlWidth = false;
            layout.spacing = 6f;

            var paytable = root.gameObject.AddComponent<PaytableView>();
            SetField(paytable, "_rowPrefab",
                Load<GameObject>(ProjectAssetBuilder.PaytableRowPrefabPath).GetComponent<PaytableRow>());
            SetField(paytable, "_rowParent", rows);
            return paytable;
        }

        private static T CreateHidden<T>(string prefabPath, Transform canvas) where T : Component
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(prefabPath), canvas);
            instance.SetActive(false);
            return instance.GetComponent<T>();
        }

        private static CasinoEffects CreateEffects(
            Transform canvas, RectTransform stage, MarqueeLights lights, SoundPlayer sounds)
        {
            RectTransform coinRoot = CreateRect("Coins", canvas, Vector2.zero, Vector2.zero);
            StretchToParent(coinRoot);
            var coins = coinRoot.gameObject.AddComponent<CoinShower>();
            SetField(coins, "_coinPrefab", Load<GameObject>(ProjectAssetBuilder.CoinPrefabPath).GetComponent<Image>());

            TMP_Text words = CreateText(
                "Banner", canvas, new Vector2(0f, 330f), new Vector2(1500f, 260f), 170f, Color.white);
            words.fontStyle = FontStyles.Bold | FontStyles.Italic;
            words.fontSharedMaterial = Load<Material>(ProjectAssetBuilder.BannerMaterialPath);
            var banner = words.gameObject.AddComponent<Banner>();
            SetField(banner, "_text", words);
            words.gameObject.SetActive(false);

            var effects = new GameObject("Effects").AddComponent<CasinoEffects>();
            SetField(effects, "_coins", coins);
            SetField(effects, "_shake", stage.gameObject.AddComponent<ScreenShake>());
            SetField(effects, "_lights", lights);
            SetField(effects, "_banner", banner);
            SetField(effects, "_sounds", sounds);
            return effects;
        }

        private static SoundPlayer CreateSounds()
        {
            var root = new GameObject("Sounds");
            var effects = root.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            var reelLoop = root.AddComponent<AudioSource>();
            reelLoop.playOnAwake = false;
            reelLoop.loop = true;
            reelLoop.clip = LoadClip("ReelSpin");

            var sounds = root.AddComponent<SoundPlayer>();
            SetField(sounds, "_effects", effects);
            SetField(sounds, "_reelLoop", reelLoop);
            SetField(sounds, "_buttonClick", LoadClip("ButtonClick"));
            SetField(sounds, "_leverPull", LoadClip("LeverPull"));
            SetField(sounds, "_reelStop", LoadClip("ReelStop"));
            SetField(sounds, "_win", LoadClip("Win"));
            SetField(sounds, "_freeSpins", LoadClip("FreeSpins"));
            SetField(sounds, "_jackpot", LoadClip("Jackpot"));
            SetField(sounds, "_suspense", LoadClip("Suspense"));
            SetField(sounds, "_nearMiss", LoadClip("NearMiss"));
            SetField(sounds, "_coins", LoadClip("Coins"));
            SetField(sounds, "_cheer", LoadClip("Cheer"));
            SetField(sounds, "_allIn", LoadClip("AllIn"));
            SetField(sounds, "_coinFlip", LoadClip("CoinFlip"));
            SetField(sounds, "_bust", LoadClip("Bust"));
            return sounds;
        }

        private static AudioClip LoadClip(string name)
        {
            return Load<AudioClip>($"Assets/Sounds/{name}.wav");
        }
    }
}
