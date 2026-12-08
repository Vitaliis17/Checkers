using System;
using UnityEngine;

namespace Checkers.AI
{
    [Serializable]
    internal sealed class AIResponse
    {
        [Serializable]
        private sealed class MoveEnvelope
        {
            public MoveChoice response = null;
        }

        public string response = string.Empty;

        public static AIResponse Read(string body)
        {
            MoveChoice choice;
            try
            {
                choice = JsonUtility.FromJson<MoveEnvelope>(body)?.response;
            }
            catch (ArgumentException)
            {
                return JsonUtility.FromJson<AIResponse>(body);
            }
            if (choice != null && choice.move != 0)
                return new AIResponse { response = JsonUtility.ToJson(choice) };

            return JsonUtility.FromJson<AIResponse>(body);
        }
    }

    [Serializable]
    internal sealed class MoveChoice
    {
        public int move = 0;
        public string explanation = string.Empty;
    }
}
