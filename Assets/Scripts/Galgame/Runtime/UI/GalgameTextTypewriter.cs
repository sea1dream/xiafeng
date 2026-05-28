using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GalgameFramework
{
    internal sealed class GalgameTextTypewriter
    {
        private Coroutine coroutine;
        private string fullText = string.Empty;

        public bool IsTyping { get; private set; }

        public void Start(MonoBehaviour owner, Text target, string text, float lettersPerSecond)
        {
            fullText = text ?? string.Empty;
            Stop(owner);

            if (lettersPerSecond <= 0f)
            {
                Complete(owner, target);
                return;
            }

            if (owner == null)
            {
                Complete(owner, target);
                return;
            }

            coroutine = owner.StartCoroutine(TypeText(target, lettersPerSecond));
        }

        public void Complete(MonoBehaviour owner, Text target)
        {
            Stop(owner);
            if (target != null)
            {
                target.text = fullText;
            }
        }

        public void Stop(MonoBehaviour owner)
        {
            if (owner != null && coroutine != null)
            {
                owner.StopCoroutine(coroutine);
            }

            coroutine = null;
            IsTyping = false;
        }

        private IEnumerator TypeText(Text target, float lettersPerSecond)
        {
            IsTyping = true;
            if (target != null)
            {
                target.text = string.Empty;
            }

            var delay = 1f / Mathf.Max(1f, lettersPerSecond);
            for (var i = 0; i < fullText.Length; i++)
            {
                if (target != null)
                {
                    target.text = fullText.Substring(0, i + 1);
                }

                yield return new WaitForSeconds(delay);
            }

            coroutine = null;
            IsTyping = false;
        }
    }
}
