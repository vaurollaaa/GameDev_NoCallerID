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

     private const string Night3BlipResourcePath = "Audio/text-sound-2";
     private const int BlipEvery = 2;

     [SerializeField] private float fadeTime = 0.4f;
     [SerializeField] private float charDelay = 0.03f;
     [SerializeField] private float holdTime = 2.2f;
     [SerializeField] private float posY = 330f;
     [SerializeField] private int sortingOrder = 200;
     [SerializeField] private AudioClip blipClip;
     [Range(0f, 1f)][SerializeField] private float blipVolume = 0.35f;

     private readonly Queue<string> queue = new Queue<string>();
     private CanvasGroup group;
     private TMP_Text label;
     private TMP_Text skipHint;
     private AudioSource blipSource;
     private bool running;
     private bool skipRequested;

     void Awake()
     {
          Instance = this;
          if (GameState.Night == 3)
          {
               blipClip = Resources.Load<AudioClip>(Night3BlipResourcePath);
               blipVolume = 0.35f;
          }
     }

     void Update()
     {
          if (!running) return;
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

          EnsureBlipSource();

          label = RuntimeUI.CreateText(bg.transform, "Text",
               new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 30f, true);
          RuntimeUI.Stretch(label.rectTransform, 30f, 12f, 30f, 12f);
          label.enableAutoSizing = true;
          label.fontSizeMin = 22f;
          label.fontSizeMax = 34f;
          label.fontStyle = FontStyles.Italic;
          label.color = new Color(0.88f, 0.9f, 0.95f, 1f);
          label.overflowMode = TextOverflowModes.Truncate;

          skipHint = RuntimeUI.CreateText(bg.transform, "SkipHint",
               new Vector2(1f, 0f), new Vector2(-24f, 8f), new Vector2(270f, 24f), 15f, false);
          skipHint.alignment = TextAlignmentOptions.BottomRight;
          skipHint.fontStyle = FontStyles.Bold;
          skipHint.color = new Color(0.72f, 0.25f, 0.28f, 1f);
          skipHint.text = Loc.T("mono.skip");
          skipHint.gameObject.SetActive(false);
     }

     void EnsureBlipSource()
     {
          if (!blipClip) return;
          if (!blipSource)
               blipSource = gameObject.AddComponent<AudioSource>();
          blipSource.clip = blipClip;
          blipSource.playOnAwake = false;
          blipSource.spatialBlend = 0f;
          blipSource.loop = false;
          blipSource.volume = blipVolume;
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
          ShowMany(keys);
          while (IsBusy) yield return null;
          if (skipHint) skipHint.gameObject.SetActive(false);
     }

     void PlayBlip()
     {
          if (blipSource == null || !blipClip) return;
          blipSource.Stop();
          blipSource.clip = blipClip;
          blipSource.volume = blipVolume;
          blipSource.pitch = 1f;
          blipSource.loop = false;
          blipSource.Play();
     }

     IEnumerator Run()
     {
          running = true;
          while (queue.Count > 0)
          {
               string value = queue.Dequeue();
               label.text = Loc.Has(value) ? Loc.T(value) : value;
               label.maxVisibleCharacters = 0;
               label.ForceMeshUpdate();
               int total = label.textInfo.characterCount;
               skipRequested = false;
               if (skipHint)
               {
                    skipHint.text = Loc.T("mono.skip");
                    skipHint.gameObject.SetActive(true);
               }

               yield return Fade(1f);
               for (int i = 1; i <= total; i++)
               {
                    label.maxVisibleCharacters = i;
                    if (i % BlipEvery == 0) PlayBlip();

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
               if (skipHint) skipHint.gameObject.SetActive(false);
               if (blipSource) blipSource.Stop();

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
          if (skipHint) skipHint.gameObject.SetActive(false);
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
