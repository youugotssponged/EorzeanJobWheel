using System;
using System.Collections.Generic;
using EorzeanJobWheel.Models;

namespace EorzeanJobWheel.Services
{
    /// <summary>
    /// Drives the wheel's rotation. Rotation is measured in "segments travelled"
    /// past the pointer, so the segment under the pointer is floor(Position) mod count.
    /// The wheel only ever moves forward apart from small rocks during the teeter.
    ///
    /// The winner is picked up front, so the animation never changes the result.
    /// A spin is a list of moves played in order:
    ///  - Main spin: several full turns, easing out.
    ///  - Teeter (optional), randomly one of:
    ///      TipOver: crawls up to the edge of the winner from the job before it,
    ///               rocks back, then tips over onto the winner.
    ///      HoldOn:  already on the winner, crawls towards the next job,
    ///               hangs on the edge, and stops just short.
    ///  - Settle: eases to its resting place inside the winner.
    /// </summary>
    public sealed class WheelSpinner
    {
        private enum Easing
        {
            OutQuart,
            OutCubic,
            InOutSine,
        }

        private readonly record struct Move(float To, float Duration, Easing Easing);

        /// <summary>
        /// How dramatic the teeter is.
        /// PauseScale: length of each pause. PauseVariation: random ± on each pause.
        /// RockChance: chance of each rock back. MaxRocks: most rocks in one teeter.
        /// </summary>
        private readonly record struct TensionProfile(float PauseScale, float PauseVariation, float RockChance, int MaxRocks)
        {
            public static TensionProfile For(Tension tension) => tension switch
            {
                Tension.Calm => new(0.6f, 0.15f, 0.2f, 1),
                Tension.Dramatic => new(1.4f, 0.45f, 0.85f, 2),
                _ => new(1.0f, 0.35f, 0.5f, 1),
            };
        }

        private readonly Random _random = new();
        private TensionProfile _profile = TensionProfile.For(Tension.Normal);
        private readonly List<Move> _moves = [];

        private int _moveIndex;
        private float _moveFrom;
        private float _moveElapsed;

        public float Position { get; private set; }
        public bool IsSpinning { get; private set; }
        public int TargetIndex { get; private set; } = -1;

        public event Action<int>? Landed;

        public int CurrentIndex(int count)
        {
            if (count <= 0)
            {
                return -1;
            }

            var idx = (int)MathF.Floor(Position) % count;
            return idx < 0 ? idx + count : idx;
        }

        public void Spin(int count, float mainDuration, bool teeter, Tension tension)
        {
            if (IsSpinning || count <= 0)
            {
                return;
            }

            TargetIndex = _random.Next(count);
            mainDuration = Math.Max(1f, mainDuration);
            _profile = TensionProfile.For(tension);

            // The target's leading edge, a few full turns ahead
            var fullTurns = _random.Next(4, 7);
            var start = Position;
            var edge = (MathF.Floor(start / count) * count) + TargetIndex;
            while (edge - start < fullTurns * count)
            {
                edge += count;
            }

            _moves.Clear();

            if (!teeter)
            {
                // Just slow down and stop somewhere inside the winner
                _moves.Add(new Move(edge + RandomRange(0.15f, 0.85f), mainDuration, Easing.OutQuart));
            }
            else if (_random.Next(2) == 0)
            {
                AddTipOver(edge, mainDuration);
            }
            else
            {
                AddHoldOn(edge, mainDuration);
            }

            _moveIndex = 0;
            _moveFrom = start;
            _moveElapsed = 0f;
            IsSpinning = true;
        }

        // Comes from the job before the winner and only just makes it over the edge
        private void AddTipOver(float edge, float mainDuration)
        {
            _moves.Add(new Move(edge - RandomRange(0.3f, 0.45f), mainDuration, Easing.OutQuart));
            _moves.Add(new Move(edge - RandomRange(0.03f, 0.08f), Pause(0.85f), Easing.InOutSine)); // creep up to the edge

            var rocks = RollRocks();
            for (var i = 0; i < rocks; i++)
            {
                _moves.Add(new Move(edge - RandomRange(0.12f, 0.22f), Pause(0.5f), Easing.InOutSine)); // rock back
                _moves.Add(new Move(edge - RandomRange(0.02f, 0.05f), Pause(0.6f), Easing.InOutSine)); // creep up again
            }

            _moves.Add(new Move(edge + RandomRange(0.06f, 0.12f), Pause(0.45f), Easing.InOutSine)); // tip over
            _moves.Add(new Move(edge + RandomRange(0.2f, 0.4f), 0.6f, Easing.OutCubic)); // settle
        }

        // Already on the winner, crawls towards the next job and stops just short of it
        private void AddHoldOn(float edge, float mainDuration)
        {
            var exit = edge + 1f;
            _moves.Add(new Move(exit - RandomRange(0.45f, 0.65f), mainDuration, Easing.OutQuart));
            _moves.Add(new Move(exit - RandomRange(0.03f, 0.07f), Pause(1.0f), Easing.InOutSine)); // crawl to the brink

            var rocks = RollRocks();
            for (var i = 0; i < rocks; i++)
            {
                _moves.Add(new Move(exit - RandomRange(0.12f, 0.2f), Pause(0.5f), Easing.InOutSine)); // rock back
                _moves.Add(new Move(exit - RandomRange(0.02f, 0.05f), Pause(0.7f), Easing.InOutSine)); // nearly goes over
            }

            _moves.Add(new Move(exit - RandomRange(0.1f, 0.18f), 0.7f, Easing.OutCubic)); // falls back and stops
        }

        // How many times the wheel rocks back before deciding. Each further rock needs another lucky roll.
        private int RollRocks()
        {
            var rocks = 0;
            while (rocks < _profile.MaxRocks && _random.NextDouble() < _profile.RockChance)
            {
                rocks++;
            }

            return rocks;
        }

        public void Update(float deltaTime)
        {
            if (!IsSpinning)
            {
                return;
            }

            _moveElapsed += deltaTime;

            while (_moveIndex < _moves.Count)
            {
                var move = _moves[_moveIndex];
                if (_moveElapsed < move.Duration)
                {
                    var t = Ease(move.Easing, _moveElapsed / move.Duration);
                    Position = _moveFrom + ((move.To - _moveFrom) * t);
                    return;
                }

                _moveElapsed -= move.Duration;
                _moveFrom = move.To;
                _moveIndex++;
            }

            Position = _moveFrom;
            IsSpinning = false;
            Landed?.Invoke(TargetIndex);
        }

        private float RandomRange(float min, float max) => min + ((float)_random.NextDouble() * (max - min));

        // Scale each teeter pause by the tension level, and vary it so no two teeters feel the same
        private float Pause(float seconds)
            => seconds * _profile.PauseScale * RandomRange(1f - _profile.PauseVariation, 1f + _profile.PauseVariation);

        private static float Ease(Easing easing, float t) => easing switch
        {
            Easing.OutQuart => 1f - MathF.Pow(1f - t, 4f),
            Easing.OutCubic => 1f - MathF.Pow(1f - t, 3f),
            _ => -(MathF.Cos(MathF.PI * t) - 1f) / 2f,
        };
    }
}
