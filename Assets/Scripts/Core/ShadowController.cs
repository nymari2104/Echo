using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Core
{
    public class ShadowController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;

        private readonly List<Vector2Int> _recordedPositions = new List<Vector2Int>();
        private int _maxSteps = 8;
        private int _playbackIndex = 0;
        private Coroutine _moveCoroutine;

        public Vector2Int? CurrentGridPos { get; private set; } = null;
        public bool IsActive { get; private set; } = false;
        public int PlaybackIndex => _playbackIndex;
        public int MaxSteps => _maxSteps;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            SetVisible(false);
        }

        public void Init(Vector2Int startPos, int maxSteps)
        {
            if (_moveCoroutine != null)
            {
                StopCoroutine(_moveCoroutine);
                _moveCoroutine = null;
            }
            _maxSteps = maxSteps;
            _recordedPositions.Clear();
            _recordedPositions.Add(startPos);
            _playbackIndex = 0;
            CurrentGridPos = null;
            IsActive = false;
            transform.localScale = new Vector3(0.75f, 0.75f, 1f);
            SetVisible(false);
        }

        public void RecordStep(Vector2Int newPlayerPos)
        {
            if (_recordedPositions.Count <= _maxSteps)
            {
                _recordedPositions.Add(newPlayerPos);
            }
        }

        public void AdvanceShadow(int currentStepCount)
        {
            if (currentStepCount > _maxSteps)
            {
                if (!IsActive)
                {
                    IsActive = true;
                    SetVisible(true);
                }

                if (_playbackIndex < _recordedPositions.Count)
                {
                    Vector2Int nextPos = _recordedPositions[_playbackIndex];
                    CurrentGridPos = nextPos;
                    Vector3 startWorld = transform.position;
                    Vector3 targetWorld = new Vector3(nextPos.x, nextPos.y, 0f);

                    if (gameObject.activeInHierarchy)
                    {
                        if (_moveCoroutine != null) StopCoroutine(_moveCoroutine);
                        _moveCoroutine = StartCoroutine(SlideRoutine(startWorld, targetWorld, 0.12f));
                    }
                    else
                    {
                        transform.position = targetWorld;
                    }
                    _playbackIndex++;
                }
            }
        }

        private IEnumerator SlideRoutine(Vector3 start, Vector3 end, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(start, end, smoothT);
                yield return null;
            }
            transform.position = end;
            _moveCoroutine = null;
        }

        public void SetVisible(bool visible)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) spriteRenderer.enabled = visible;
        }
    }
}
