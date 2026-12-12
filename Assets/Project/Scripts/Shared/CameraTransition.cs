using System.Collections;
using UnityEngine;

public class CameraTransition : MonoBehaviour
{
     public static CameraTransition Instance { get; private set; }

     private Transform cam;
     private Transform savedParent;
     private Vector3 savedLocalPos;
     private Quaternion savedLocalRot;

     void Awake()
     {
          Instance = this;
     }

     public IEnumerator ZoomIn(Transform target, float duration)
     {
          cam = Camera.main.transform;
          savedParent = cam.parent;
          savedLocalPos = cam.localPosition;
          savedLocalRot = cam.localRotation;
          cam.SetParent(null, true);
          yield return MoveTo(target.position, target.rotation, duration);
     }

     public IEnumerator ZoomOut(float duration)
     {
          Vector3 pos = savedParent != null ? savedParent.TransformPoint(savedLocalPos) : savedLocalPos;
          Quaternion rot = savedParent != null ? savedParent.rotation * savedLocalRot : savedLocalRot;
          yield return MoveTo(pos, rot, duration);
          cam.SetParent(savedParent, false);
          cam.localPosition = savedLocalPos;
          cam.localRotation = savedLocalRot;
     }

     IEnumerator MoveTo(Vector3 pos, Quaternion rot, float duration)
     {
          Vector3 startPos = cam.position;
          Quaternion startRot = cam.rotation;
          float t = 0f;
          while (t < duration)
          {
               t += Time.deltaTime;
               float k = Mathf.SmoothStep(0f, 1f, t / duration);
               cam.position = Vector3.Lerp(startPos, pos, k);
               cam.rotation = Quaternion.Slerp(startRot, rot, k);
               yield return null;
          }
          cam.position = pos;
          cam.rotation = rot;
     }
}