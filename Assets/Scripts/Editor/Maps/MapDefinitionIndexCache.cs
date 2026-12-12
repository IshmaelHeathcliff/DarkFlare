using UnityEditor;
using UnityEngine;

namespace DarkFlare.Editor
{
    [FilePath("Library/DarkFlare/MapDefinitionIndex.asset", FilePathAttribute.Location.ProjectFolder)]
    sealed class MapDefinitionIndexCache : ScriptableSingleton<MapDefinitionIndexCache>
    {
        [SerializeField]
        Hash128 _hash;

        public Hash128 Hash => _hash;

        public void Store(Hash128 hash)
        {
            _hash = hash;
            Save(false);
        }
    }
}
