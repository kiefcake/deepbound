using System;
using UnityEngine;

namespace Deepbound.Art
{
    // Written by ArtBaker.BakeReducedModels, one per entry of ModelBudgets.
    public sealed class ReducedModel : ScriptableObject
    {
        [Serializable]
        public struct Part
        {
            public Mesh Mesh;
            public string Material;
            public Matrix4x4 Local;
        }

        public int Budget;
        public string Source;
        public Part[] Parts;

        public int Triangles
        {
            get
            {
                int n = 0;
                foreach (var p in Parts) n += WornLod.Triangles(p.Mesh);
                return n;
            }
        }
    }
}
