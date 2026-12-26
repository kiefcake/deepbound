using UnityEngine;

namespace Deepbound.Art
{
    public static class TavernMusic
    {
        public const string Folder = "Audio/Music/Tavern/";

        public class Song
        {
            public string Name;
            public string Clip;
            public float Beat;
        }

        public static readonly Song[] Songs =
        {
            new Song { Name = "The Old Tower Inn", Clip = "tavern_old_tower_inn", Beat = 60f / 86f },
            new Song { Name = "King's Feast", Clip = "tavern_kings_feast", Beat = 60f / 108f },
            new Song { Name = "Minstrel Dance", Clip = "tavern_minstrel_dance", Beat = 60f / 86f },
            new Song { Name = "Rejoicing", Clip = "tavern_rejoicing", Beat = 60f / 69f },
        };

        private static readonly AudioClip[] clips = new AudioClip[Songs.Length];

        public static AudioClip Clip(int i)
        {
            i = Mathf.Clamp(i, 0, Songs.Length - 1);
            if (clips[i] == null) clips[i] = Resources.Load<AudioClip>(Folder + Songs[i].Clip);
            return clips[i];
        }
    }
}
