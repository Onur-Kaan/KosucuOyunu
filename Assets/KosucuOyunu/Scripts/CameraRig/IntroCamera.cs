using System;
using System.Collections;
using UnityEngine;

namespace KosucuOyunu.CameraRig
{
    /// <summary>
    /// Plays the keyframed camera fly-in (an AnimationClip with ease-in/ease-out curves)
    /// on a separate camera, then hands over to the gameplay camera.
    /// </summary>
    public class IntroCamera : MonoBehaviour
    {
        public Camera introCamera;
        public Animator introAnimator;
        public FollowCamera gameplayCamera;
        public float duration = 4f;

        Action onFinished;
        Coroutine routine;

        public void Play(Action finished)
        {
            onFinished = finished;
            introCamera.enabled = true;
            gameplayCamera.GetComponent<Camera>().enabled = false;
            routine = StartCoroutine(WaitAndFinish());
        }

        public void Skip()
        {
            if (routine == null) return;
            StopCoroutine(routine);
            Finish();
        }

        IEnumerator WaitAndFinish()
        {
            yield return new WaitForSeconds(duration);
            Finish();
        }

        void Finish()
        {
            routine = null;
            introAnimator.enabled = false;
            introCamera.enabled = false;
            gameplayCamera.GetComponent<Camera>().enabled = true;
            gameplayCamera.SnapToTarget();
            onFinished?.Invoke();
        }
    }
}
