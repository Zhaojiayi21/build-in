using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RopeParticleDemo
{
    /// <summary>
    /// Standalone-only capture harness, enabled with the -autocapture command-line
    /// argument. It produces the four verification screenshots and quits.
    /// </summary>
    public class RuntimeCapture : MonoBehaviour
    {
        readonly List<string> _errors = new List<string>();
        string _dir;

        void Awake()
        {
            Application.logMessageReceived += OnLog;
            _dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Screenshots");
            Directory.CreateDirectory(_dir);
            Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
        }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(2.4f);
            yield return Capture("01_rope.png");

            RopeLab rope = FindObjectOfType<RopeLab>();
            if (rope != null)
            {
                rope.CutAtFraction(0.55f);
                yield return new WaitForSecondsRealtime(1.4f);
                yield return Capture("02_rope_cut.png");
            }

            DemoApp app = FindObjectOfType<DemoApp>();
            if (app == null)
            {
                _errors.Add("DemoApp missing");
                Finish();
                yield break;
            }

            app.SetMode(DemoMode.Particles);
            yield return new WaitForSecondsRealtime(2.8f);
            yield return Capture("03_particles_fountain.png");

            ParticleLab particles = FindObjectOfType<ParticleLab>();
            if (particles != null) particles.SetMode(ParticleMode.Fireworks);
            yield return new WaitForSecondsRealtime(2.3f);
            yield return Capture("04_particles_fireworks.png");

            if (particles != null) particles.SetMode(ParticleMode.Vortex);
            yield return new WaitForSecondsRealtime(3.2f);
            yield return Capture("05_particles_vortex.png");

            app.SetHelpVisible(true);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture("06_help.png");
            app.SetHelpVisible(false);

            Debug.Log("AUTOCAPTURE_ALIVE " + (particles != null ? particles.AliveCount : -1));
            Finish();
        }

        IEnumerator Capture(string file)
        {
            string path = Path.Combine(_dir, file);
            ScreenCapture.CaptureScreenshot(path, 1);
            Debug.Log("AUTOCAPTURE_FILE " + path + " screen=" + Screen.width + "x" + Screen.height);
            yield return new WaitForSecondsRealtime(0.9f);
        }

        void OnLog(string condition, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error)
                _errors.Add(condition + "\n" + stack);
        }

        void Finish()
        {
            File.WriteAllLines(Path.Combine(_dir, "runtime-capture.log"), new[]
            {
                "screen=1600x900",
                "errors=" + _errors.Count
            });
            if (_errors.Count > 0)
            {
                foreach (string error in _errors) Debug.LogError(error);
                Debug.LogError("AUTOCAPTURE_ERRORS " + _errors.Count);
            }
            else
            {
                Debug.Log("AUTOCAPTURE_OK");
            }
            Application.Quit(_errors.Count > 0 ? 2 : 0);
        }
    }
}
