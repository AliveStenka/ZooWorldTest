using System;

namespace ZooWorld
{
    public class DeathCounter
    {
        public int DeadPrey { get; private set; }
        public int DeadPredators { get; private set; }

        public event Action Changed;

        public void Register(int rank)
        {
            if (rank <= 0)
                DeadPrey++;
            else
                DeadPredators++;

            Changed?.Invoke();
        }
    }
}
