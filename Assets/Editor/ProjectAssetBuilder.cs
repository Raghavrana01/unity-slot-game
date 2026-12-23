using System.IO;
using System.Linq;
using SlotGame.Core;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using static SlotGame.EditorTools.EditorBuildHelpers;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Creates the game's settings, animations and prefabs. Running it again resets them to the
    /// values below, so tweak the assets in the Inspector only after the last run.
    /// </summary>
    public static class ProjectAssetBuilder
    {
        public const string ConfigPath = "Assets/Settings/SlotMachineConfig.asset";
        public const string ReelPrefabPath = "Assets/Prefabs/Reel.prefab";
        public const string PaytableRowPrefabPath = "Assets/Prefabs/PaytableRow.prefab";
        public const string PopupPrefabPath = "Assets/Prefabs/ConfirmPopup.prefab";
        public const string DoublePrefabPath = "Assets/Prefabs/DoubleOrNothing.prefab";
        public const string CoinPrefabPath = "Assets/Prefabs/Coin.prefab";
        public const string AcePrefabPath = "Assets/Prefabs/AceChallenge.prefab";
        public const string WheelPrefabPath = "Assets/Prefabs/LuckyWheel.prefab";
        public const string SettingsPrefabPath = "Assets/Prefabs/Settings.prefab";
        public const string RecordsPrefabPath = "Assets/Prefabs/Records.prefab";
        public const string FloatingLightPrefabPath = "Assets/Prefabs/FloatingLight.prefab";
        public const string TextFontPath = "Assets/UI/Fonts/Text.asset";
        public const string DisplayFontPath = "Assets/UI/Fonts/Display.asset";
        public const string BannerMaterialPath = "Assets/UI/Materials/BannerText.mat";
        public const string LightMaterialPath = "Assets/UI/Materials/Light.mat";
        public const string LeverControllerPath = "Assets/Animations/Lever.controller";
        public const string OriginalLeverControllerPath = "Assets/Animations/OriginalLever.controller";

        public static string GlowMaterialPath(string name) => $"Assets/UI/Materials/TextGlow{name}.mat";

        // All sizes are in pixels of a 1920 x 1080 screen, the size the machine was rendered at.
        public static readonly Vector2 ReelWindowSize = new Vector2(292f, 392f);

        private const string SymbolPrefabPath = "Assets/Prefabs/Symbol.prefab";
        private const string SymbolControllerPath = "Assets/Animations/Symbol.controller";
        private const float SymbolSize = 280f;
        private const int LeverFrames = 7;
        private const int CoinFrames = 12;
        private const int MaxDoubles = 5;

        [MenuItem("Slot Game/Rebuild Assets and Scene")]
        public static void BuildAll()
        {
            CreateFolders();
            ConfigureProject();
            ConfigureSprites();
            ConfigureSounds();
            CreateFonts();
            CreateMaterials();
            CreateConfig();
            CreateLeverAnimation();
            CreateSymbolAnimation();
            CreateSymbolPrefab();
            CreateReelPrefab();
            CreatePaytableRowPrefab();
            CreatePopupPrefab();
            CreateDoublePrefab();
            CreateAcePrefab();
            CreateWheelPrefab();
            CreateSettingsPrefab();
            CreateRecordsPrefab();
            CreateCoinPrefab();
            CreateFloatingLightPrefab();
            AssetDatabase.SaveAssets();
            SceneBuilder.Build();
        }

        // Git does not keep empty folders, so a fresh clone may not have these.
        private static void CreateFolders()
        {
            foreach (string folder in new[] { "Animations", "Prefabs", "Scenes", "UI/Materials" })
            {
                Directory.CreateDirectory($"Assets/{folder}");
            }

            AssetDatabase.Refresh();
        }

        private static void ConfigureProject()
        {
            PlayerSettings.companyName = "Raghav Rana";
            PlayerSettings.productName = "Jackpot";
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            // The game reads the Space key through UnityEngine.Input. 0 selects that input system,
            // and this setting has no public API.
            Object settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
            SetField(settings, "activeInputHandler", 0);
        }

        private static void ConfigureSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/UI/Sprites" }))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                if (importer.assetPath.EndsWith("Casino/Plate.png"))
                {
                    // Keeps the rounded corners the same at any size.
                    importer.spriteBorder = Vector4.one * 22f;
                }
                else if (importer.assetPath.EndsWith("Casino/Bar.png"))
                {
                    importer.spriteBorder = Vector4.one * 7.5f;
                }
                else if (importer.assetPath.EndsWith("Panels/Popup.png"))
                {
                    importer.spriteBorder = Vector4.one * 60f;
                    importer.spritePixelsPerUnit = 157f;
                }

                importer.SaveAndReimport();
            }
        }

        // Loads every sound with the game, so the first lever pull is not late.
        private static void ConfigureSounds()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Sounds" }))
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.preloadAudioData = true;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }

        private static void CreateFonts()
        {
            CreateFont("TitilliumWeb-Bold", TextFontPath);
            CreateFont("LilitaOne-Regular", DisplayFontPath);
        }

        // Draws the letters into a texture once, so the web build does not need the font file.
        private static void CreateFont(string fileName, string path)
        {
            const int LetterSize = 110;
            const int Padding = 14;
            const int TextureSize = 2048;

            var file = Load<Font>($"Assets/UI/Fonts/{fileName}.ttf");
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(
                file, LetterSize, Padding, GlyphRenderMode.SDFAA, TextureSize, TextureSize);
            string letters = new string(Enumerable.Range(32, 95).Select(code => (char)code).ToArray()) + "\u2026";
            if (!font.TryAddCharacters(letters, out string missing))
            {
                Debug.LogWarning($"{fileName} has no picture for: {missing}");
            }

            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.name = Path.GetFileNameWithoutExtension(path);
            font.material.name = font.name + " Material";
            font.atlasTexture.name = font.name + " Atlas";
            AssetDatabase.CreateAsset(font, path);
            AssetDatabase.AddObjectToAsset(font.material, font);
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.SaveAssets();
        }

        private static void CreateMaterials()
        {
            AssetDatabase.CreateAsset(new Material(Shader.Find("Slot Game/UI Additive")), LightMaterialPath);

            // A thick dark edge and a shadow keep big words readable over anything.
            var banner = new Material(DisplayFont.material);
            banner.EnableKeyword("OUTLINE_ON");
            banner.SetFloat("_OutlineWidth", 0.22f);
            banner.SetColor("_OutlineColor", new Color(0.16f, 0.01f, 0.2f));
            banner.SetFloat("_FaceDilate", 0.18f);
            SetUnderlay(banner, new Color(0.05f, 0f, 0.08f, 0.85f), new Vector2(0.25f, -0.7f), dilate: 0.35f, softness: 0.25f);
            AssetDatabase.CreateAsset(banner, BannerMaterialPath);

            CreateGlow("Gold", new Color(1f, 0.5f, 0.05f, 0.55f));
            CreateGlow("Pink", new Color(1f, 0.12f, 0.55f, 0.6f));
            CreateGlow("Green", new Color(0.05f, 0.9f, 0.4f, 0.5f));
            CreateGlow("Cyan", new Color(0.05f, 0.65f, 1f, 0.6f));
        }

        private static void CreateGlow(string name, Color color)
        {
            var material = new Material(TextFont.material);
            SetUnderlay(material, color, Vector2.zero, dilate: 0.55f, softness: 0.9f);
            AssetDatabase.CreateAsset(material, GlowMaterialPath(name));
        }

        private static void SetUnderlay(Material material, Color color, Vector2 offset, float dilate, float softness)
        {
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", color);
            material.SetFloat("_UnderlayOffsetX", offset.x);
            material.SetFloat("_UnderlayOffsetY", offset.y);
            material.SetFloat("_UnderlayDilate", dilate);
            material.SetFloat("_UnderlaySoftness", softness);
        }

        private static void CreateConfig()
        {
            SymbolDefinition cherry = CreateSymbol("Cherry", payout: 4, freeSpins: 0);
            SymbolDefinition bell = CreateSymbol("Bell", payout: 8, freeSpins: 3);
            SymbolDefinition bar = CreateSymbol("Bar", payout: 15, freeSpins: 0);
            SymbolDefinition seven = CreateSymbol("Seven", payout: 100, freeSpins: 0);

            // 16 stops: 7 cherries, 4 bells, 3 bars and 2 sevens. The fewer stops, the bigger the prize.
            var reelStrip = new[]
            {
                cherry, bell, cherry, bar, cherry, bell, cherry, seven,
                bar, cherry, bell, cherry, bar, cherry, bell, seven
            };

            var config = LoadOrCreate<SlotMachineConfig>(ConfigPath);
            SetField(config, "_symbols", new[] { cherry, bell, bar, seven });
            SetField(config, "_reelStrip", reelStrip);
            SetField(config, "_bets", new[] { 10, 50, 100 });
            SetField(config, "_startingBalance", 1000);
            SetField(config, "_freeSpinMultiplier", 2);
            SetField(config, "_maxDoubles", MaxDoubles);
            SetField(config, "_maxStreakMultiplier", 3);
            SetField(config, "_lossesPerSurprise", 40);
            SetField(config, "_surprises", new[] { 1, 1, 1, 1, 1, 1, 2, 2, 2, 5 });
            SetField(config, "_spinsPerWheelTurn", 25);
            SetField(config, "_wheelSlices", new[] { 10, 1, 2, 1, 3, 1, 2, 1, 5, 1, 2, 1 });
        }

        private static SymbolDefinition CreateSymbol(string name, int payout, int freeSpins)
        {
            var symbol = LoadOrCreate<SymbolDefinition>($"Assets/Settings/Symbols/{name}.asset");
            SetField(symbol, "_sprite", LoadSprite($"Symbols3D/{name}"));
            SetField(symbol, "_blurredSprite", LoadSprite($"Symbols3D/{name}Blur"));
            SetField(symbol, "_originalSprite", LoadSprite($"Symbols/{name}"));
            SetField(symbol, "_payoutMultiplier", payout);
            SetField(symbol, "_freeSpins", freeSpins);
            return symbol;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        // Frame 0 is the lever at rest and the last one is fully pulled. It goes down fast and comes back slowly.
        private static void CreateLeverAnimation()
        {
            const float DownStep = 0.025f;
            const float UpStep = 0.06f;
            const float Hold = 0.12f;
            float bottom = DownStep * (LeverFrames - 1);
            var down = Enumerable.Range(0, LeverFrames).Select(i => (time: i * DownStep, frame: i));
            var up = Enumerable.Range(1, LeverFrames - 1)
                .Select(i => (time: bottom + Hold + (i - 1) * UpStep, frame: LeverFrames - 1 - i));
            CreateLeverController(LeverControllerPath, "LeverPull", down.Concat(up)
                .Select(key => LeverKey(key.time, $"Casino/Lever{key.frame}"))
                .ToArray());

            // The supplied lever has only two pictures.
            CreateLeverController(OriginalLeverControllerPath, "OriginalLeverPull",
                LeverKey(0f, "Machine/LeverDown"), LeverKey(0.35f, "Machine/LeverUp"));
        }

        private static ObjectReferenceKeyframe LeverKey(float time, string spriteName)
        {
            return new ObjectReferenceKeyframe { time = time, value = LoadSprite(spriteName) };
        }

        private static void CreateLeverController(string path, string clipName, params ObjectReferenceKeyframe[] keys)
        {
            var clip = new AnimationClip { frameRate = 60f };
            AnimationUtility.SetObjectReferenceCurve(
                clip, EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite"), keys);
            AssetDatabase.CreateAsset(clip, $"Assets/Animations/{clipName}.anim");

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Pull", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine states = controller.layers[0].stateMachine;
            AnimatorState idle = states.AddState("Idle");
            AnimatorState pull = states.AddState("Pull");
            pull.motion = clip;

            AddInstantTransition(idle, pull).AddCondition(AnimatorConditionMode.If, 0f, "Pull");
            AnimatorStateTransition backToIdle = AddInstantTransition(pull, idle);
            backToIdle.hasExitTime = true;
            backToIdle.exitTime = 1f;
        }

        private static void CreateSymbolAnimation()
        {
            var clip = new AnimationClip();
            var pulse = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.3f, 1.12f), new Keyframe(0.6f, 1f));
            clip.SetCurve("Picture", typeof(RectTransform), "m_LocalScale.x", pulse);
            clip.SetCurve("Picture", typeof(RectTransform), "m_LocalScale.y", pulse);
            clip.SetCurve("Picture", typeof(RectTransform), "m_LocalScale.z", AnimationCurve.Constant(0f, 0.6f, 1f));
            clip.SetCurve("Glow", typeof(Image), "m_Color.a",
                new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.3f, 0.95f), new Keyframe(0.6f, 0.35f)));

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, "Assets/Animations/SymbolWin.anim");

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(SymbolControllerPath);
            controller.AddParameter("Winning", AnimatorControllerParameterType.Bool);
            AnimatorStateMachine states = controller.layers[0].stateMachine;
            AnimatorState idle = states.AddState("Idle");
            AnimatorState winning = states.AddState("Winning");
            winning.motion = clip;

            AddInstantTransition(idle, winning).AddCondition(AnimatorConditionMode.If, 0f, "Winning");
            AddInstantTransition(winning, idle).AddCondition(AnimatorConditionMode.IfNot, 0f, "Winning");
        }

        private static AnimatorStateTransition AddInstantTransition(AnimatorState from, AnimatorState to)
        {
            AnimatorStateTransition transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0f;
            return transition;
        }

        private static void CreateSymbolPrefab()
        {
            RectTransform root = CreateRect("Symbol", null, Vector2.zero, Vector2.one * SymbolSize);
            // Stays dark until the symbol wins; its Animator then turns it up.
            Image glow = CreateImage("Glow", root, Vector2.zero, Vector2.one * SymbolSize * 1.35f, LoadSprite("Casino/Glow"));
            glow.color = new Color(1f, 0.72f, 0.1f, 0f);
            Image picture = CreateImage(
                "Picture", root, Vector2.zero, Vector2.one * SymbolSize, LoadSprite("Symbols3D/Seven"));

            var animator = root.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = Load<RuntimeAnimatorController>(SymbolControllerPath);
            var view = root.gameObject.AddComponent<SymbolView>();
            SetField(view, "_picture", picture);
            SetField(view, "_animator", animator);
            SavePrefab(root.gameObject, SymbolPrefabPath);
        }

        private static void CreateReelPrefab()
        {
            RectTransform reel = CreateRect("Reel", null, Vector2.zero, ReelWindowSize);
            // Hides the symbols above and below the window.
            reel.gameObject.AddComponent<RectMask2D>();

            Image paper = CreateImage("Paper", reel, Vector2.zero, ReelWindowSize, LoadSprite("Casino/ReelPaper"));
            RectTransform symbols = CreateRect("Symbols", reel, Vector2.zero, ReelWindowSize);
            // The drum curves away at the top and bottom, and glass lies over it.
            Image shade = CreateImage("Shade", reel, Vector2.zero, ReelWindowSize, LoadSprite("Casino/ReelShade"));
            Image glass = CreateImage("Glass", reel, Vector2.zero, ReelWindowSize, LoadSprite("Casino/Glass"));

            var view = reel.gameObject.AddComponent<ReelView>();
            SetField(view, "_symbolPrefab", Load<GameObject>(SymbolPrefabPath).GetComponent<SymbolView>());
            SetField(view, "_symbolParent", symbols);
            SetField(view, "_casinoParts", new[] { paper.gameObject, shade.gameObject, glass.gameObject });
            SavePrefab(reel.gameObject, ReelPrefabPath);
        }

        private static void CreatePaytableRowPrefab()
        {
            RectTransform row = CreateRect("PaytableRow", null, Vector2.zero, new Vector2(290f, 128f));
            Image symbol = CreateImage("Symbol", row, new Vector2(-78f, 0f), Vector2.one * 132f, null);
            TMP_Text payout = CreateText(
                "Payout", row, new Vector2(66f, 0f), new Vector2(170f, 70f), 58f, new Color(1f, 0.82f, 0.45f));
            payout.font = DisplayFont;
            TMP_Text freeSpins = CreateText(
                "FreeSpins", row, new Vector2(66f, -30f), new Vector2(170f, 34f), 22f, new Color(0.5f, 1f, 0.7f));

            var view = row.gameObject.AddComponent<PaytableRow>();
            SetField(view, "_symbolImage", symbol);
            SetField(view, "_payoutText", payout);
            SetField(view, "_freeSpinsText", freeSpins);
            SavePrefab(row.gameObject, PaytableRowPrefabPath);
        }

        private static void CreatePopupPrefab()
        {
            // The dark cover also catches clicks, so nothing behind the question can be pressed.
            Image cover = CreateImage("ConfirmPopup", null, Vector2.zero, Vector2.zero, null);
            StretchToParent(cover.rectTransform);
            cover.color = new Color(0.03f, 0f, 0.06f, 0.78f);
            cover.raycastTarget = true;

            Transform panel = CreateImage(
                "Panel", cover.transform, Vector2.zero, new Vector2(1000f, 471f), LoadSprite("Panels/Popup")).transform;
            TMP_Text question = CreateText(
                "Question", panel, new Vector2(0f, 90f), new Vector2(880f, 200f), 52f, Color.white);

            var buttonSize = new Vector2(304f, 120f);
            var popup = cover.gameObject.AddComponent<ConfirmPopup>();
            SetField(popup, "_questionText", question);
            SetField(popup, "_yesButton", CreateButton("Yes", panel, new Vector2(-190f, -110f), buttonSize, "Yes", false));
            SetField(popup, "_noButton", CreateButton("No", panel, new Vector2(190f, -110f), buttonSize, "No", false));
            SavePrefab(cover.gameObject, PopupPrefabPath);
        }

        private static void CreateDoublePrefab()
        {
            Image cover = CreateImage("DoubleOrNothing", null, Vector2.zero, Vector2.zero, null);
            StretchToParent(cover.rectTransform);
            cover.color = new Color(0.03f, 0f, 0.06f, 0.78f);
            cover.raycastTarget = true;

            Transform panel = CreateImage(
                "Panel", cover.transform, Vector2.zero, new Vector2(1100f, 640f), LoadSprite("Panels/Popup")).transform;
            TMP_Text question = CreateText(
                "Question", panel, new Vector2(0f, 195f), new Vector2(980f, 160f), 60f, Color.white);
            question.font = DisplayFont;
            Image coin = CreateImage(
                "Coin", panel, new Vector2(0f, 20f), Vector2.one * 210f, LoadSprite("Casino/CoinWin"));
            Image[] lamps = Enumerable.Range(0, MaxDoubles)
                .Select(i => CreateImage(
                    $"Lamp{i + 1}", panel, new Vector2((i - (MaxDoubles - 1) / 2f) * 70f, -110f), Vector2.one * 60f,
                    LoadSprite("Casino/Lamp")))
                .ToArray();

            var buttonSize = new Vector2(280f, 110f);
            var view = cover.gameObject.AddComponent<DoubleOrNothingView>();
            SetField(view, "_questionText", question);
            SetField(view, "_coin", coin);
            SetField(view, "_winSide", LoadSprite("Casino/CoinWin"));
            SetField(view, "_loseSide", LoadSprite("Casino/CoinLose"));
            SetField(view, "_yesButton", CreateButton("Yes", panel, new Vector2(-190f, -210f), buttonSize, "Yes", false));
            SetField(view, "_noButton", CreateButton("No", panel, new Vector2(190f, -210f), buttonSize, "No", false));
            SetField(view, "_lamps", lamps);
            SetField(view, "_lampOn", Gold);
            SetField(view, "_lampOff", new Color(0.32f, 0.22f, 0.4f));
            SavePrefab(cover.gameObject, DoublePrefabPath);
        }

        private static void CreateAcePrefab()
        {
            Image cover = CreateImage("AceChallenge", null, Vector2.zero, Vector2.zero, null);
            StretchToParent(cover.rectTransform);
            cover.color = new Color(0.03f, 0f, 0.06f, 0.92f);
            cover.raycastTarget = true;
            Transform root = cover.transform;

            TMP_Text title = CreateText("Title", root, new Vector2(0f, 420f), new Vector2(1500f, 120f), 96f, Gold);
            title.font = DisplayFont;
            title.fontSharedMaterial = Load<Material>(BannerMaterialPath);
            TMP_Text message = CreateText(
                "Message", root, new Vector2(0f, 335f), new Vector2(1500f, 60f), 38f, new Color(1f, 0.87f, 0.95f));
            CreateImage("Table", root, new Vector2(0f, -30f), new Vector2(1360f, 640f), LoadSprite("Casino/Table"));

            Button[] cards = Enumerable.Range(0, AceShuffle.CardCount).Select(i =>
            {
                Image card = CreateImage(
                    $"Card{i + 1}", root, new Vector2((i - 1) * 370f, -30f), new Vector2(300f, 420f), LoadSprite("Cards/Back"));
                card.raycastTarget = true;
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card;
                button.transition = Selectable.Transition.None;
                DisableKeyboardSelection(button);
                return button;
            }).ToArray();

            Image[] lamps = Enumerable.Range(0, AceShuffle.RoundCount)
                .Select(i => CreateImage(
                    $"Lamp{i + 1}", root, new Vector2((i - 1) * 90f, -425f), Vector2.one * 72f, LoadSprite("Casino/Lamp")))
                .ToArray();

            var view = cover.gameObject.AddComponent<AceChallengeView>();
            SetField(view, "_titleText", title);
            SetField(view, "_messageText", message);
            SetField(view, "_cards", cards);
            SetField(view, "_fronts", new[] { LoadSprite("Cards/Ace"), LoadSprite("Cards/Queen"), LoadSprite("Cards/Jack") });
            SetField(view, "_back", LoadSprite("Cards/Back"));
            SetField(view, "_lamps", lamps);
            SetField(view, "_lampOn", new Color(1f, 0.82f, 0.35f));
            SetField(view, "_lampOff", new Color(0.32f, 0.22f, 0.4f));
            SavePrefab(cover.gameObject, AcePrefabPath);
        }

        private static void CreateWheelPrefab()
        {
            const float TextX = -500f;
            var wheelPosition = new Vector2(380f, 0f);
            var wheelSize = Vector2.one * 1000f;
            Image cover = CreateImage("LuckyWheel", null, Vector2.zero, Vector2.zero, null);
            StretchToParent(cover.rectTransform);
            cover.color = new Color(0.03f, 0f, 0.06f, 0.92f);
            cover.raycastTarget = true;
            Transform root = cover.transform;

            // The disc turns under a frame that stays still.
            Image disc = CreateImage("Disc", root, wheelPosition, wheelSize, LoadSprite("Casino/WheelDisc"));
            CreateImage("Frame", root, wheelPosition, wheelSize, LoadSprite("Casino/WheelFrame"));
            TMP_Text label = CreateText("Prize", root, Vector2.zero, new Vector2(140f, 80f), 66f, Color.white);
            label.font = DisplayFont;
            label.gameObject.SetActive(false);

            TMP_Text title = CreateText("Title", root, new Vector2(TextX, 200f), new Vector2(760f, 340f), 150f, Gold);
            title.font = DisplayFont;
            title.fontSharedMaterial = Load<Material>(BannerMaterialPath);
            TMP_Text message = CreateText(
                "Message", root, new Vector2(TextX, -40f), new Vector2(760f, 140f), 36f, new Color(1f, 0.87f, 0.95f));

            var view = cover.gameObject.AddComponent<WheelView>();
            SetField(view, "_disc", disc.rectTransform);
            SetField(view, "_labelPrefab", label);
            SetField(view, "_labelDistance", 280f);
            SetField(view, "_titleText", title);
            SetField(view, "_messageText", message);
            SetField(view, "_startButton", CreatePictureButton(
                "Start", root, new Vector2(TextX, -210f), new Vector2(480f, 128f), "Casino/ButtonSpin"));
            SavePrefab(cover.gameObject, WheelPrefabPath);
        }

        private static void CreateSettingsPrefab()
        {
            Image cover = CreateImage("Settings", null, Vector2.zero, Vector2.zero, null);
            StretchToParent(cover.rectTransform);
            cover.color = new Color(0.03f, 0f, 0.06f, 0.78f);
            cover.raycastTarget = true;

            Transform panel = CreateImage(
                "Panel", cover.transform, Vector2.zero, new Vector2(1160f, 640f), LoadSprite("Panels/Popup")).transform;
            TMP_Text title = CreateText("Title", panel, new Vector2(0f, 235f), new Vector2(800f, 90f), 66f, Gold, "SETTINGS");
            title.font = DisplayFont;
            CreateText("Label", panel, new Vector2(0f, 160f), new Vector2(900f, 50f), 34f, Color.white, "Choose the graphics");

            var view = cover.gameObject.AddComponent<SettingsView>();
            SetField(view, "_casinoButton", CreateArtChoice(
                panel, -262f, "Night Casino 3D", "Symbols3D", out GameObject casinoMark));
            SetField(view, "_originalButton", CreateArtChoice(
                panel, 262f, "Underpin Original", "Symbols", out GameObject originalMark));
            SetField(view, "_casinoMark", casinoMark);
            SetField(view, "_originalMark", originalMark);
            SetField(view, "_closeButton",
                CreateButton("Close", panel, new Vector2(515f, 255f), Vector2.one * 80f, "Close", true));
            SavePrefab(cover.gameObject, SettingsPrefabPath);
        }

        // A card with three symbols in one art style. The mark is shown on the style in use.
        private static Button CreateArtChoice(
            Transform panel, float x, string label, string symbolFolder, out GameObject mark)
        {
            var size = new Vector2(480f, 330f);
            Button button = CreatePictureButton(label, panel, new Vector2(x, -55f), size, "Casino/Plate");
            Transform card = button.transform;
            string[] symbols = { "Cherry", "Seven", "Bell" };
            for (int i = 0; i < symbols.Length; i++)
            {
                CreateImage(symbols[i], card, new Vector2((i - 1) * 145f, 65f), Vector2.one * 140f,
                    LoadSprite($"{symbolFolder}/{symbols[i]}"));
            }

            CreateText("Name", card, new Vector2(0f, -58f), new Vector2(460f, 60f), 42f, Color.white, label);
            mark = CreateText(
                "InUse", card, new Vector2(0f, -115f), new Vector2(460f, 44f), 30f, new Color(0.5f, 1f, 0.7f), "IN USE").gameObject;
            return button;
        }

        // Records on the left, the odds test on the right.
        private static void CreateRecordsPrefab()
        {
            const float RecordsX = -290f;
            const float OddsX = 235f;
            Image cover = CreateImage("Records", null, Vector2.zero, Vector2.zero, null);
            StretchToParent(cover.rectTransform);
            cover.color = new Color(0.03f, 0f, 0.06f, 0.78f);
            cover.raycastTarget = true;

            Transform panel = CreateImage(
                "Panel", cover.transform, Vector2.zero, new Vector2(1160f, 700f), LoadSprite("Panels/Popup")).transform;
            CreateHeading("RecordsTitle", panel, new Vector2(RecordsX, 255f), "YOUR RECORDS");
            CreateHeading("OddsTitle", panel, new Vector2(OddsX, 255f), "TEST THE ODDS");

            var view = cover.gameObject.AddComponent<RecordsView>();
            SetField(view, "_biggestWinText", CreateRecord(panel, new Vector2(RecordsX, 130f), "Biggest win"));
            SetField(view, "_bestStreakText", CreateRecord(panel, new Vector2(RecordsX, -40f), "Most wins in a row"));
            SetField(view, "_spinsPlayedText", CreateRecord(panel, new Vector2(RecordsX, -210f), "Spins played"));
            SetField(view, "_closeButton",
                CreateButton("Close", panel, new Vector2(515f, 285f), Vector2.one * 80f, "Close", true));

            var buttonSize = new Vector2(270f, 76f);
            var odds = cover.gameObject.AddComponent<OddsTestView>();
            SetField(odds, "_measuredText", CreateShare(panel, new Vector2(OddsX - 145f, 130f), "Paid back in the test", Gold));
            SetField(odds, "_calculatedText", CreateShare(
                panel, new Vector2(OddsX + 145f, 130f), "Calculated from the rules", new Color(0.5f, 1f, 0.7f)));
            SetField(odds, "_noteText", CreateText(
                "Note", panel, new Vector2(OddsX, -55f), new Vector2(570f, 170f), 27f, Color.white));
            SetField(odds, "_shortButton", CreateTextButton(
                "ShortTest", panel, new Vector2(OddsX - 145f, -215f), buttonSize, "10,000 SPINS", 32f));
            SetField(odds, "_longButton", CreateTextButton(
                "LongTest", panel, new Vector2(OddsX + 145f, -215f), buttonSize, "1,000,000 SPINS", 32f));
            SavePrefab(cover.gameObject, RecordsPrefabPath);
        }

        private static void CreateHeading(string name, Transform panel, Vector2 position, string words)
        {
            CreateText(name, panel, position, new Vector2(480f, 80f), 52f, Gold, words).font = DisplayFont;
        }

        private static TMP_Text CreateRecord(Transform panel, Vector2 position, string label)
        {
            Transform plate = CreateImage(label, panel, position, new Vector2(400f, 150f), LoadSprite("Casino/Plate")).transform;
            CreateText("Label", plate, new Vector2(0f, 42f), new Vector2(380f, 40f), 28f, new Color(0.85f, 0.66f, 0.87f), label);
            return CreateBigNumber(plate, new Vector2(0f, -20f), new Vector2(370f, 90f), Color.white);
        }

        private static TMP_Text CreateShare(Transform panel, Vector2 position, string label, Color color)
        {
            Transform plate = CreateImage(label, panel, position, new Vector2(280f, 150f), LoadSprite("Casino/Plate")).transform;
            CreateText("Label", plate, new Vector2(0f, 44f), new Vector2(270f, 40f), 23f, Color.white, label);
            return CreateBigNumber(plate, new Vector2(0f, -18f), new Vector2(260f, 90f), color);
        }

        private static TMP_Text CreateBigNumber(Transform parent, Vector2 position, Vector2 size, Color color)
        {
            TMP_Text number = CreateText("Number", parent, position, size, 72f, color);
            number.enableAutoSizing = true;
            number.fontSizeMin = 24f;
            number.fontSizeMax = 72f;
            return number;
        }

        private static void CreateCoinPrefab()
        {
            Image coin = CreateImage("Coin", null, Vector2.zero, Vector2.one * 84f, LoadSprite("Casino/Coin0"));
            SavePrefab(coin.gameObject, CoinPrefabPath);
        }

        public static Sprite[] LoadCoinFrames()
        {
            return Enumerable.Range(0, CoinFrames).Select(i => LoadSprite($"Casino/Coin{i}")).ToArray();
        }

        private static void CreateFloatingLightPrefab()
        {
            Image light = CreateLight("FloatingLight", null, Vector2.zero, Vector2.one * 40f, "Casino/Bokeh", Color.white);
            SavePrefab(light.gameObject, FloatingLightPrefabPath);
        }

        private static void SavePrefab(GameObject instance, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
        }
    }
}
