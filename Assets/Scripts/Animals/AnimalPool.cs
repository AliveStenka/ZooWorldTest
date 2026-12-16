using System.Collections.Generic;
using UniDi;
using UnityEngine;

namespace ZooWorld
{
    public class AnimalPool
    {
        readonly DiContainer container;
        readonly AnimalCatalog catalog;
        readonly Transform root;
        readonly Dictionary<string, Stack<Animal>> free = new Dictionary<string, Stack<Animal>>();

        public AnimalPool(DiContainer container, AnimalCatalog catalog, Transform root)
        {
            this.container = container;
            this.catalog = catalog;
            this.root = root;
        }

        public Animal Get(string id, Vector3 position)
        {
            if (!free.TryGetValue(id, out var stack))
            {
                stack = new Stack<Animal>();
                free[id] = stack;
            }

            Animal animal;
            if (stack.Count > 0)
            {
                animal = stack.Pop();
            }
            else
            {
                var prefab = catalog.GetPrefab(id);
                var instance = container.InstantiatePrefab(prefab.gameObject, root);
                animal = instance.GetComponent<Animal>();
            }

            animal.gameObject.SetActive(false);
            animal.transform.SetParent(null);
            animal.transform.SetPositionAndRotation(position, Quaternion.identity);
            animal.Prepare(catalog.GetConfig(id));
            animal.gameObject.SetActive(true);
            return animal;
        }

        public void Release(Animal animal)
        {
            animal.gameObject.SetActive(false);
            animal.transform.SetParent(root);

            if (!free.TryGetValue(animal.SpeciesId, out var stack))
            {
                stack = new Stack<Animal>();
                free[animal.SpeciesId] = stack;
            }

            stack.Push(animal);
        }
    }
}
