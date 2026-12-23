using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>Small helpers shared by the editor scripts that create prefabs and the scene.</summary>
    internal static class EditorBuildHelpers
    {
        public static readonly Color Gold = new Color(1f, 0.78f, 0.35f);
        public static readonly Color Pink = new Color(1f, 0.24f, 0.67f);
        public static readonly Color Cyan = new Color(0.2f, 0.92f, 1f);
        public static readonly Color Violet = new Color(0.59f, 0.31f, 1f);

        /// <summary>Clear letters with digits of equal width, so counting numbers do not jitter.</summary>
        public static TMP_FontAsset TextFont => Load<TMP_FontAsset>(ProjectAssetBuilder.TextFontPath);

        /// <summary>Heavy rounded letters for big words.</summary>
        public static TMP_FontAsset DisplayFont => Load<TMP_FontAsset>(ProjectAssetBuilder.DisplayFontPath);

        public static Sprite LoadSprite(string pathInSprites)
        {
            return Load<Sprite>($"Assets/UI/Sprites/{pathInSprites}.png");
        }

        public static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new System.IO.FileNotFoundException($"Missing {typeof(T).Name} at {path}");
            }

            return asset;
        }

        /// <summary>Fills in a private [SerializeField], the same as dragging it in the Inspector.</summary>
        public static void SetField(Object target, string field, object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                throw new System.ArgumentException($"{target.GetType().Name} has no field {field}");
            }

            Assign(property, value);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(SerializedProperty property, object value)
        {
            switch (value)
            {
                case Object reference:
                    property.objectReferenceValue = reference;
                    break;
                case int number:
                    property.intValue = number;
                    break;
                case float number:
                    property.floatValue = number;
                    break;
                case Color color:
                    property.colorValue = color;
                    break;
                case Vector2 vector:
                    property.vector2Value = vector;
                    break;
                case System.Array array:
                    property.arraySize = array.Length;
                    for (int i = 0; i < array.Length; i++)
                    {
                        Assign(property.GetArrayElementAtIndex(i), array.GetValue(i));
                    }

                    break;
                default:
                    throw new System.ArgumentException($"Unsupported value for {property.name}");
            }
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        public static void StretchToParent(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static Image CreateImage(string name, Transform parent, Vector2 position, Vector2 size, Sprite sprite)
        {
            var image = CreateRect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero)
            {
                image.type = Image.Type.Sliced;
            }

            return image;
        }

        public static TMP_Text CreateText(
            string name, Transform parent, Vector2 position, Vector2 size, float fontSize, Color color, string text = "")
        {
            var label = CreateRect(name, parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.font = TextFont;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>Creates a button that swaps between the pictures of one button sheet.</summary>
        public static Button CreateButton(
            string name, Transform parent, Vector2 position, Vector2 size, string spriteName, bool hasDisabledSprite)
        {
            Image image = CreateImage(name, parent, position, size, LoadSprite($"Buttons/{spriteName}Normal"));
            image.raycastTarget = true;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = LoadSprite($"Buttons/{spriteName}Highlighted"),
                pressedSprite = LoadSprite($"Buttons/{spriteName}Pressed"),
                selectedSprite = image.sprite,
                disabledSprite = hasDisabledSprite ? LoadSprite($"Buttons/{spriteName}Disabled") : null
            };
            DisableKeyboardSelection(button);
            AddMotion(button);
            return button;
        }

        /// <summary>Text with a soft coloured light behind it. The material comes from ProjectAssetBuilder.</summary>
        public static TMP_Text AddGlow(this TMP_Text label, string glowName)
        {
            label.fontSharedMaterial = Load<Material>(ProjectAssetBuilder.GlowMaterialPath(glowName));
            return label;
        }

        /// <summary>Creates a picture that brightens what is behind it.</summary>
        public static Image CreateLight(
            string name, Transform parent, Vector2 position, Vector2 size, string spriteName, Color color)
        {
            Image image = CreateImage(name, parent, position, size, LoadSprite(spriteName));
            image.material = Load<Material>(ProjectAssetBuilder.LightMaterialPath);
            image.color = color;
            return image;
        }

        /// <summary>Creates a button from one picture. It darkens when it cannot be used.</summary>
        public static Button CreatePictureButton(
            string name, Transform parent, Vector2 position, Vector2 size, string spriteName)
        {
            Image image = CreateImage(name, parent, position, size, LoadSprite(spriteName));
            image.raycastTarget = true;

            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.94f, 0.94f, 0.94f);
            colors.selectedColor = colors.normalColor;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            colors.disabledColor = new Color(0.62f, 0.58f, 0.68f);
            button.colors = colors;
            DisableKeyboardSelection(button);
            AddMotion(button);
            return button;
        }

        /// <summary>A plain dark button with a gold edge and words on it.</summary>
        public static Button CreateTextButton(
            string name, Transform parent, Vector2 position, Vector2 size, string words, float fontSize)
        {
            Button button = CreatePictureButton(name, parent, position, size, "Casino/Plate");
            CreateText("Words", button.transform, Vector2.zero, size, fontSize, Gold, words);
            return button;
        }

        private static void AddMotion(Selectable selectable)
        {
            SetField(selectable.gameObject.AddComponent<ButtonMotion>(), "_selectable", selectable);
        }

        // A clicked button normally stays selected, and Space would then press it again
        // instead of only pulling the lever.
        public static void DisableKeyboardSelection(Selectable selectable)
        {
            selectable.navigation = new Navigation { mode = Navigation.Mode.None };
        }
    }
}
