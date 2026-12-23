using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>Two places on the table whose cards change over.</summary>
    public readonly struct CardSwap
    {
        public int First { get; }
        public int Second { get; }

        public CardSwap(int first, int second)
        {
            First = first;
            Second = second;
        }
    }

    /// <summary>
    /// Follow the Ace: three cards are shuffled face down and the player says where the ace went.
    /// The ace moves only when the player sees it move, so watching closely always wins.
    /// Each round has more swaps than the one before.
    /// </summary>
    public sealed class AceShuffle
    {
        public const int CardCount = 3;
        public const int RoundCount = 3;

        private const int SwapsInFirstRound = 4;
        private const int ExtraSwapsPerRound = 2;

        private readonly IRandomSource _random;

        /// <summary>Rounds won so far.</summary>
        public int RoundsWon { get; private set; }

        /// <summary>Where the ace lies, counted from the left.</summary>
        public int AcePlace { get; private set; }

        public bool IsWon => RoundsWon == RoundCount;

        public AceShuffle(IRandomSource random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>Puts the ace somewhere before the cards are turned over.</summary>
        public void Deal()
        {
            AcePlace = _random.Next(CardCount);
        }

        /// <summary>Shuffles the cards and returns every swap in order, for the screen to act out.</summary>
        public IReadOnlyList<CardSwap> Shuffle()
        {
            var swaps = new CardSwap[SwapsInFirstRound + ExtraSwapsPerRound * RoundsWon];
            for (int i = 0; i < swaps.Length; i++)
            {
                // Choosing the card that stays put is the same as choosing the two that move.
                int still = _random.Next(CardCount);
                swaps[i] = new CardSwap((still + 1) % CardCount, (still + 2) % CardCount);
                if (AcePlace != still)
                {
                    AcePlace = AcePlace == swaps[i].First ? swaps[i].Second : swaps[i].First;
                }
            }

            return swaps;
        }

        /// <summary>Checks the player's choice. A miss costs nothing: the same round is played again.</summary>
        public bool Guess(int place)
        {
            if (IsWon)
            {
                throw new InvalidOperationException("The challenge is already won.");
            }

            bool isRight = place == AcePlace;
            if (isRight)
            {
                RoundsWon++;
            }

            return isRight;
        }
    }
}
