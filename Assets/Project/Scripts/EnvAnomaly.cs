using System.Collections;
using UnityEngine;

// Pasang di GameObject yang SAMA dengan NightFlow.
// Night 3: poster berubah (setelah poster dibaca)
public class EnvAnomaly : MonoBehaviour
{
     [Header("Night 3 - Poster Berubah")]
     public string posterMessage = "JANGAN LIHAT KE BELAKANG";
     public float posterDelay = 2f;

     NightFlow flow;
     CCTVSystem cctv;
     bool started;

     void Start()
     {
          flow = GetComponent<NightFlow>();
          cctv = FindAnyObjectByType<CCTVSystem>();
          if (cctv) cctv.Closed += OnClosed;
     }

     void OnDestroy()
     {
          if (cctv) cctv.Closed -= OnClosed;
     }

     void OnClosed()
     {
          if (started) return;
          started = true;
          if (GameState.Night == 3) StartCoroutine(Night3());
     }

     IEnumerator Night3()
     {
          PosterQuest pq = null;
          while (!pq || !pq.Finished)
          {
               if (!pq && flow) pq = flow.GetComponent<PosterQuest>();
               yield return null;
          }
          yield return new WaitForSeconds(posterDelay);
          yield return StartCoroutine(WaitUntilHidden(40f));
          pq.Corrupt(posterMessage);
     }

     // Tunggu pemain sedang melihat CCTV supaya perpindahan tidak terlihat langsung
     IEnumerator WaitUntilHidden(float max)
     {
          float t = 0f;
          while (cctv && !cctv.IsOpen && t < max)
          {
               t += Time.deltaTime;
               yield return null;
          }
     }

}