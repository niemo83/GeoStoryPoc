using System;
using GeoStory.Core;
using UnityEngine;

// Reads a scene aloud with Android's built-in text-to-speech, reached through Unity's
// Java bridge (no package), as the Flutter app does through flutter_tts. The rules
// about what may be spoken live in SpeechRequest. It speaks nothing in the editor.
//
// Speech stops when a new Explore starts and when the app goes to the background.
// It logs event names only, never the text.
public class Speech : MonoBehaviour
{
#if UNITY_ANDROID && !UNITY_EDITOR
    private const int NotYet = int.MinValue;
    private const int QueueFlush = 0;
    private const string UtteranceId = "geostory-scene";

    // The engine calls this from its own thread, so it only leaves a number behind.
    private sealed class InitListener : AndroidJavaProxy
    {
        private readonly Action<int> done;

        public InitListener(Action<int> done) : base("android.speech.tts.TextToSpeech$OnInitListener")
        {
            this.done = done;
        }

        public void onInit(int status)
        {
            done(status);
        }
    }

    private volatile AndroidJavaObject tts;
    private volatile int initResult = NotYet;
    private bool engineReady;
    private bool paused;
    private SpeechRequest waiting;
    private string state = "starting";

    public string StatusText
    {
        get
        {
            if (engineReady && state.StartsWith("speaking") && !IsSpeaking())
            {
                state = "done";
            }
            return "Speech: " + state;
        }
    }

    private void Start()
    {
        try
        {
            var activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer")
                .GetStatic<AndroidJavaObject>("currentActivity");
            var listener = new InitListener(code => initResult = code);
            // The engine wants an Android UI thread to start from.
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                try
                {
                    tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, listener);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("speech start_failed " + e.GetType().Name);
                    initResult = -1;
                }
            }));
        }
        catch (Exception e)
        {
            Debug.LogWarning("speech start_failed " + e.GetType().Name + " " + e.Message);
            state = "engine not available";
            initResult = -1;
        }
    }

    private void Update()
    {
        if (engineReady || initResult == NotYet)
        {
            return;
        }
        if (initResult != 0 || tts == null)
        {
            if (initResult != 0)
            {
                state = "engine not available";
                waiting = null;
            }
            return;
        }
        engineReady = true;
        state = "ready";
        if (waiting != null)
        {
            var request = waiting;
            waiting = null;
            SpeakNow(request);
        }
    }

    public void Speak(string text, string lang)
    {
        if (!SpeechRequest.TryCreate(text, lang, out var request))
        {
            state = "text or language refused";
            return;
        }
        if (paused)
        {
            return;
        }
        if (!engineReady)
        {
            // The engine is still starting. Say it as soon as it is up.
            waiting = request;
            return;
        }
        SpeakNow(request);
    }

    public void Stop()
    {
        waiting = null;
        if (!engineReady)
        {
            return;
        }
        try
        {
            tts.Call<int>("stop");
            state = "ready";
        }
        catch (Exception e)
        {
            Debug.LogWarning("speech stop_failed " + e.GetType().Name + " " + e.Message);
        }
    }

    private void SpeakNow(SpeechRequest request)
    {
        try
        {
            using (var locale = new AndroidJavaObject("java.util.Locale", request.Language, request.Country))
            {
                var voice = SpeechVoice.FromSetLanguageResult(tts.Call<int>("setLanguage", locale));
                if (voice != VoiceStatus.Ready)
                {
                    state = voice == VoiceStatus.MissingData
                        ? "no " + request.Language + " voice installed"
                        : request.Language + " not supported";
                    Debug.Log("speech voice_unavailable lang=" + request.Language);
                    return;
                }
            }
            using (var extras = new AndroidJavaObject("android.os.Bundle"))
            {
                var result = tts.Call<int>("speak", request.Text, QueueFlush, extras, UtteranceId);
                state = result == 0 ? "speaking (" + request.Language + ")" : "speak failed";
                Debug.Log("speech " + (result == 0 ? "started" : "failed") + " lang=" + request.Language);
            }
        }
        catch (Exception e)
        {
            state = "speak failed";
            Debug.LogWarning("speech speak_failed " + e.GetType().Name + " " + e.Message);
        }
    }

    private bool IsSpeaking()
    {
        try
        {
            return tts.Call<bool>("isSpeaking");
        }
        catch (Exception)
        {
            return false;
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        paused = pauseStatus;
        if (pauseStatus)
        {
            Stop();
        }
    }

    private void OnDestroy()
    {
        if (tts != null)
        {
            try
            {
                tts.Call("shutdown");
            }
            catch (Exception)
            {
                // The engine is going away with the app.
            }
            tts.Dispose();
            tts = null;
        }
    }
#else
    public string StatusText
    {
        get { return "Speech: only on the phone"; }
    }

    public void Speak(string text, string lang)
    {
    }

    public void Stop()
    {
    }
#endif
}
