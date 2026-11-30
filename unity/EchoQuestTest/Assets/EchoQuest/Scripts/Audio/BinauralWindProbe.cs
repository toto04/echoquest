using System;
using System.Collections;
using EchoQuest.Story;
using UnityEngine;

namespace EchoQuest.Audio
{
    /// <summary>Isolated headphone check. The same mono wind is replayed at equal distance in each direction.</summary>
    public sealed class BinauralWindProbe : MonoBehaviour
    {
        public StoryPlayer player;
        public AudioClip wind;
        public ListenerRecorder recorder;
        public string Status { get; private set; } = "Pronto";
        public bool Finished { get; private set; }
        public string Recording { get; private set; }
        public bool record = true;
        public bool binaural = true;
        private SpatialSource m_Source;
        private bool m_OverlayVisible;
        private bool m_OverlayHidden;

        private IEnumerator Start()
        {
            yield return null; // let the story player's Start and Steam Audio's scene listener update finish
            if (!BinauralAudio.Available)
            {
                Status = "Resa binaurale non disponibile: controlla spatializer e uscita stereo.";
                yield break;
            }
            if (wind == null || wind.channels != 1 || player == null || player.listener == null)
            {
                Status = "La prova richiede una sorgente mono e un ascoltatore.";
                yield break;
            }
            if (EchoQuest.DebugUi.DebugOverlay.Instance != null)
            {
                m_OverlayVisible = EchoQuest.DebugUi.DebugOverlay.Instance.visible;
                m_OverlayHidden = true;
                EchoQuest.DebugUi.DebugOverlay.Instance.visible = false;
            }
            BinauralAudio.SetListener(player.listener);
            if (record) recorder.StartRecording();
            // Each 3-second slot starts a fresh copy of the wind: same content, gain and distance.
            foreach (var direction in new[] { ("Davanti", 0f), ("Destra", 90f), ("Dietro", 180f), ("Sinistra", 270f) })
            {
                Status = direction.Item1;
                Spawn(direction.Item2, 0, 0);
                yield return new WaitForSecondsRealtime(2.5f);
                m_Source.Stop();
                yield return new WaitForSecondsRealtime(0.5f);
            }
            Status = "Giro completo: davanti → destra → dietro → sinistra → davanti";
            Spawn(0, 360, 12);
            yield return new WaitForSecondsRealtime(12);
            m_Source.Stop();
            if (record) Recording = recorder.StopAndSave();
            Finished = true;
            Status = "Prova finita. Ripeti in cuffia e indica da dove sentivi arrivare il vento.";
        }

        private void Spawn(float angle, float sweep, float duration)
        {
            var go = new GameObject("Vento di prova", typeof(AudioSource), typeof(SpatialSource));
            go.transform.SetParent(transform);
            m_Source = go.GetComponent<SpatialSource>();
            var centre = player.listener.position;
            var staging = new StagingEntry
            {
                Position = WindTrajectory.Position(centre, 3, angle, 0, 0),
                InFocus = true, Volume = 0.4f,
                OrbitRadius = sweep == 0 ? 0 : 3,
                OrbitStart = angle, OrbitSweep = sweep, MoveSeconds = duration,
            };
            m_Source.Init(player, player.listener, wind, staging, Status, null, loop: true);
            m_Source.Source.spatialize = binaural;
        }

        private void OnGUI()
        {
            GUI.Label(new Rect(24, 24, Screen.width - 48, 100), "Prova vento binaurale · cuffie stereo\n" + Status);
        }
        private void OnDisable()
        {
            if (m_OverlayHidden && EchoQuest.DebugUi.DebugOverlay.Instance != null)
                EchoQuest.DebugUi.DebugOverlay.Instance.visible = m_OverlayVisible;
            if (m_Source != null) m_Source.Stop();
            if (recorder != null && recorder.IsRecording) recorder.StopAndSave();
        }
    }
}
