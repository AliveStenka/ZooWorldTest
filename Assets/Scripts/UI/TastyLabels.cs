using System.Collections.Generic;
using UnityEngine;

namespace ZooWorld
{
    public class TastyLabels : MonoBehaviour
    {
        [SerializeField] TastyLabel labelPrefab;
        [SerializeField] RectTransform root;
        [SerializeField] Camera gameCamera;

        readonly List<TastyLabel> labels = new List<TastyLabel>();

        public void Show(Animal animal)
        {
            TastyLabel label = null;

            for (int i = 0; i < labels.Count; i++)
            {
                if (labels[i].Target == animal)
                {
                    label = labels[i];
                    break;
                }
            }

            if (label == null)
            {
                for (int i = 0; i < labels.Count; i++)
                {
                    if (!labels[i].Busy)
                    {
                        label = labels[i];
                        break;
                    }
                }
            }

            if (label == null)
            {
                label = Instantiate(labelPrefab, root);
                labels.Add(label);
            }

            label.Show(animal);
        }

        void LateUpdate()
        {
            for (int i = 0; i < labels.Count; i++)
                labels[i].Follow(gameCamera);
        }
    }
}
