using System.Collections.Generic;
using Monk.Core;
using UnityEngine;
using UnityEngine.Video;

namespace Monk.World
{
    /// <summary>
    /// MonkTok's video feed. Plays the bundled clips one at a time in a random order; scrolling moves to the next clip (or
    /// back through the ones you just saw). When every clip has been shown it reshuffles and starts the cycle again.
    /// </summary>
    public class MonkTokPlayer : MonoBehaviour
    {
        public VideoClip[] clips;
        public AudioSource audioSource;

        public Material Material { get; private set; }
        public int Index { get; private set; } = -1;
        public int Count => clips == null ? 0 : clips.Length;
        public bool AutoNext
        {
            get => _auto;
            set { _auto = value; if (_vp != null) _vp.isLooping = !value; }
        }

        private VideoPlayer _vp;
        private RenderTexture _rt;
        private ShuffleBag _bag;
        private readonly List<int> _history = new List<int>();
        private bool _auto;

        private void Setup()
        {
            if (_vp != null || Count == 0) return;
            _rt = new RenderTexture(540, 960, 0) { name = "MonkTokFrame" };
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
            Material = new Material(sh) { mainTexture = _rt, color = Color.white };
            _vp = gameObject.AddComponent<VideoPlayer>();
            _vp.playOnAwake = false;
            _vp.source = VideoSource.VideoClip;
            _vp.renderMode = VideoRenderMode.RenderTexture;
            _vp.targetTexture = _rt;
            _vp.isLooping = !_auto;
            _vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
            if (audioSource != null) _vp.SetTargetAudioSource(0, audioSource);
            _vp.loopPointReached += OnEnd;
            _bag = new ShuffleBag(Count, System.Environment.TickCount);
        }

        private void OnEnd(VideoPlayer vp) { if (_auto) Next(); }

        /// <summary>Start (or resume) the feed.</summary>
        public void Play()
        {
            Setup();
            if (_vp == null) return;
            if (Index < 0) Next(); else _vp.Play();
        }

        public void Stop()
        {
            if (_vp != null) _vp.Pause();
            if (audioSource != null) audioSource.Stop();
        }

        /// <summary>Scroll to the next clip in the random order.</summary>
        public void Next()
        {
            Setup();
            if (_vp == null) return;
            if (Index >= 0) _history.Add(Index);
            if (_history.Count > 20) _history.RemoveAt(0);
            Show(_bag.Next());
        }

        /// <summary>Scroll back to the clip you saw before.</summary>
        public void Previous()
        {
            Setup();
            if (_vp == null || _history.Count == 0) return;
            int i = _history[_history.Count - 1];
            _history.RemoveAt(_history.Count - 1);
            Show(i);
        }

        private void Show(int i)
        {
            Index = i;
            _vp.Stop();
            _vp.clip = clips[i];
            _vp.Play();
        }

        private void OnDestroy() { if (_rt != null) _rt.Release(); }
    }
}
