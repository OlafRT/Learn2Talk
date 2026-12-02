using System;
using Learn2Talk.Communication;
using UnityEngine;

namespace Learn2Talk.Prototype
{
    [RequireComponent(typeof(SimpleThirdPersonController))]
    public sealed class FartJumpUnlock : MonoBehaviour
    {
        [SerializeField] private PlayerVocabulary vocabulary;
        [SerializeField] private SimpleThirdPersonController movement;
        public void Configure(PlayerVocabulary words, SimpleThirdPersonController controller)
        {
            if (isActiveAndEnabled && vocabulary != null) vocabulary.Changed -= Refresh;
            vocabulary = words; movement = controller;
            if (isActiveAndEnabled) Bind();
        }
        private void OnEnable()
        { if (movement == null) movement = GetComponent<SimpleThirdPersonController>(); Bind(); }
        private void Bind()
        {
            if (vocabulary != null) { vocabulary.Initialize(); vocabulary.Changed += Refresh; }
            Refresh();
        }
        private void OnDisable()
        { if (vocabulary != null) vocabulary.Changed -= Refresh; if (movement != null) movement.SetDoubleJumpUnlocked(false); }
        private void Refresh()
        {
            bool learned = false;
            if (vocabulary != null)
                foreach (var word in vocabulary.Database.words)
                    if (string.Equals(word.text, "fart", StringComparison.OrdinalIgnoreCase) && vocabulary.Knows(word)) { learned = true; break; }
            if (movement != null) movement.SetDoubleJumpUnlocked(learned);
        }
    }
}
