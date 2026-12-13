using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class ActivateOnPlay : MonoBehaviour
{
     [SerializeField] private GameObject[] targets;
     [SerializeField] private string[] namesToFind = { "NightFlowCanvas", "Canvas_Objective" };

     void Awake()
     {
          foreach (GameObject g in targets)
               if (g != null) Enable(g);

          foreach (GameObject g in Resources.FindObjectsOfTypeAll<GameObject>())
          {
               if (!g.scene.IsValid() || g.activeSelf) continue;
               foreach (string name in namesToFind)
               {
                    if (g.name == name)
                    {
                         Enable(g);
                         break;
                    }
               }
          }
     }

     void Enable(GameObject g)
     {
          if (g.activeSelf) return;
          g.SetActive(true);
          Debug.Log("ActivateOnPlay: " + g.name + " diaktifkan");
     }
}