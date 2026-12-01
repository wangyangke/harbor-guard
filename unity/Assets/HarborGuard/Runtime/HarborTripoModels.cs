using System;
using UnityEngine;

namespace HarborGuard
{
    // Editor-normalized Tripo models: pivots sit at the bottom centre and every prefab
    // is already scaled to its real in-world metre size, so runtime adds no scaling.
    public sealed class HarborTripoModels : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public string Id, HeadPath;
            public GameObject Prefab;
            public float Meters;
            public Vector3 Size;
            public int Triangles;
        }
        public Entry[] Models;
        public Entry Find(string id)
        {
            if (Models != null) foreach (var model in Models) if (model.Id == id) return model;
            return null;
        }
        public Entry Require(string id)
        {
            var entry = Find(id);
            if (entry == null || entry.Prefab == null)
                throw new InvalidOperationException("Missing Tripo model: " + id + ". Run Harbor Guard > Prepare playable scene.");
            return entry;
        }
    }
}
