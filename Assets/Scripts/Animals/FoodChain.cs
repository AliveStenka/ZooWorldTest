using UnityEngine;

namespace ZooWorld
{
    public class FoodChain
    {
        const float EvenChance = 0.5f;

        public Animal PickLoser(Animal a, Animal b)
        {
            if (a.Rank != b.Rank)
                return a.Rank < b.Rank ? a : b;

            // Same step of the chain. The bottom just bumps. Anyone above fights it out.
            if (a.Rank <= 0)
                return null;

            return Random.value < EvenChance ? a : b;
        }
    }
}
