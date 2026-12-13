using System.Collections;
using UnityEngine;

public class CctvAnomalyDirector : MonoBehaviour
{
    NightFlow flow;
    CCTVSystem cctv;
    GameObject entity;
    Coroutine routine;
    int night2Stage;
    int night3Stage;
    bool night2LeftFigureForCamera2;
    bool night2VisitedCamera1AfterMove;
    const float lensScareHeadHeight = 1.7f;
    const float lensScareFaceDistance = 0.55f;
    const float lensScareRearAngle = 50f;
    const float lensScareHeadDrop = 0.33f;

    public int Night2Stage => night2Stage;
    public int Night3Stage => night3Stage;

    public void Init(NightFlow nightFlow, CCTVSystem cctvSystem)
    {
        flow = nightFlow;
        cctv = cctvSystem;

        if (flow.entityCctv)
        {
            entity = flow.entityCctv;
        }
        else if (flow.entityCctvPrefab)
        {
            entity = Instantiate(flow.entityCctvPrefab);
        }
        else
        {
            Debug.LogError("CctvAnomalyDirector requires an entity CCTV model on NightFlow.", flow);
            return;
        }

        entity.name = "entity_cctv";
        entity.SetActive(false);
    }

    public void ResetNight()
    {
        StopRoutine();
        HideEntity();
        night2Stage = 0;
        night3Stage = 0;
        night2LeftFigureForCamera2 = false;
        night2VisitedCamera1AfterMove = false;
    }

    public void OnFeed(int oldFeed, int feed)
    {
        StopRoutine();
        HideEntity();
        if (cctv) cctv.SetSignalLoss(false);

        if (GameState.Night == 2)
            HandleNight2Feed(oldFeed, feed);
        else if (GameState.Night == 3)
            HandleNight3Feed(oldFeed, feed);
    }

    public void OnClosed()
    {
        StopRoutine();
        HideEntity();
        if (cctv) cctv.SetSignalLoss(false);

        if (GameState.Night == 3)
        {
            if (night3Stage == 3) night3Stage = 4;
            else if (night3Stage == 6) night3Stage = 7;
        }
    }

    public void ShowWindowShadow()
    {
        if (!entity) return;

        Vector3 position;
        if (flow.windowFigurePoint)
        {
            position = flow.windowFigurePoint.position;
        }
        else if (cctv && cctv.feeds != null && cctv.feeds.Length > 1 && cctv.feeds[1].camera)
        {
            Transform cameraTransform = cctv.feeds[1].camera.transform;
            position = cameraTransform.position + cameraTransform.forward * 2.5f;
        }
        else
        {
            return;
        }

        PlaceOnGround(ref position);
        ShowAt(position, PlayerPosition());
    }

    public void ShowJumpscareFigure()
    {
        if (!entity || !flow.player) return;

        Vector3 position;
        if (flow.windowFigurePoint)
        {
            position = flow.windowFigurePoint.position;
        }
        else if (flow.chair && flow.chair.sitPoint)
        {
            Transform seat = flow.chair.sitPoint;
            position = seat.position + seat.forward * 1.6f;
        }
        else
        {
            Transform playerTransform = flow.player.transform;
            Vector3 forward = flow.player.cameraTransform
                ? flow.player.cameraTransform.forward
                : playerTransform.forward;
            forward.y = 0f;
            position = playerTransform.position + forward.normalized * 1.6f;
        }

        PlaceOnGround(ref position);
        ShowAt(position, PlayerPosition());
    }

    public void HideTransientFigure()
    {
        HideEntity();
    }

    void HandleNight2Feed(int oldFeed, int feed)
    {
        if (night2Stage >= 2 && feed == 0)
            night2VisitedCamera1AfterMove = true;

        if (night2Stage == 1 && oldFeed == 2 && feed != 2)
            night2LeftFigureForCamera2 = true;

        if (feed != 2) return;

        if (night2Stage == 0 && flow.HasSeenCctvFeed(0) && flow.HasSeenCctvFeed(1))
        {
            night2Stage = 1;
            routine = StartCoroutine(FlickerAtFeed(2, flow.night2DistanceFirst, 3));
        }
        else if (night2Stage == 1 && night2LeftFigureForCamera2)
        {
            night2Stage = 2;
            routine = StartCoroutine(FlickerAtFeed(2, flow.night2DistanceRevisit, 3));
        }
        else if (night2Stage == 2 && night2VisitedCamera1AfterMove)
        {
            night2Stage = 3;
            if (cctv) cctv.Glitch(0.55f, 0.9f);
            flow.PlayStaticCue();
        }
    }

    void HandleNight3Feed(int oldFeed, int feed)
    {
        if (night3Stage == 0 && oldFeed < 0 && feed == 0)
        {
            night3Stage = 1;
            routine = StartCoroutine(FlickerAtFeed(0, flow.night3DistanceFirst, 4));
        }
        else if (night3Stage == 1 && oldFeed == 0 && feed == 1)
        {
            night3Stage = 2;
        }
        else if (night3Stage == 2 && feed == 0 && (oldFeed == 1 || oldFeed < 0))
        {
            night3Stage = 3;
            routine = StartCoroutine(FlickerAtFeed(0, flow.night3DistanceRevisit, 4));
        }
        else if (night3Stage == 4 && oldFeed < 0 && feed == 0)
        {
            night3Stage = 5;
        }
        else if (night3Stage == 5 && oldFeed == 0 && feed == 1)
        {
            night3Stage = 6;
            routine = StartCoroutine(SignalLossAtFeed(1));
        }
        else if ((night3Stage == 6 || night3Stage == 7) && feed == 0)
        {
            night3Stage = 8;
            routine = StartCoroutine(LensScareAtFeed(0));
        }
    }

