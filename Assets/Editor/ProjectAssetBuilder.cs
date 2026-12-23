using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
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
        public const string BannerMaterialPath = "Assets/UI/BannerText.mat";
        public const string LeverControllerPath = "Assets/Animations/Lever.controller";

        // Sizes below are in pixels of the supplied 816 x 624 machine artwork.
        public static readonly Vector2 ReelWindowSize = new Vector2(108f, 210f);

        private const string SymbolPrefabPath = "Assets/Prefabs/Symbol.prefab";
        private const string SymbolControllerPath = "Assets/Animations/Symbol.controller";
        private const float SymbolSize = 88f;
        private const int MaxDoubles = 5;

        [MenuItem("Slot Game/Rebuild Assets and Scene")]
        public static void BuildAll()
        {
            CreateFolders();
            ConfigureProject();
            ConfigureSprites();
            CreateConfig();
            CreateLeverAnimation();
            CreateSymbolAnimation();
            CreateSymbolPrefab();
            CreateReelPrefab();
            CreatePaytableRowPrefab();
            CreatePopupPrefab();
            CreateDoublePrefab();
            CreateCoinPrefab();
            CreateBannerMaterial();
            AssetDatabase.SaveAssets();
            SceneBuilder.Build();
        }

        // Git does not keep empty folders, so a fresh clone may not have these.
        private static void CreateFolders()
        {
            foreach (string folder in new[] { "Animations", "Prefabs", "Scenes" })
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
                if (importer.assetPath.EndsWith("Panels/DisplayBox.png"))
                {
                    // Keeps the gold frame the same thickness at any size.
                    importer.spriteBorder = Vector4.one * 16f;
                }
                else if (importer.assetPath.Contains("Casino/Neon"))
                {
                    importer.spriteBorder = Vector4.one * 32f;
                }

                importer.SaveAndReimport();
            }
        }

        private static void CreateConfig()
        {
            SymbolDefinition cherry = CreateSymbol("Cherry", payout: 5, freeSpins: 0);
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
        }

        private static SymbolDefinition CreateSymbol(string name, int payout, int freeSpins)
        {
            var symbol = LoadOrCreate<SymbolDefinition>($"Assets/Settings/Symbols/{name}.asset");
            SetField(symbol, "_sprite", LoadSprite($"Symbols/{name}"));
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

        // The artwork has two lever pictures, up and down. The clip swaps between them.
        private static void CreateLeverAnimation()
        {
            var clip = new AnimationClip();
            var spriteBinding = EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, new[]
            {
                new ObjectReferenceKeyframe { time = 0f, value = LoadSprite("Machine/LeverDown") },
                new ObjectReferenceKeyframe { time = 0.35f, value = LoadSprite("Machine/LeverUp") }
            });
            AssetDatabase.CreateAsset(clip, "Assets/Animations/LeverPull.anim");

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(LeverControllerPath);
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
            var pulse = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.25f, 1.15f), new Keyframe(0.5f, 1f));
            clip.SetCurve("", typeof(RectTransform), "m_LocalScale.x", pulse);
            clip.SetCurve("", typeof(RectTransform), "m_LocalScale.y", pulse);
            clip.SetCurve("", typeof(RectTransform), "m_LocalScale.z", AnimationCurve.Constant(0f, 0.5f, 1f));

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
            Image image = CreateImage("Symbol", null, Vector2.zero, Vector2.one * SymbolSize, LoadSprite("Symbols/Seven"));
            var animator = image.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = Load<RuntimeAnimatorController>(SymbolControllerPath);

            var view = image.gameObject.AddComponent<SymbolView>();
            SetField(view, "_image", image);
            SetField(view, "_animator", animator);
            SavePrefab(image.gameObject, SymbolPrefabPath);
        }

        private static void CreateReelPrefab()
        {
            RectTransform reel = CreateRect("Reel", null, Vector2.zero, ReelWindowSize);
            // Hides the symbols above and below the window.
            reel.gameObject.AddComponent<RectMask2D>();

            var view = reel.gameObject.AddComponent<ReelView>();
            SetField(view, "_symbolPrefab", Load<GameObject>(SymbolPrefabPath).GetComponent<SymbolView>());
            SetField(view, "_symbolParent", reel);
            SavePrefab(reel.gameObject, ReelPrefabPath);
        }

        private static void CreatePaytableRowPrefab()
        {
            const float IconSize = 50f;
            RectTransform row = CreateRect("PaytableRow", null, Vector2.zero, new Vector2(320f, 74f));
            Image[] icons = Enumerable.Range(0, 3)
                .Select(i => CreateImage(
                    $"Symbol{i + 1}", row, new Vector2(-133f + i * IconSize, 0f), Vector2.one * IconSize, null))
                .ToArray();

            TMP_Text payout = CreateText("Payout", row, new Vector2(82f, 0f), new Vector2(156f, 60f), 38f, Color.white);
            payout.alignment = TextAlignmentOptions.Left;
            payout.enableAutoSizing = true;
            payout.fontSizeMin = 18f;
            payout.fontSizeMax = 38f;

            var view = row.gameObject.AddComponent<PaytableRow>();
            SetField(view, "_symbolImages", icons);
            SetField(view, "_payoutText", payout);
            SavePrefab(row.gameObject, PaytableRowPrefabPath);
        }

        private static void CreatePopupPrefab()
        {
            // The dark cover also catches clicks, so nothing behind the question can be pressed.
            Image cover = CreateImage("ConfirmPopup", null, Vector2.zero, Vector2.zero, null);
            StretchToParent(cover.rectTransform);
            cover.color = new Color(0f, 0f, 0f, 0.65f);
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
            cover.color = new Color(0f, 0f, 0f, 0.65f);
            cover.raycastTarget = true;

            Transform panel = CreateImage(
                "Panel", cover.transform, Vector2.zero, new Vector2(1100f, 640f), LoadSprite("Panels/Popup")).transform;
            TMP_Text question = CreateText(
                "Question", panel, new Vector2(0f, 195f), new Vector2(980f, 160f), 60f, Color.white);
            Image coin = CreateImage(
                "Coin", panel, new Vector2(0f, 20f), Vector2.one * 180f, LoadSprite("Casino/CoinWin"));
            Image[] lamps = Enumerable.Range(0, MaxDoubles)
                .Select(i => CreateImage(
                    $"Lamp{i + 1}", panel, new Vector2((i - (MaxDoubles - 1) / 2f) * 70f, -110f), Vector2.one * 60f,
                    LoadSprite("Casino/Bulb")))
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
            SetField(view, "_lampOff", new Color(0.27f, 0.24f, 0.43f));
            SavePrefab(cover.gameObject, DoublePrefabPath);
        }

        private static void CreateCoinPrefab()
        {
            Image coin = CreateImage("Coin", null, Vector2.zero, Vector2.one * 64f, LoadSprite("Casino/Coin"));
            SavePrefab(coin.gameObject, CoinPrefabPath);
        }

        // The normal text material with a dark outline, so big words stay readable over anything.
        private static void CreateBannerMaterial()
        {
            var material = new Material(TMP_Settings.defaultFontAsset.material);
            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat("_OutlineWidth", 0.25f);
            material.SetColor("_OutlineColor", new Color(0.08f, 0.02f, 0.2f));
            material.SetFloat("_FaceDilate", 0.2f);
            AssetDatabase.CreateAsset(material, BannerMaterialPath);
        }

        private static void SavePrefab(GameObject instance, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
        }
    }
}
