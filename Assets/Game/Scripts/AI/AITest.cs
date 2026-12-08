using UnityEngine;

namespace Checkers.AI
{
    [DisallowMultipleComponent]
    public sealed class AITest : MonoBehaviour
    {
        [SerializeField] private CloudAIService _aiService;

        private void Start()
        {
            if (_aiService == null)
                _aiService = GetComponent<CloudAIService>();

            if (_aiService == null)
            {
                Debug.LogError("Assign a CloudAIService to AITest.", this);
                return;
            }

            IAIService service = _aiService;
            StartCoroutine(service.SendRequest(
                "Почему важно контролировать центр доски?",
                response => Debug.Log($"Подключение к Cloudflare Worker успешно. Всё в порядке.\nОтвет ИИ: {response}", this),
                error => Debug.LogError(error, this)));
        }
    }
}
