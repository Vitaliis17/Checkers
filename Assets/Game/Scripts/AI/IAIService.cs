using System;
using System.Collections;

namespace Checkers.AI
{
    public interface IAIService
    {
        IEnumerator SendRequest(string prompt, Action<string> onSuccess, Action<string> onError);
    }
}
