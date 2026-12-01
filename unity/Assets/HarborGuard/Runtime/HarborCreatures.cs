using System;
using UnityEngine;
namespace HarborGuard
{
    public sealed class HarborCreatures : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public string Name,HeadPath;
            public GameObject Prefab;
            public AnimationClip Movement;
            public int Triangles;
        }
        public Entry[] Creatures;
        public Entry Get(int kind)
        {
            if(Creatures==null||kind<0||kind>=Creatures.Length||Creatures[kind].Prefab==null)
                throw new InvalidOperationException("Creature assets not prepared. Run HarborCreatureArt.Prepare.");
            return Creatures[kind];
        }
    }
}
