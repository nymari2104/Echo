using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    public class StepIndicatorUI : MonoBehaviour
    {
        [SerializeField] private List<Image> stepCircles = new List<Image>();
        [SerializeField] private Color emptyColor = new Color(0.2f, 0.2f, 0.3f, 0.8f);
        [SerializeField] private Color recordedColor = new Color(0f, 0.95f, 1f, 1f);
        [SerializeField] private Color activeShadowColor = new Color(1f, 0.3f, 0.3f, 1f);

        private void Awake()
        {
            if (stepCircles == null || stepCircles.Count == 0)
            {
                stepCircles = new List<Image>(GetComponentsInChildren<Image>());
            }
        }

        public void Setup(int totalSteps)
        {
            if (stepCircles == null || stepCircles.Count == 0)
            {
                stepCircles = new List<Image>(GetComponentsInChildren<Image>());
            }

            for (int i = 0; i < stepCircles.Count; i++)
            {
                stepCircles[i].gameObject.SetActive(i < totalSteps);
                stepCircles[i].color = emptyColor;
            }
        }

        public void UpdateIndicators(int playerStepCount, int shadowPlaybackIndex, int maxSteps)
        {
            if (stepCircles == null || stepCircles.Count == 0)
            {
                stepCircles = new List<Image>(GetComponentsInChildren<Image>());
            }

            for (int i = 0; i < stepCircles.Count; i++)
            {
                if (stepCircles[i] == null || !stepCircles[i].gameObject.activeSelf) continue;

                if (playerStepCount <= maxSteps)
                {
                    stepCircles[i].color = (i < playerStepCount) ? recordedColor : emptyColor;
                }
                else
                {
                    if (i < shadowPlaybackIndex - 1)
                    {
                        stepCircles[i].color = activeShadowColor;
                    }
                    else
                    {
                        stepCircles[i].color = recordedColor;
                    }
                }
            }
        }
    }
}
