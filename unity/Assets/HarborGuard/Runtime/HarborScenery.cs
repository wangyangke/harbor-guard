using System;
using UnityEngine;

namespace HarborGuard
{
    // Editor-normalized, bottom-centered models; no file loading or material conversion at runtime.
    public sealed class HarborScenery : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public string Id;
            public GameObject Prefab;
            public Vector3 Size;
        }
        public Entry[] Models;
        public Entry Find(string id)
        {
            if (Models != null) foreach (var model in Models) if (model.Id == id) return model;
            throw new InvalidOperationException("Missing harbor scenery: " + id + ". Run Harbor Guard > Prepare playable scene.");
        }
    }
}
