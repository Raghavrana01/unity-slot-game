using UnityEngine;

namespace SlotGame
{
    /// <summary>Decides how loud a moment should be: more coins, more shaking and bigger words for bigger wins.</summary>
    public sealed class CasinoEffects : MonoBehaviour
    {
        private const float BigWin = 15f;
        private const float MegaWin = 50f;

        private static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
        private static readonly Color Cyan = new Color(0.2f, 0.95f, 1f);
        private static readonly Color Violet = new Color(0.6f, 0.3f, 1f);
        private static readonly Color Pink = new Color(1f, 0.25f, 0.7f);

        [SerializeField] private CoinShower _coins;
        [SerializeField] private ScreenShake _shake;
        [SerializeField] private MarqueeLights _lights;
        [SerializeField] private Banner _banner;
        [SerializeField] private SoundPlayer _sounds;
        [Tooltip("Rays that turn behind the machine.")]
        [SerializeField] private FadingLight _rays;
        [Tooltip("Coloured light around the edge of the screen.")]
        [SerializeField] private FadingLight _edge;
        [Tooltip("Light around the reel windows.")]
        [SerializeField] private FadingLight _reelGlow;

        /// <param name="betMultiple">The win divided by the bet.</param>
        public void Celebrate(float betMultiple)
        {
            _lights.Excite(2.5f);
            _rays.Show(Gold, 2.6f);
            _reelGlow.Show(Gold, 2.2f);
            _sounds.PlayCoins();
            if (betMultiple >= MegaWin)
            {
                Explode("MEGA WIN!", Pink, coins: 150, shake: 26f);
                _edge.Show(Gold, 3f);
            }
            else if (betMultiple >= BigWin)
            {
                Explode("BIG WIN!", Gold, coins: 70, shake: 18f);
            }
            else
            {
                _coins.Burst(18);
            }
        }

        /// <summary>Each double in a row is wilder than the last.</summary>
        public void Doubled(int winsInARow)
        {
            Color color = winsInARow % 2 == 0 ? Pink : Cyan;
            _lights.Excite(3f);
            _edge.Show(color, 1.6f);
            _sounds.PlayDoubled(winsInARow);
            _sounds.PlayCoins();
            Explode($"X{1 << winsInARow}", color, 30 * winsInARow, 9f * winsInARow);
        }

        public void AllIn()
        {
            _lights.Excite(4f);
            _rays.Show(Pink, 3.2f);
            _edge.Show(Pink, 3.6f);
            _shake.Shake(14f);
            _banner.Show("ALL IN", Pink);
        }

        public void Surprise(string words)
        {
            _lights.Excite(1.5f);
            _sounds.PlayCoins();
            _coins.Burst(12);
            _reelGlow.Show(Cyan, 1.6f);
            _banner.Show(words, Cyan);
        }

        /// <summary>The better the slice, the more coins. The wheel itself shows the prize in words.</summary>
        public void WheelPrize(int multiple)
        {
            _lights.Excite(2f);
            _coins.Burst(15 + 12 * multiple);
            _edge.Show(Gold, 1.6f);
            _sounds.PlayWheelPrize();
            _sounds.PlayCoins();
        }

        /// <summary>The player earned a fresh stack of chips.</summary>
        public void Comeback()
        {
            _lights.Excite(3f);
            _rays.Show(Gold, 3f);
            _sounds.PlayCoins();
            Explode("BACK IN THE GAME!", Gold, coins: 80, shake: 10f);
        }

        public void Bust()
        {
            _shake.Shake(18f);
            _edge.Show(new Color(0.75f, 0.05f, 0.12f), 1.4f);
            _banner.Show("BUSTED", new Color(1f, 0.35f, 0.4f));
        }

        public void Suspense(float seconds)
        {
            _lights.Excite(seconds);
            _edge.Show(Violet, seconds + 0.4f);
        }

        private void Explode(string words, Color color, int coins, float shake)
        {
            _coins.Burst(coins);
            _shake.Shake(shake);
            _banner.Show(words, color, 1.6f);
            if (shake >= 18f)
            {
                _sounds.PlayCheer();
            }
        }
    }
}
