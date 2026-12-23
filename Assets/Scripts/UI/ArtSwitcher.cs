using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// Changes the scene between the two sets of pictures and remembers the choice. Parts that belong
    /// to one set are switched on and off, and shared parts such as buttons move to fit the machine.
    /// </summary>
    public sealed class ArtSwitcher : MonoBehaviour
    {
        private const string SavedStyle = "ArtStyle";

        [SerializeField] private GameObject[] _casinoOnly;
        [SerializeField] private GameObject[] _originalOnly;
        [SerializeField] private StyledPlace[] _places;

        public ArtStyle Style { get; private set; }

        private void Awake()
        {
            Style = PlayerPrefs.GetInt(SavedStyle, 0) == (int)ArtStyle.Original ? ArtStyle.Original : ArtStyle.Casino3D;
        }

        public void Choose(ArtStyle style)
        {
            Style = style;
            PlayerPrefs.SetInt(SavedStyle, (int)style);
            PlayerPrefs.Save();
        }

        public void Show()
        {
            foreach (GameObject part in _casinoOnly)
            {
                part.SetActive(Style == ArtStyle.Casino3D);
            }

            foreach (GameObject part in _originalOnly)
            {
                part.SetActive(Style == ArtStyle.Original);
            }

            foreach (StyledPlace place in _places)
            {
                place.Show(Style);
            }
        }
    }
}
