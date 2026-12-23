using System.Collections.Generic;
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

        // Centres of the three windows in the machine picture, measured from its middle.
        private static readonly Vector2[] ReelPositions =
        {
            new Vector2(-340f, 64f), new Vector2(0f, 64f), new Vector2(340f, 64f)
        };

        // The same three windows in the supplied machine picture.
        private static readonly Vector2[] OriginalReelPositions =
        {
            new Vector2(-218f, -66f), new Vector2(7f, -66f), new Vector2(232f, -66f)
        };

        private static readonly Vector2 OriginalMachineSize = new Vector2(816f, 624f) * (1080f / 624f);

        // Parts that belong to one art style, and shared parts that move between the two.
        private static readonly List<GameObject> CasinoOnly = new List<GameObject>();
        private static readonly List<GameObject> OriginalOnly = new List<GameObject>();
        private static readonly List<StyledPlace> Places = new List<StyledPlace>();

        private static readonly Color LabelColor = new Color(0.85f, 0.66f, 0.87f);
        private static readonly Color SoftWhite = new Color(1f, 0.87f, 0.95f);
        private static readonly Color ChipGold = new Color(1f, 0.87f, 0.55f);
        private static readonly Color GainGreen = new Color(0.5f, 1f, 0.7f);

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CasinoOnly.Clear();
            OriginalOnly.Clear();
            Places.Clear();

            CreateCamera();
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            RectTransform canvas = CreateCanvas();
            CreateRoom(canvas);

            // Everything in the stage moves when the screen shakes. Questions, coins and big words do not.
            RectTransform stage = CreateRect("Stage", canvas, Vector2.zero, Vector2.zero);
            StretchToParent(stage);
            FadingLight rays = CreateFadingLight(
                "Rays", stage, new Vector2(0f, 64f), Vector2.one * 2300f, "Casino/Rays", turnSpeed: 14f, brightness: 0.75f, beat: 0.2f);

            RectTransform machine = CreateRect("Machine", stage, Vector2.zero, ScreenSize);
            ReelView[] reels = CreateReels(machine);
            CasinoOnly.Add(
                CreateImage("Cabinet", machine, Vector2.zero, ScreenSize, LoadSprite("Casino/Machine")).gameObject);
            OriginalOnly.Add(CreateImage(
                "OriginalCabinet", machine, Vector2.zero, OriginalMachineSize, LoadSprite("Machine/Frame")).gameObject);
            FadingLight reelGlow = CreateFadingLight(
                "ReelGlow", machine, Vector2.zero, ScreenSize, "Casino/ReelGlow", turnSpeed: 0f, brightness: 1f, beat: 0.5f);
            AddPlace(reelGlow, Vector2.zero, new Vector2(7f, -125f), new Vector2(0.66f, 0.93f));
            MarqueeLights lights = CreateLights(machine);
            CasinoOnly.Add(lights.gameObject);
            LeverView lever = CreateLever(machine);
            CasinoOnly.Add(lever.gameObject);
            LeverView originalLever = CreateOriginalLever(machine);

            HudView hud = CreateHud(machine);
            PaytableView paytable = CreatePaytable(machine);
            FadingLight edge = CreateFadingLight(
                "EdgeLight", canvas, Vector2.zero, Vector2.zero, "Casino/Vignette", turnSpeed: 0f, brightness: 0.55f, beat: 0.35f);
            StretchToParent((RectTransform)edge.transform);

            var popup = CreateHidden<ConfirmPopup>(ProjectAssetBuilder.PopupPrefabPath, canvas);
            var doubleOrNothing = CreateHidden<DoubleOrNothingView>(ProjectAssetBuilder.DoublePrefabPath, canvas);
            var ace = CreateHidden<AceChallengeView>(ProjectAssetBuilder.AcePrefabPath, canvas);
            var wheel = CreateHidden<WheelView>(ProjectAssetBuilder.WheelPrefabPath, canvas);
            var settings = CreateHidden<SettingsView>(ProjectAssetBuilder.SettingsPrefabPath, canvas);
            var records = CreateHidden<RecordsView>(ProjectAssetBuilder.RecordsPrefabPath, canvas);
            SoundPlayer sounds = CreateSounds();
            CasinoEffects effects = CreateEffects(canvas, stage, lights, sounds);
            SetField(effects, "_rays", rays);
            SetField(effects, "_edge", edge);
            SetField(effects, "_reelGlow", reelGlow);

            var controller = new GameObject("GameController").AddComponent<GameController>();
            SetField(controller, "_config", Load<SlotMachineConfig>(ProjectAssetBuilder.ConfigPath));
            SetField(controller, "_reels", reels);
            SetField(controller, "_levers", new[] { lever, originalLever });
            SetField(controller, "_hud", hud);
            SetField(controller, "_paytable", paytable);
            SetField(controller, "_popup", popup);
            SetField(controller, "_settings", settings);
            SetField(controller, "_recordsView", records);
            SetField(controller, "_oddsTest", records.GetComponent<OddsTestView>());
            SetField(controller, "_art", CreateArtSwitcher());
            SetField(controller, "_double", doubleOrNothing);
            SetField(controller, "_ace", ace);
            SetField(controller, "_wheel", wheel);
            SetField(controller, "_effects", effects);
            SetField(controller, "_sounds", sounds);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static ArtSwitcher CreateArtSwitcher()
        {
            var switcher = new GameObject("ArtSwitcher").AddComponent<ArtSwitcher>();
            SetField(switcher, "_casinoOnly", CasinoOnly.ToArray());
            SetField(switcher, "_originalOnly", OriginalOnly.ToArray());
            SetField(switcher, "_places", Places.ToArray());
            OriginalOnly.ForEach(part => part.SetActive(false));
            return switcher;
        }

        private static void AddPlace(Component part, Vector2 casino, Vector2 original, Vector2 originalScale)
        {
            var place = part.gameObject.AddComponent<StyledPlace>();
            SetField(place, "_casinoPosition", casino);
            SetField(place, "_originalPosition", original);
            SetField(place, "_originalScale", originalScale);
            Places.Add(place);
        }

        /// <summary>
        /// A group of controls that moves with the art style. The 3D machine has a display behind it;
        /// for the original art it gets a supplied panel of the given size.
        /// </summary>
        private static RectTransform CreateGroup(
            string name, Transform parent, Vector2 casino, Vector2 original, float originalScale = 1f,
            string panel = null, Vector2 panelSize = default)
        {
            RectTransform group = CreateRect(name, parent, casino, Vector2.zero);
            AddPlace(group, casino, original, Vector2.one * originalScale);
            if (panel != null)
            {
                OriginalOnly.Add(
                    CreateImage("OriginalPanel", group, Vector2.zero, panelSize, LoadSprite($"Panels/{panel}")).gameObject);
            }

            return group;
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

        // The casino behind the machine, a little larger than the screen so that moving it never shows an edge.
        private static void CreateRoom(Transform canvas)
        {
            RectTransform room = CreateRect("Room", canvas, Vector2.zero, Vector2.zero);
            StretchToParent(room);
            room.localScale = Vector3.one * 1.06f;
            room.gameObject.AddComponent<BackgroundDrift>();

            Image picture = CreateImage("Picture", room, Vector2.zero, ScreenSize, LoadSprite("Casino/Background"));
            var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = ScreenSize.x / ScreenSize.y;

            CasinoOnly.Add(picture.gameObject);

            Image original = CreateImage("OriginalPicture", room, Vector2.zero, Vector2.zero, LoadSprite("Machine/Background"));
            StretchToParent(original.rectTransform);
            OriginalOnly.Add(original.gameObject);

            RectTransform lights = CreateRect("FloatingLights", room, Vector2.zero, Vector2.zero);
            StretchToParent(lights);
            CasinoOnly.Add(lights.gameObject);
            var floating = lights.gameObject.AddComponent<FloatingLights>();
            SetField(floating, "_prefab",
                Load<GameObject>(ProjectAssetBuilder.FloatingLightPrefabPath).GetComponent<Image>());
            SetField(floating, "_colors", new[] { Gold, Pink, Gold, Violet, Cyan });
        }

        private static FadingLight CreateFadingLight(
            string name, Transform parent, Vector2 position, Vector2 size, string spriteName,
            float turnSpeed, float brightness, float beat)
        {
            Image image = CreateLight(name, parent, position, size, spriteName, Color.clear);
            var light = image.gameObject.AddComponent<FadingLight>();
            SetField(light, "_image", image);
            SetField(light, "_turnSpeed", turnSpeed);
            SetField(light, "_brightness", brightness);
            SetField(light, "_beat", beat);
            image.gameObject.SetActive(false);
            return light;
        }

        private static ReelView[] CreateReels(Transform machine)
        {
            OriginalOnly.Add(CreateImage(
                "OriginalReels", machine, Vector2.zero, OriginalMachineSize, LoadSprite("Machine/ReelBackground")).gameObject);

            var prefab = Load<GameObject>(ProjectAssetBuilder.ReelPrefabPath);
            return ReelPositions.Select((position, i) =>
            {
                var reel = (GameObject)PrefabUtility.InstantiatePrefab(prefab, machine);
                reel.name = $"Reel{i + 1}";
                reel.GetComponent<RectTransform>().anchoredPosition = position;
                var view = reel.GetComponent<ReelView>();
                AddPlace(view, position, OriginalReelPositions[i], Vector2.one);
                return view;
            }).ToArray();
        }

        private static MarqueeLights CreateLights(Transform machine)
        {
            // The bulbs in the machine picture stand on this arch.
            const int BulbCount = 25;
            var centre = new Vector2(0f, 306f);
            var radius = new Vector2(498f, 197f);

            RectTransform root = CreateRect("Lights", machine, Vector2.zero, ScreenSize);
            Image neon = CreateLight("Neon", root, Vector2.zero, ScreenSize, "Casino/NeonGlow", Color.white);
            Image[] bulbs = Enumerable.Range(0, BulbCount).Select(i =>
            {
                float angle = Mathf.PI * i / (BulbCount - 1);
                var position = centre + new Vector2(radius.x * Mathf.Cos(angle), radius.y * Mathf.Sin(angle));
                return CreateLight(
                    $"Bulb{i + 1}", root, position, Vector2.one * 118f, "Casino/Glow", new Color(1f, 0.72f, 0.35f));
            }).ToArray();

            var lights = root.gameObject.AddComponent<MarqueeLights>();
            SetField(lights, "_bulbs", bulbs);
            SetField(lights, "_neon", neon);
            return lights;
        }

        private static LeverView CreateLever(Transform machine)
        {
            Image image = CreateImage(
                "Lever", machine, new Vector2(660f, -65f), new Vector2(220f, 670f), LoadSprite("Casino/Lever0"));
            image.raycastTarget = true;
            var animator = image.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController =
                Load<RuntimeAnimatorController>(ProjectAssetBuilder.LeverControllerPath);

            var button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            DisableKeyboardSelection(button);

            var lever = image.gameObject.AddComponent<LeverView>();
            SetField(lever, "_button", button);
            SetField(lever, "_animator", animator);
            return lever;
        }

        // The supplied lever picture is as large as the machine, so an invisible area marks where to click.
        private static LeverView CreateOriginalLever(Transform machine)
        {
            Image image = CreateImage(
                "OriginalLever", machine, Vector2.zero, OriginalMachineSize, LoadSprite("Machine/LeverUp"));
            OriginalOnly.Add(image.gameObject);
            var animator = image.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController =
                Load<RuntimeAnimatorController>(ProjectAssetBuilder.OriginalLeverControllerPath);

            Image clickArea = CreateImage(
                "ClickArea", image.transform, new Vector2(538f, -206f), new Vector2(173f, 485f), null);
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

        private static HudView CreateHud(Transform machine)
        {
            const float SideX = -772f;
            const float NumbersY = -324f;
            const float SideBoxY = -395f;
            var buttonSize = new Vector2(480f, 128f);
            var arrowSize = Vector2.one * 72f;

            // With the original art the numbers stand in a column on the right.
            const float OriginalX = 785f;
            const float OriginalButtonScale = 0.74f;
            const string Box = "DisplayBox";
            var boxSize = new Vector2(330f, 134f);

            RectTransform root = CreateRect("Hud", machine, Vector2.zero, ScreenSize);
            RectTransform messageGroup = CreateGroup(
                "MessageGroup", root, new Vector2(0f, -224f), new Vector2(7f, -346f), 1f, Box, new Vector2(660f, 96f));
            RectTransform chipsGroup = CreateGroup(
                "ChipsGroup", root, new Vector2(-345f, NumbersY), new Vector2(OriginalX, 345f), 1f, Box, boxSize);
            RectTransform betGroup = CreateGroup(
                "BetGroup", root, new Vector2(0f, NumbersY), new Vector2(OriginalX, 195f), 1f, Box, boxSize);
            RectTransform winGroup = CreateGroup(
                "WinGroup", root, new Vector2(345f, NumbersY), new Vector2(OriginalX, 45f), 1f, Box, boxSize);
            RectTransform netGroup = CreateGroup(
                "NetGroup", root, new Vector2(SideX, SideBoxY), new Vector2(OriginalX, -105f), 1f, Box, boxSize);
            RectTransform streakGroup = CreateGroup(
                "StreakGroup", root, new Vector2(805f, SideBoxY), new Vector2(OriginalX, -430f));
            RectTransform allInGroup = CreateGroup(
                "AllInGroup", root, new Vector2(-260f, -442f), new Vector2(-172f, -487f), OriginalButtonScale);
            RectTransform spinGroup = CreateGroup(
                "SpinGroup", root, new Vector2(260f, -442f), new Vector2(186f, -487f), OriginalButtonScale);

            TMP_Text message = CreateText(
                "Message", messageGroup, Vector2.zero, new Vector2(720f, 50f), 33f, SoftWhite).AddGlow("Pink");
            TMP_Text balance = CreateNumber(chipsGroup, "CHIPS", 270f, ChipGold, "Gold");
            TMP_Text bet = CreateNumber(betGroup, "BET", 170f, Color.white, "Pink");
            TMP_Text win = CreateNumber(winGroup, "WIN", 270f, GainGreen, "Green");
            TMP_Text net = CreateNumber(netGroup, "NET", 270f, Color.white, "Cyan");

            var streakSize = new Vector2(240f, 110f);
            TMP_Text streak = CreateText("Streak", streakGroup, Vector2.zero, streakSize, 40f, new Color(0.6f, 0.92f, 1f))
                .AddGlow("Cyan");
            TMP_Text wheel = CreateText("Wheel", streakGroup, Vector2.zero, streakSize, 34f, ChipGold).AddGlow("Gold");

            var hud = root.gameObject.AddComponent<HudView>();
            SetField(hud, "_balanceText", balance);
            SetField(hud, "_betText", bet);
            SetField(hud, "_winText", win);
            SetField(hud, "_netText", net);
            SetField(hud, "_streakText", streak);
            SetField(hud, "_wheelText", wheel);
            SetField(hud, "_messageText", message);
            SetField(hud, "_gainColor", GainGreen);
            SetField(hud, "_lowerBetButton",
                CreateButton("LowerBet", betGroup, new Vector2(-125f, 0f), arrowSize, "Previous", true));
            SetField(hud, "_raiseBetButton",
                CreateButton("RaiseBet", betGroup, new Vector2(125f, 0f), arrowSize, "Next", true));
            SetField(hud, "_newGameButton",
                CreateButton("NewGame", root, new Vector2(902f, 482f), Vector2.one * 76f, "Close", true));
            SetField(hud, "_allInButton",
                CreatePictureButton("AllIn", allInGroup, Vector2.zero, buttonSize, "Casino/ButtonAllIn"));
            SetField(hud, "_spinButton",
                CreatePictureButton("Spin", spinGroup, Vector2.zero, buttonSize, "Casino/ButtonSpin"));
            Transform settingsPlate = CreateImage(
                "SettingsPlate", root, new Vector2(546f, 482f), new Vector2(68f, 64f), LoadSprite("Casino/Plate")).transform;
            SetField(hud, "_settingsButton",
                CreatePictureButton("Settings", settingsPlate, Vector2.zero, Vector2.one * 52f, "Casino/Gear"));
            RectTransform recordsGroup = CreateGroup(
                "RecordsGroup", root, new Vector2(722f, 408f), new Vector2(-760f, 430f));
            SetField(hud, "_recordsButton", CreateTextButton(
                "Records", recordsGroup, Vector2.zero, new Vector2(256f, 58f), "RECORDS & ODDS", 26f));
            CreateVolumeControl(root, hud);
            return hud;
        }

        private static void CreateVolumeControl(Transform parent, HudView hud)
        {
            var trackSize = new Vector2(150f, 12f);
            Transform plate = CreateImage(
                "Volume", parent, new Vector2(722f, 482f), new Vector2(256f, 64f), LoadSprite("Casino/Plate")).transform;
            SetField(hud, "_soundButton",
                CreatePictureButton("Sound", plate, new Vector2(-92f, 0f), Vector2.one * 48f, "Casino/SoundOn"));
            SetField(hud, "_soundOnSprite", LoadSprite("Casino/SoundOn"));
            SetField(hud, "_soundOffSprite", LoadSprite("Casino/SoundOff"));

            // The clear picture makes the whole height easy to click, not only the thin track.
            Image area = CreateImage("Slider", plate, new Vector2(28f, 0f), new Vector2(trackSize.x, 48f), null);
            area.color = Color.clear;
            area.raycastTarget = true;
            Image track = CreateImage("Track", area.transform, Vector2.zero, trackSize, LoadSprite("Casino/Bar"));
            track.color = new Color(0.35f, 0.2f, 0.42f);
            Image fill = CreateImage("Fill", track.transform, Vector2.zero, Vector2.zero, LoadSprite("Casino/Bar"));
            fill.color = Gold;
            Image knob = CreateImage("Knob", area.transform, Vector2.zero, new Vector2(32f, -16f), LoadSprite("Casino/Knob"));

            var slider = area.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = knob.rectTransform;
            slider.targetGraphic = knob;
            slider.value = 0.7f;
            DisableKeyboardSelection(slider);
            SetField(hud, "_volumeSlider", slider);
        }

        /// <summary>A small label with a large number under it.</summary>
        private static TMP_Text CreateNumber(Transform parent, string label, float width, Color color, string glow)
        {
            const float NumberSize = 58f;
            CreateText($"{label}Label", parent, new Vector2(0f, 31f), new Vector2(width, 28f), 21f, LabelColor, label);

            // Shrinks long numbers to fit.
            TMP_Text value = CreateText(
                label, parent, new Vector2(0f, -10f), new Vector2(width, 64f), NumberSize, color).AddGlow(glow);
            value.enableAutoSizing = true;
            value.fontSizeMin = 20f;
            value.fontSizeMax = NumberSize;
            return value;
        }

        private static PaytableView CreatePaytable(Transform machine)
        {
            RectTransform root = CreateGroup(
                "Paytable", machine, new Vector2(-772f, 35f), new Vector2(-760f, 20f), 1f, "Popup", new Vector2(345f, 670f));
            CreateText("Title", root, new Vector2(0f, 274f), new Vector2(290f, 40f), 30f, SoftWhite, "MATCH 3 TO WIN")
                .AddGlow("Pink");

            RectTransform rows = CreateRect("Rows", root, new Vector2(0f, -24f), new Vector2(290f, 540f));
            var layout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = false;
            layout.childControlWidth = false;
            layout.childForceExpandHeight = false;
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
            SetField(coins, "_turningCoin", ProjectAssetBuilder.LoadCoinFrames());

            TMP_Text words = CreateText(
                "Banner", canvas, new Vector2(0f, 64f), new Vector2(1560f, 320f), 230f, Color.white);
            words.font = DisplayFont;
            words.enableVertexGradient = true;
            words.enableAutoSizing = true;
            words.textWrappingMode = TextWrappingModes.NoWrap;
            words.fontSizeMax = 230f;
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
            var repeated = root.AddComponent<AudioSource>();
            repeated.playOnAwake = false;
            var reelLoop = root.AddComponent<AudioSource>();
            reelLoop.playOnAwake = false;
            reelLoop.loop = true;
            reelLoop.clip = LoadClip("ReelSpin");

            var sounds = root.AddComponent<SoundPlayer>();
            SetField(sounds, "_effects", effects);
            SetField(sounds, "_repeated", repeated);
            SetField(sounds, "_reelLoop", reelLoop);
            SetField(sounds, "_buttonClick", LoadClip("ButtonClick"));
            SetField(sounds, "_leverPull", LoadClip("LeverPull"));
            SetField(sounds, "_reelStops", new[] { LoadClip("ReelStop1"), LoadClip("ReelStop2"), LoadClip("ReelStop3") });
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
            SetField(sounds, "_cardSlide", LoadClip("CardSlide"));
            SetField(sounds, "_cardFlip", LoadClip("CardFlip"));
            SetField(sounds, "_wheelTick", LoadClip("WheelTick"));
            SetField(sounds, "_wheelPrize", LoadClip("WheelPrize"));
            return sounds;
        }

        private static AudioClip LoadClip(string name)
        {
            return Load<AudioClip>($"Assets/Sounds/{name}.wav");
        }
    }
}
