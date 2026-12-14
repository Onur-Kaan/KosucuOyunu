using KosucuOyunu.Player;
using UnityEngine;

namespace KosucuOyunu.Gameplay
{
    /// <summary>Opens the finish gate (keyframed door animation with ease-in-out) when the runner gets close.</summary>
    public class FinishGate : MonoBehaviour
    {
        static readonly int OpenParam = Animator.StringToHash("Open");

        public RunnerController runner;
        public Animator doors;
        public float openWhenMetresLeft = 140f;

        bool opened;

        void Update()
        {
            if (opened) return;
            if (runner.Distance >= runner.spline.Length - openWhenMetresLeft)
            {
                opened = true;
                doors.SetTrigger(OpenParam);
            }
        }
    }
}
