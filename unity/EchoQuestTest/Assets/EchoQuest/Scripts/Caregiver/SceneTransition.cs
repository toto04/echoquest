using System;

namespace EchoQuest.Caregiver
{
    public sealed class SceneTransition
    {
        public bool AtEnd { get; private set; }
        public bool Counting { get; private set; }
        public bool Requested { get; private set; }
        public float Remaining { get; private set; }
        public void Begin(bool automatic)
        {
            AtEnd = true; Counting = automatic; Requested = false; Remaining = 5;
        }
        public void Cancel() => Counting = false;
        public bool Request()
        {
            if (!AtEnd || Requested) return false;
            Requested = true; Counting = false; return true;
        }
        public void Tick(float elapsed)
        {
            if (!Counting) return;
            Remaining = Math.Max(0, Remaining - Math.Max(0, elapsed));
            if (Remaining <= 0) Request();
        }
        public void Clear()
        { AtEnd = Counting = Requested = false; Remaining = 0; }
    }
}
