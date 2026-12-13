using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class InnerMonologue : MonoBehaviour
{
     public static InnerMonologue Instance { get; private set; }
     public bool IsBusy => running || queue.Count > 0;

     [SerializeField] private float fadeTime = 0.4f;
     [SerializeField] private float charDelay = 0.03f;
     [SerializeField] private float holdTime = 2.2f;
     [SerializeField] private float posY = 330f;
     [SerializeField] private int sortingOrder = 200;
     [SerializeField] private AudioClip blipClip;
     [Range(0f, 1f)][SerializeField] private float blipVolume = 0.35f;
     [Header("Voice Audio")]
     [Tooltip("Optional voice clips keyed by the localization key, for example night.shift1 or mono.n1.end.")]
     [SerializeField] private VoiceLine[] voiceLines;
     [Range(0f, 1f)][SerializeField] private float voiceVolume = 1f;
     [SerializeField] private int blipEvery = 2;
     [SerializeField] private Vector2 blipPitch = new Vector2(0.92f, 1.08f);

     private readonly Queue<string> queue = new Queue<string>();
     private CanvasGroup group;
     private TMP_Text label;
     private TMP_Text skipHint;
     private AudioSource blipSource;
     private AudioSource voiceSource;
     private bool running;
     private bool skipRequested;
     private bool showSkipPrompt;
     private bool typing;
     private bool loopBlipWhileTyping;

     [System.Serializable]
     private class VoiceLine
     {
          public string key;
          public AudioClip clip;
     }

     void Awake()
     {
          Instance = this;
     }

     void Update()
     {
          if (!running || (GameState.Night == 3 && showSkipPrompt && !typing)) return;
          var kb = Keyboard.current;
          var mouse = Mouse.current;
          if ((kb != null && kb.spaceKey.wasPressedThisFrame)
               || (mouse != null && mouse.leftButton.wasPressedThisFrame))
               skipRequested = true;
     }

     void EnsureUI()
     {
          if (group != null) return;

          Canvas canvas = RuntimeUI.CreateCanvas("InnerMonologueCanvas", sortingOrder);
          canvas.transform.SetParent(transform, false);

          Image bg = RuntimeUI.CreateImage(canvas.transform, "Background",
               new Vector2(0.5f, 0f), new Vector2(0f, posY), new Vector2(1300f, 110f),
               new Color(0f, 0f, 0f, 0.6f));
          group = bg.gameObject.AddComponent<CanvasGroup>();
          group.alpha = 0f;
          group.interactable = false;
          group.blocksRaycasts = false;

          label = RuntimeUI.CreateText(bg.transform, "Text",
               new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 30f, true);
          RuntimeUI.Stretch(label.rectTransform, 30f, 12f, 30f, 12f);
          label.enableAutoSizing = true;
          label.fontSizeMin = 22f;
          label.fontSizeMax = 34f;
          label.fontStyle = FontStyles.Italic;
          label.color = new Color(0.88f, 0.9f, 0.95f, 1f);
          label.overflowMode = TextOverflowModes.Truncate;

          if (GameState.Night == 3)
          {
               skipHint = RuntimeUI.CreateText(bg.transform, "SkipHint",
                    new Vector2(1f, 0f), new Vector2(-24f, 8f), new Vector2(270f, 24f), 15f, false);
               skipHint.alignment = TextAlignmentOptions.BottomRight;
               skipHint.fontStyle = FontStyles.Bold;
               skipHint.color = new Color(0.72f, 0.25f, 0.28f, 1f);
               skipHint.gameObject.SetActive(false);
               EnsureBlipSource();
          }
          else if (blipClip != null)
          {
               blipSource = gameObject.AddComponent<AudioSource>();
               blipSource.playOnAwake = false;
               blipSource.spatialBlend = 0f;
          }
     }

     public void ConfigureBlipAudio(AudioClip clip, float volume, bool loopWhileTyping)
     {
          blipClip = clip;
          blipVolume = Mathf.Clamp01(volume);
          loopBlipWhileTyping = loopWhileTyping;
          EnsureBlipSource();
     }

     void EnsureBlipSource()
     {
          if (!blipClip) return;
          if (!blipSource)
               blipSource = gameObject.AddComponent<AudioSource>();
          blipSource.clip = blipClip;
          blipSource.playOnAwake = false;
          blipSource.spatialBlend = 0f;
          blipSource.loop = loopBlipWhileTyping;
          blipSource.volume = loopBlipWhileTyping ? blipVolume : 1f;
     }

     public void Show(string key)
     {
          if (string.IsNullOrWhiteSpace(key)) return;
          EnsureUI();
          queue.Enqueue(key);
          if (!running) StartCoroutine(Run());
     }

     public void ShowMany(params string[] keys)
     {
          if (keys == null) return;
          EnsureUI();
          foreach (string key in keys)
               if (!string.IsNullOrWhiteSpace(key)) queue.Enqueue(key);
          if (!running && queue.Count > 0) StartCoroutine(Run());
     }

     public IEnumerator ShowKeysAndWait(params string[] keys)
     {
          ShowMany(keys);
          while (IsBusy) yield return null;
     }

     public IEnumerator ShowIntroKeysAndWait(params string[] keys)
     {
          if (keys == null || keys.Length == 0) yield break;
          EnsureUI();
          showSkipPrompt = true;
          skipHint.text = Loc.T("mono.skip");
          ShowMany(keys);
          while (IsBusy) yield return null;
          showSkipPrompt = false;
          typing = false;
          if (skipHint) skipHint.gameObject.SetActive(false);
     }

     void PlayBlip()
     {
          if (blipSource == null) return;
          blipSource.pitch = Random.Range(blipPitch.x, blipPitch.y);
          blipSource.PlayOneShot(blipClip, blipVolume);
     }

     AudioClip VoiceFor(string key)
     {
          if (voiceLines == null) return null;
          foreach (VoiceLine line in voiceLines)
               if (line != null && line.key == key) return line.clip;
          return null;
     }

     IEnumerator Run()
     {
          running = true;
          while (queue.Count > 0)
          {
               string value = queue.Dequeue();
               AudioClip voice = VoiceFor(value);
               label.text = Loc.Has(value) ? Loc.T(value) : value;
               label.maxVisibleCharacters = 0;
               label.ForceMeshUpdate();
               int total = label.textInfo.characterCount;
               skipRequested = false;
               bool night3TypingAudio = GameState.Night == 3 && loopBlipWhileTyping;
               if (GameState.Night == 3)
               {
                    typing = true;
                    if (skipHint)
                    {
                         skipHint.text = Loc.T("mono.skip");
                         skipHint.gameObject.SetActive(showSkipPrompt);
                    }
               }

               yield return Fade(1f);
               if (night3TypingAudio && blipSource && total > 0 && !skipRequested)
                    blipSource.Play();
               if (voice != null)
               {
                    if (voiceSource == null)
                    {
                         voiceSource = gameObject.AddComponent<AudioSource>();
                         voiceSource.playOnAwake = false;
                         voiceSource.spatialBlend = 0f;
                    }
                    voiceSource.clip = voice;
                    voiceSource.volume = voiceVolume;
                    voiceSource.Play();
               }
               for (int i = 1; i <= total; i++)
               {
                    label.maxVisibleCharacters = i;
                    if (!night3TypingAudio && blipEvery > 0 && i % blipEvery == 0) PlayBlip();

                    float w = 0f;
                    while (w < charDelay && !skipRequested)
                    {
                         w += Time.deltaTime;
                         yield return null;
                    }
                    if (skipRequested)
                    {
                         label.maxVisibleCharacters = total;
                         break;
                    }
               }
               if (GameState.Night == 3)
               {
                    typing = false;
                    if (night3TypingAudio && blipSource) blipSource.Stop();
                    if (showSkipPrompt && skipHint) skipHint.gameObject.SetActive(false);
               }
               if (voiceSource != null && voiceSource.isPlaying) voiceSource.Stop();

               skipRequested = false;
               float hold = 0f;
               while (hold < holdTime && !skipRequested)
               {
                    hold += Time.deltaTime;
                    yield return null;
               }
               skipRequested = false;
               yield return Fade(0f);
          }
          running = false;
          if (GameState.Night == 3)
          {
               typing = false;
               if (showSkipPrompt && skipHint) skipHint.gameObject.SetActive(false);
          }
     }

     IEnumerator Fade(float target)
     {
          float start = group.alpha;
          float t = 0f;
          while (t < fadeTime)
          {
               t += Time.deltaTime;
               group.alpha = Mathf.Lerp(start, target, t / fadeTime);
               yield return null;
          }
          group.alpha = target;
     }
}
