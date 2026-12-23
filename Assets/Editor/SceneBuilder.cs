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

            RectTransform machine = CreateRect("Machine", canvas, Vector2.zero, MachineArtSize);
            machine.localScale = Vector3.one * (ScreenSize.y / MachineArtSize.y);
            ReelView[] reels = CreateReels(machine);
            LeverView lever = CreateLever(machine);
            TMP_Text message = CreateMessageBox(machine);

            HudView hud = CreateHud(canvas, message);
            PaytableView paytable = CreatePaytable(canvas);
            ConfirmPopup popup = CreatePopup(canvas);

            var controller = new GameObject("GameController").AddComponent<GameController>();
            SetField(controller, "_config", Load<SlotMachineConfig>(ProjectAssetBuilder.ConfigPath));
            SetField(controller, "_reels", reels);
            SetField(controller, "_lever", lever);
            SetField(controller, "_hud", hud);
            SetField(controller, "_paytable", paytable);
            SetField(controller, "_popup", popup);
            SetField(controller, "_sounds", CreateSounds());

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

        private static HudView CreateHud(Transform canvas, TMP_Text message)
        {
            const float ColumnX = -735f;
            const float ArrowOffset = 142f;
            var arrowSize = Vector2.one * 84f;

            RectTransform root = CreateRect("Hud", canvas, Vector2.zero, ScreenSize);
            TMP_Text balance = CreateNumberBox(root, "CREDITS", new Vector2(ColumnX, 260f));
            TMP_Text bet = CreateNumberBox(root, "BET", new Vector2(ColumnX, 20f));
            TMP_Text win = CreateNumberBox(root, "WIN", new Vector2(ColumnX, -220f));
            CreateText("Help", root, new Vector2(ColumnX, -400f), new Vector2(400f, 100f), 28f, Color.white,
                "Click the lever or\npress Space to spin");

            Transform betBox = bet.transform.parent;
            var hud = root.gameObject.AddComponent<HudView>();
            SetField(hud, "_balanceText", balance);
            SetField(hud, "_betText", bet);
            SetField(hud, "_winText", win);
            SetField(hud, "_messageText", message);
            SetField(hud, "_lowerBetButton",
                CreateButton("LowerBet", betBox, new Vector2(-ArrowOffset, 0f), arrowSize, "Previous", true));
            SetField(hud, "_raiseBetButton",
                CreateButton("RaiseBet", betBox, new Vector2(ArrowOffset, 0f), arrowSize, "Next", true));
            SetField(hud, "_newGameButton",
                CreateButton("NewGame", root, new Vector2(890f, 470f), Vector2.one * 90f, "Close", true));
            return hud;
        }

        private static TMP_Text CreateNumberBox(Transform parent, string label, Vector2 position)
        {
            var size = new Vector2(390f, 130f);
            Image box = CreateImage(label, parent, position, size, LoadSprite("Panels/DisplayBox"));
            CreateText("Label", box.transform, new Vector2(0f, 90f), new Vector2(390f, 50f), 36f, Gold, label);
            return CreateText("Value", box.transform, Vector2.zero, size, 60f, Color.white);
        }

        private static PaytableView CreatePaytable(Transform canvas)
        {
            RectTransform root = CreateRect("Paytable", canvas, new Vector2(796f, 60f), new Vector2(330f, 420f));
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

        private static ConfirmPopup CreatePopup(Transform canvas)
        {
            var prefab = Load<GameObject>(ProjectAssetBuilder.PopupPrefabPath);
            var popup = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas);
            popup.SetActive(false);
            return popup.GetComponent<ConfirmPopup>();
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
            return sounds;
        }

        private static AudioClip LoadClip(string name)
        {
            return Load<AudioClip>($"Assets/Sounds/{name}.wav");
        }
    }
}
