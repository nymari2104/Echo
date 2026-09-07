using UnityEngine;
using UnityEngine.UI;
using Echo.Core;

namespace Echo.UI
{
    public class VirtualDPadUI : MonoBehaviour
    {
        [SerializeField] private Button upButton;
        [SerializeField] private Button downButton;
        [SerializeField] private Button leftButton;
        [SerializeField] private Button rightButton;

        private PlayerController _player;

        private void Start()
        {
            _player = FindFirstObjectByType<PlayerController>();

            if (upButton != null) upButton.onClick.AddListener(() => SendMove(Vector2Int.up));
            if (downButton != null) downButton.onClick.AddListener(() => SendMove(Vector2Int.down));
            if (leftButton != null) leftButton.onClick.AddListener(() => SendMove(Vector2Int.left));
            if (rightButton != null) rightButton.onClick.AddListener(() => SendMove(Vector2Int.right));
        }

        public void BindPlayer(PlayerController player)
        {
            _player = player;
        }

        private void SendMove(Vector2Int dir)
        {
            if (_player == null) _player = FindFirstObjectByType<PlayerController>();
            if (_player != null)
            {
                _player.MoveInDirection(dir);
            }
        }
    }
}
