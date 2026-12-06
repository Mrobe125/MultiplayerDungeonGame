using System.Collections.Generic;
using UnityEngine;

namespace DungeonGame
{
    public class TauntTarget : MonoBehaviour
    {
        private static readonly List<TauntTarget> ActiveTargets = new List<TauntTarget>();

        [Header("Visual Feedback")]
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color tauntedColor = Color.red;

        [Header("Taunt Settings")]
        [SerializeField] private float defaultTauntDuration = 5f;

        private float _tauntTimer;
        private MaterialPropertyBlock _propBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public DungeonPlayer FocusedPlayer { get; private set; }
        public bool IsTaunted => _tauntTimer > 0f && FocusedPlayer != null;

        private void Awake()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponentInChildren<Renderer>();

            _propBlock = new MaterialPropertyBlock();
            SetColor(normalColor);
        }

        private void OnEnable()
        {
            if (!ActiveTargets.Contains(this))
                ActiveTargets.Add(this);
        }

        private void OnDisable()
        {
            ActiveTargets.Remove(this);
            ClearTaunt();
        }

        private void Update()
        {
            if (_tauntTimer <= 0f) return;

            _tauntTimer -= Time.deltaTime;
            if (_tauntTimer <= 0f)
                ClearTaunt();
        }

        public void ApplyTaunt(DungeonPlayer source, float duration)
        {
            FocusedPlayer = source;
            _tauntTimer = duration > 0f ? duration : defaultTauntDuration;
            SetColor(tauntedColor);
        }

        public void ClearTaunt()
        {
            FocusedPlayer = null;
            _tauntTimer = 0f;
            SetColor(normalColor);
        }

        public static void TauntAllInRadius(Vector3 center, float radius, DungeonPlayer source, float duration)
        {
            float radiusSqr = radius * radius;
            for (int i = 0; i < ActiveTargets.Count; i++)
            {
                TauntTarget target = ActiveTargets[i];
                if (target == null || !target.isActiveAndEnabled) continue;

                if ((target.transform.position - center).sqrMagnitude <= radiusSqr)
                    target.ApplyTaunt(source, duration);
            }
        }

        private void SetColor(Color color)
        {
            if (targetRenderer == null) return;

            targetRenderer.GetPropertyBlock(_propBlock);
            if (targetRenderer.sharedMaterial != null && targetRenderer.sharedMaterial.HasProperty(BaseColorId))
                _propBlock.SetColor(BaseColorId, color);
            else if (targetRenderer.sharedMaterial != null && targetRenderer.sharedMaterial.HasProperty(ColorId))
                _propBlock.SetColor(ColorId, color);

            targetRenderer.SetPropertyBlock(_propBlock);
        }
    }
}