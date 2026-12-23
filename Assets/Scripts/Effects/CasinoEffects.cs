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
        private static readonly Color Pink = new Color(1f, 0.25f, 0.7f);

        [SerializeField] private CoinShower _coins;
        [SerializeField] private ScreenShake _shake;
        [SerializeField] private MarqueeLights _lights;
        [SerializeField] private Banner _banner;
        [SerializeField] private SoundPlayer _sounds;

        /// <param name="betMultiple">The win divided by the bet.</param>
        public void Celebrate(float betMultiple)
        {
            _lights.Excite(2.5f);
            _sounds.PlayCoins();
            if (betMultiple >= MegaWin)
            {
                Explode("MEGA WIN!", Pink, coins: 150, shake: 34f);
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
            _lights.Excite(3f);
            _sounds.PlayCoins();
            Explode($"X{1 << winsInARow}", winsInARow % 2 == 0 ? Pink : Cyan, 30 * winsInARow, 12f * winsInARow);
        }

        public void AllIn()
        {
            _lights.Excite(4f);
            _shake.Shake(16f);
            _banner.Show("ALL IN", Pink);
        }

        public void Surprise(string words)
        {
            _lights.Excite(1.5f);
            _sounds.PlayCoins();
            _coins.Burst(12);
            _banner.Show(words, Cyan);
        }

        public void Bust()
        {
            _shake.Shake(24f);
            _banner.Show("BUSTED", Color.white);
        }

        public void Suspense(float seconds)
        {
            _lights.Excite(seconds);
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
