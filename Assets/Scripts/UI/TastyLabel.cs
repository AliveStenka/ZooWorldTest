using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace ZooWorld
{
    public class TastyLabel : MonoBehaviour
    {
        [SerializeField] Text label;
        [SerializeField] float duration = 1f;
        [SerializeField] float lift = 42f;

        Animal target;
        int version;

        public Animal Target => target;
        public bool Busy => target != null;

        public void Show(Animal animal)
        {
            target = animal;
            label.text = "Tasty!";
            gameObject.SetActive(true);
            version++;
            HideAfter(version).Forget();
        }

        public void Follow(Camera gameCamera)
        {
            if (target == null)
                return;

            if (!target.IsAlive)
            {
                Hide();
                return;
            }

            var screen = gameCamera.WorldToScreenPoint(target.transform.position);
            if (screen.z < 0f)
            {
                Hide();
                return;
            }

            screen.y -= lift;
            transform.position = screen;
        }

        async UniTaskVoid HideAfter(int shownVersion)
        {
            await UniTask.WaitForSeconds(duration);
            if (shownVersion != version)
                return;

            Hide();
        }

        void Hide()
        {
            version++;
            target = null;
            gameObject.SetActive(false);
        }
    }
}
