using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public partial class NightFlow : MonoBehaviour
{
    void ResetCctvTracking()
    {
        seen.Clear();
        if (director) director.ResetNight();
    }

    void OnCctvClosed()
    {
        if (director) director.OnClosed();
    }

    void OnFeedChanged(int old, int now)
    {
        seen.Add(now);

        if (director && GameState.Night >= 2)
        {
            director.OnFeed(old, now);
        }
    }

    static bool Near(float a, float b) => Mathf.Abs(a - b) < 0.01f;

    Transform SpotFor(float distance)
    {
        if (GameState.Night == 2)
        {
            if (Near(distance, night2DistanceFirst)) return night2SpotFirst;
            if (Near(distance, night2DistanceRevisit)) return night2SpotRevisit;
        }
        else if (GameState.Night == 3)
        {
            if (Near(distance, night3DistanceClose)) return night3SpotClose;
            if (Near(distance, night3DistanceRevisit)) return night3SpotRevisit;
            if (Near(distance, night3DistanceFirst)) return night3SpotFirst;
        }
        return null;
    }

    public void PlaceFigure(GameObject g, int feed, float distance, float side, bool useManualSpot = true)
    {
        if (!g || !cctv || cctv.feeds == null || feed < 0 || feed >= cctv.feeds.Length) return;
        Camera c = cctv.feeds[feed].camera;
        if (!c) return;

        Transform ct = c.transform;
        Transform spot = useManualSpot ? SpotFor(distance) : null;

        if (spot)
        {
            g.transform.SetPositionAndRotation(spot.position, spot.rotation);
            return;
        }

        Vector3 p = ct.position + ct.forward * distance + ct.right * side;

        RaycastHit[] hits = Physics.RaycastAll(new Vector3(p.x, ct.position.y, p.z), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore);
        float groundY = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(g.transform)) continue;
            if (hit.normal.y < 0.5f) continue;
            if (hit.point.y < groundY) groundY = hit.point.y;
        }
        if (groundY < float.MaxValue) p.y = groundY;

        g.transform.position = p;
        Vector3 look = ct.position - p;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
        {
            float yaw = Quaternion.LookRotation(look).eulerAngles.y;
            g.transform.rotation = useManualSpot
                ? Quaternion.Euler(g.transform.eulerAngles.x, yaw, g.transform.eulerAngles.z)
                : Quaternion.Euler(0f, yaw, 0f);
        }
    }

    public bool HasSeenCctvFeed(int feed) => seen.Contains(feed);
}
