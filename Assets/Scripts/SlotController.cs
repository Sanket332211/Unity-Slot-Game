using UnityEngine;

namespace Jackpot
{
    public sealed class SlotController : MonoBehaviour
    {
        private SlotGame game;
        private SlotView view;
        private readonly ReelMotion[] reels = new ReelMotion[SlotGame.ReelCount];
        private float elapsed;
        private AudioSource speaker;
        private AudioClip click, win;

        private void Awake()
        {
            var camera = gameObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16, 13, 49, 255);
            camera.cullingMask = 0;
            speaker = gameObject.AddComponent<AudioSource>();
            gameObject.AddComponent<AudioListener>();
            click = Tone(440, 0.09f);
            win = Tone(880, 0.55f);
            view = new SlotView(transform, Spin, ToggleSound);
            ResetGame();
        }

        private void ResetGame()
        {
            game = new SlotGame(limit => Random.Range(0, limit));
            for (int i = 0; i < reels.Length; i++)
                reels[i] = new ReelMotion(i, game.Stop(i));
            view.Refresh(game, "MATCH THREE TO WIN");
            view.Draw(reels, 0);
        }

        private void ToggleSound()
        {
            speaker.mute = !speaker.mute;
            view.ShowSound(!speaker.mute);
        }

        private void Spin()
        {
            if (game.Spinning) return;
            if (game.Empty) { ResetGame(); return; }
            if (!game.Begin()) return;

            elapsed = 0;
            for (int i = 0; i < reels.Length; i++)
                reels[i].RollTo(game.Stop(i));
            view.Refresh(game, "GOOD LUCK!");
            speaker.pitch = 0.7f;
            speaker.PlayOneShot(click);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space)) Spin();
            if (Input.GetKeyDown(KeyCode.M)) ToggleSound();
            if (!game.Spinning) return;

            elapsed += Time.deltaTime;
            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i].Stopped) continue;
                reels[i].Tick(elapsed);
                if (reels[i].Stopped)
                {
                    speaker.pitch = 1 + i * 0.25f;
                    speaker.PlayOneShot(click);
                }
            }
            view.Draw(reels, elapsed);
            if (!reels[reels.Length - 1].Stopped) return;

            game.Settle();
            if (game.LastWin > 0)
            {
                speaker.pitch = 1;
                speaker.PlayOneShot(win);
            }
            view.Refresh(game, game.LastWin > 0 ? "+" + game.LastWin + " CREDITS" :
                game.Empty ? "OUT OF CREDITS" : "NO MATCH");
        }

        // Short generated tones keep the download small and need no audio files.
        private static AudioClip Tone(float hz, float seconds)
        {
            const int rate = 44100;
            var data = new float[(int)(rate * seconds)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                data[i] = 0.2f * Mathf.Sin(2 * Mathf.PI * hz * t) * Mathf.Exp(-5 * t / seconds);
            }
            var clip = AudioClip.Create("Chime", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
