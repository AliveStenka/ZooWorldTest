using UniDi;
using UnityEngine;
using UnityEngine.UI;

namespace ZooWorld
{
    public class DeathCounterView : MonoBehaviour
    {
        [SerializeField] Text preyLabel;
        [SerializeField] Text predatorLabel;

        DeathCounter counter;

        [Inject]
        public void Construct(DeathCounter counter)
        {
            this.counter = counter;
        }

        void Start()
        {
            counter.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (counter != null)
                counter.Changed -= Refresh;
        }

        void Refresh()
        {
            preyLabel.text = "Dead prey: " + counter.DeadPrey;
            predatorLabel.text = "Dead predators: " + counter.DeadPredators;
        }
    }
}