    IEnumerator FlickerAtFeed(int feed, float distance, int flickers)
    {
        if (!entity || !cctv || cctv.feeds == null || feed < 0
            || feed >= cctv.feeds.Length || !cctv.feeds[feed].camera)
            yield break;

        cctv.Glitch(0.35f, 0.75f);

        for (int i = 0; i < flickers; i++)
        {
            float distanceOffset = i % 2 == 0 ? -0.4f : 0.4f;
            float sideOffset = i % 2 == 0 ? -0.2f : 0.2f;
            flow.PlaceFigure(entity, feed, Mathf.Max(0.5f, distance + distanceOffset), sideOffset);
            entity.SetActive(true);
            yield return new WaitForSeconds(Random.Range(0.12f, 0.2f));
            entity.SetActive(false);
            yield return new WaitForSeconds(Random.Range(0.05f, 0.1f));
        }

        flow.PlaceFigure(entity, feed, distance, 0f);
        entity.SetActive(true);
    }

    IEnumerator LensScareAtFeed(int feed)
    {
        if (!entity || !cctv || cctv.feeds == null || feed < 0
            || feed >= cctv.feeds.Length || !cctv.feeds[feed].camera)
            yield break;

        while (cctv.GlobalSignalLossActive) yield return null;

        flow.PlaceFigure(entity, feed, flow.night3DistanceRevisit, 0f);
        Vector3 approachFrom = entity.transform.position;
        PlaceInFrameNearLens(cctv.feeds[feed].camera, approachFrom, 0.45f);
        entity.SetActive(true);
        yield return new WaitForSeconds(1.4f);

        cctv.Glitch(0.2f, 0.6f);
        entity.SetActive(false);
        yield return new WaitForSeconds(0.45f);

        entity.SetActive(true);
        PlaceFaceAtLens(cctv.feeds[feed].camera, lensScareFaceDistance);
        flow.PlaySfx(flow.jumpscareClip);
        for (float t = 0f; t < 1.1f; t += 0.15f)
        {
            cctv.Glitch(0.15f, Random.Range(0.4f, 1f));
            yield return new WaitForSeconds(0.15f);
        }

        entity.SetActive(false);
        cctv.TriggerGlobalSignalLoss(1.5f);
    }

    void PlaceFaceAtLens(Camera cam, float distance)
    {
        Transform ct = cam.transform;
        Vector3 toCam = ct.position - entity.transform.position;
        toCam.y = 0f;
        if (toCam.sqrMagnitude > 0.0001f)
            entity.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up)
                * Quaternion.Euler(-lensScareRearAngle, 0f, 0f);

        Renderer body = entity.GetComponentInChildren<Renderer>();
        Vector3 target = ct.position + ct.forward * distance - ct.up * lensScareHeadDrop;
        if (!body)
        {
            entity.transform.position = target;
            return;
        }
        Bounds local = body.localBounds;
        Vector3 headLocal = local.center + new Vector3(0f, local.extents.y * 0.5f, local.extents.z * 0.85f);
        Vector3 head = body.transform.TransformPoint(headLocal);
        entity.transform.position += target - head;
    }

    void PlaceInFrameNearLens(Camera cam, Vector3 spot, float maxApproach)
    {
        Transform ct = cam.transform;
        Vector3 camGround = new Vector3(ct.position.x, spot.y, ct.position.z);
        Vector3 best = spot;
        for (float t = maxApproach; t > 0f; t -= 0.05f)
        {
            Vector3 candidate = Vector3.Lerp(spot, camGround, t);
            Vector3 head = cam.WorldToViewportPoint(candidate + Vector3.up * lensScareHeadHeight);
            Vector3 chest = cam.WorldToViewportPoint(candidate + Vector3.up * lensScareHeadHeight * 0.6f);
            bool inFrame = head.z > 0f && head.x > 0.1f && head.x < 0.9f && head.y < 0.95f && chest.y > 0.05f;
            if (!inFrame) continue;
            best = candidate;
            break;
        }

        entity.transform.position = best;
        Vector3 look = ct.position - best;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
            entity.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
    }

    IEnumerator SignalLossAtFeed(int feed)
    {
        if (!cctv || cctv.feeds == null || feed < 0
            || feed >= cctv.feeds.Length || !cctv.feeds[feed].camera)
            yield break;

        cctv.Glitch(0.7f, 1f);
        flow.PlayStaticCue();
        cctv.TriggerGlobalSignalLoss(1.2f);
        yield return null;
    }

    void ShowAt(Vector3 position, Vector3 lookAt)
    {
        if (!entity) return;
        Vector3 direction = lookAt - position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.01f)
        {
            float yaw = Quaternion.LookRotation(direction.normalized, Vector3.up).eulerAngles.y;
            Vector3 current = entity.transform.eulerAngles;
            entity.transform.rotation = Quaternion.Euler(current.x, yaw, current.z);
        }
        entity.transform.position = position;
        entity.SetActive(true);
    }

    void PlaceOnGround(ref Vector3 position)
    {
        RaycastHit[] hits = Physics.RaycastAll(
            position + Vector3.up * 3f,
            Vector3.down,
            20f,
            ~0,
            QueryTriggerInteraction.Ignore);
        float groundY = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            if (entity && hit.collider.transform.IsChildOf(entity.transform)) continue;
            if (hit.normal.y < 0.5f) continue;
            if (hit.point.y < groundY) groundY = hit.point.y;
        }
        if (groundY < float.MaxValue)
            position.y = groundY;
    }

    Vector3 PlayerPosition()
    {
        return flow.player ? flow.player.transform.position : Vector3.zero;
    }

    void StopRoutine()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
    }

    void HideEntity()
    {
        if (entity) entity.SetActive(false);
    }
}
