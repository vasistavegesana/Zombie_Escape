using UnityEngine;

namespace ZombieEscape
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class LockedDoor2D : MonoBehaviour
    {
        [SerializeField] private string requiredKey = "ExitKey";
        private bool opened;
        private GameObject worldLabel;

        public void ConfigureWorldLabel(GameObject label)
        {
            worldLabel = label;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (opened || collision.collider.GetComponent<PlayerController2D>() == null)
            {
                return;
            }

            if (GameManager.Instance.HasKey(requiredKey))
            {
                opened = true;
                GameManager.Instance.NotifyGateOpened();
                if (worldLabel != null) Destroy(worldLabel);
                GetComponent<Collider2D>().enabled = false;
                GetComponent<SpriteRenderer>().color = new Color(0.25f, 0.8f, 0.35f, 0.28f);
                WorldDecomposer2D decomposer = FindFirstObjectByType<WorldDecomposer2D>();
                if (decomposer != null)
                {
                    decomposer.RequestRebuild();
                }
            }
            else
            {
                GameManager.Instance.ShowMessage("The security door is locked. Find the red key.");
            }
        }
    }
}
