using System;
using UnityEngine;

namespace SantaLost
{
    public sealed class DifficultyService
    {
        readonly DifficultyProfile[] profiles = new DifficultyProfile[3];
        readonly SaveService save;

        public Difficulty Current => save.Data.settings.difficulty;
        public DifficultyProfile Profile => profiles[(int)Current];
        public event Action<DifficultyProfile> Changed;

        public DifficultyService(SaveService save)
        {
            this.save = save;
            for (int i = 0; i < profiles.Length; i++)
            {
                var d = (Difficulty)i;
                var asset = Resources.Load<DifficultyProfile>("Difficulty/" + d);
                profiles[i] = asset != null ? asset : DifficultyProfile.CreateDefault(d);
            }
        }

        public void Set(Difficulty d)
        {
            if (d == Current) return;
            save.Data.settings.difficulty = d;
            save.Write();
            Changed?.Invoke(Profile);
        }
    }
}
