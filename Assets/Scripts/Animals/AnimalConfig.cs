namespace ZooWorld
{
    public class SpawnSettings
    {
        public float minInterval = 1f;
        public float maxInterval = 2f;
    }

    public class AnimalConfig
    {
        public string id;
        public int rank;
        public string movement;
        public float weight = 1f;

        public float speed;
        public float turnInterval;

        public float jumpInterval;
        public float jumpDistance;
        public float jumpDuration;
        public float jumpHeight;
    }

    public class GameConfigFile
    {
        public SpawnSettings spawn;
        public AnimalConfig[] animals;
    }
}
