using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Reclaim.EditorTools
{
    /// <summary>
    /// Tiling das texturas fotográficas (Art/Blender/scripts/texturas_fotos.py): o UV das peças cobre
    /// ESCALA metros por repetição e a foto cobre o tamanho real dela; a razão vem em photo_tiling.json.
    /// </summary>
    public static class PhotoTiling
    {
        private const string JsonPath = "Assets/Art/Buildings/Textures/photo_tiling.json";

        [Serializable]
        private class Entry
        {
            public string family;
            public float scale;
        }

        [Serializable]
        private class Manifest
        {
            public Entry[] items;
        }

        private static Dictionary<string, float> _scales;

        public static Vector2 For(string family)
        {
            if (_scales == null)
            {
                _scales = new Dictionary<string, float>();
                if (File.Exists(JsonPath))
                {
                    Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(JsonPath));
                    foreach (Entry entry in manifest.items)
                    {
                        _scales[entry.family] = entry.scale;
                    }
                }
            }

            return family != null && _scales.TryGetValue(family, out float s) ? new Vector2(s, s) : Vector2.one;
        }

        /// <summary>Esquece o cache (o JSON pode ter mudado desde a última montagem).</summary>
        public static void Reload()
        {
            _scales = null;
        }
    }
}
