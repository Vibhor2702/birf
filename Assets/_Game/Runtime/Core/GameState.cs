using System;

namespace SantaLost
{
    public enum CharacterId { LankyWebSlinger = 0, CyberDriver = 1, KungFuCat = 2, BabySmash = 3 }

    public enum GamePhase { Title, Hub, Level, Finale }

    /// <summary>State of the current run. Anything that must survive a reload lives in SaveData instead.</summary>
    public sealed class GameState
    {
        public GamePhase Phase { get; private set; } = GamePhase.Title;
        public CharacterId Character { get; private set; } = CharacterId.KungFuCat;

        public event Action<GamePhase> PhaseChanged;
        public event Action<CharacterId> CharacterChanged;

        /// <summary>Characters are locked while a level is running.</summary>
        public bool CanChangeCharacter => Phase == GamePhase.Title || Phase == GamePhase.Hub;

        public void SetPhase(GamePhase phase)
        {
            if (phase == Phase) return;
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }

        public bool TrySetCharacter(CharacterId id, bool force = false)
        {
            if (!force && !CanChangeCharacter) return false;
            if (id == Character) return true;
            Character = id;
            CharacterChanged?.Invoke(id);
            return true;
        }
    }
}
