using UnityEngine;
using UnityEngine.Events;

namespace Learn2Talk.Communication
{
    public sealed class WordPickup : MonoBehaviour
    {
        [SerializeField] private WordDefinition word;
        [SerializeField] private PlayerVocabulary vocabulary;
        [SerializeField] private UnityEvent onLearned = new UnityEvent();
        public void Discover()
        {
            if (vocabulary != null && vocabulary.Learn(word)) onLearned.Invoke();
        }
        private void OnTriggerEnter(Collider other)
        {
            if (vocabulary != null && other.GetComponentInParent<PlayerVocabulary>() == vocabulary) Discover();
        }
    }
}
