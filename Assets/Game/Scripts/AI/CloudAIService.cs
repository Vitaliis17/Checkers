using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Checkers.AI
{
    [DisallowMultipleComponent]
    public sealed class CloudAIService : MonoBehaviour, IAIService
    {
        private const int MaxPromptLength = 4000;
        private const int TimeoutSeconds = 8;

        [SerializeField] private string _apiUrl;

        public IEnumerator SendRequest(string prompt, Action<string> onSuccess, Action<string> onError)
        {
            if (string.IsNullOrWhiteSpace(prompt) || prompt.Length > MaxPromptLength)
            {
                onError?.Invoke($"Enter a prompt with 1 to {MaxPromptLength} characters.");
                yield break;
            }

            if (!Uri.TryCreate(_apiUrl, UriKind.Absolute, out Uri endpoint) ||
                endpoint.Scheme != Uri.UriSchemeHttps)
            {
                onError?.Invoke("Set the Cloudflare Worker HTTPS URL in CloudAIService.");
                yield break;
            }

            string json = JsonUtility.ToJson(new AIRequest { prompt = prompt });
            using var request = new UnityWebRequest(endpoint.AbsoluteUri, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = TimeoutSeconds
            };
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                string error = request.responseCode > 0
                    ? $"Cloudflare Worker returned HTTP {request.responseCode} ({request.error})."
                    : $"Cloudflare Worker request failed ({request.error}).";
                onError?.Invoke(error);
                yield break;
            }

            string body = request.downloadHandler.text;
            AIResponse envelope;
            try
            {
                envelope = AIResponse.Read(body);
            }
            catch (ArgumentException)
            {
                onError?.Invoke("Cloudflare Worker returned invalid JSON.");
                yield break;
            }

            if (string.IsNullOrWhiteSpace(envelope?.response))
            {
                onError?.Invoke("Cloudflare Worker returned no AI response.");
                yield break;
            }

            onSuccess?.Invoke(envelope.response);
        }
    }
}
