using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace ZooWorld
{
    public class AnimalCatalog
    {
        public SpawnSettings Spawn { get; }

        readonly List<AnimalConfig> animals = new List<AnimalConfig>();
        readonly Dictionary<string, AnimalConfig> byId = new Dictionary<string, AnimalConfig>();
        readonly Dictionary<string, Animal> prefabs = new Dictionary<string, Animal>();

        public AnimalCatalog(string json)
        {
            var file = JsonConvert.DeserializeObject<GameConfigFile>(json);
            Spawn = file.spawn ?? new SpawnSettings();

            if (file.animals != null)
            {
                for (int i = 0; i < file.animals.Length; i++)
                {
                    var config = file.animals[i];
                    if (config.weight <= 0f)
                        continue;

                    animals.Add(config);
                    byId[config.id] = config;
                }
            }

            var found = Resources.LoadAll<Animal>("Animals");
            for (int i = 0; i < found.Length; i++)
            {
                var prefab = found[i];
                var id = prefab.name;
                if (id != prefab.SpeciesId)
                {
                    Debug.LogError("Prefab '" + id + "' has speciesId '" + prefab.SpeciesId + "'. The file name and speciesId need to match.");
                    continue;
                }

                if (!byId.ContainsKey(id))
                {
                    Debug.LogError("No json entry for prefab '" + id + "'");
                    continue;
                }

                prefabs[id] = prefab;
            }

            for (int i = 0; i < animals.Count; i++)
            {
                if (!prefabs.ContainsKey(animals[i].id))
                    Debug.LogError("No prefab for animal '" + animals[i].id + "'. Expected Resources/Animals/" + animals[i].id + ".prefab");
            }
        }

        public bool HasPrefab(string id)
        {
            return prefabs.ContainsKey(id);
        }

        public Animal GetPrefab(string id)
        {
            return prefabs[id];
        }

        public AnimalConfig GetConfig(string id)
        {
            return byId[id];
        }

        public AnimalConfig Roll()
        {
            float total = 0f;
            for (int i = 0; i < animals.Count; i++)
            {
                if (prefabs.ContainsKey(animals[i].id))
                    total += animals[i].weight;
            }

            if (total <= 0f)
                return null;

            float roll = Random.Range(0f, total);
            for (int i = 0; i < animals.Count; i++)
            {
                if (!prefabs.ContainsKey(animals[i].id))
                    continue;

                roll -= animals[i].weight;
                if (roll <= 0f)
                    return animals[i];
            }

            return animals[animals.Count - 1];
        }
    }
}
