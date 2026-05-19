using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraScale : MonoBehaviour
{
    private Camera cam;
    public float Speed;
    public BlockController blockController;
    public RectTransform minimumDown;

    [Header("Pinch Zoom")]
    [SerializeField] private float minOrthoSize = 22f;
    [Tooltip("Gán runtime từ kích thước board; dùng fallback nếu chưa có limit.")]
    [SerializeField] private float maxOrthoSizeFallback = 31.4f;
    [SerializeField] private float maxOrthoSizeCap = 80f;
    [Tooltip("Hệ số margin quanh board khi tính ortho fit (1.08 = thêm ~8%).")]
    [SerializeField] private float orthoFitPadding = 1.08f;
    private float maxOrthoSize;
    [SerializeField] private float pinchZoomSensitivity = 0.018f;
    [SerializeField] private float zoomVerticalPositionScale = 2f;
    [SerializeField] private bool zoomAroundPinchMidpoint = true;
    [SerializeField] private float gameplayPlaneZ = 0f;

    [Header("Pan")]
    [SerializeField] private float panSensitivity = 1f;
    [SerializeField] private float panWhenZoomSmallerThan = 31.4f;
    [SerializeField] private float panAfterPinchCooldown = 0.12f;

    [Tooltip("Khi zoom ra tối đa, giới hạn pan X/Y nội dần về (0,0).")]
    [SerializeField] private bool easeMinYToZeroWhenZoomedOut = true;

    public Vector3 _worldLeft, _worldRight, _worldUp, _worldDown, _worldCenter;
    private bool _boundaryReady = false;

    [SerializeField] private float pinchThreshold = 8f;
    [SerializeField] private float pinchInstantActivatePixels = 2f;
    private float _pinchActivateAccum;
    private bool isPinching = false;
    public bool IsPinching => isPinching;
    private bool wasPinching = false;
    private float pinchEndTime = float.NegativeInfinity;
    private int previousTouchCount = 0;
    public void Awake()
    {
        cam = Camera.main;
        maxOrthoSize = maxOrthoSizeFallback;
    }

    public void Start()
    {
        StartCoroutine(InitBoundariesThenFix());
    }

    private IEnumerator InitBoundariesThenFix()
    {
        yield return null;

        const int maxWaitFrames = 60;
        for (int i = 0; i < maxWaitFrames && !TryRefreshBoardBoundaries(); i++)
            yield return null;

        if (!_boundaryReady)
            yield break;

        maxOrthoSize = ComputeMaxOrthoSizeFromBoardBounds();
        panWhenZoomSmallerThan = maxOrthoSize;

        yield return StartCoroutine(FixScreen(_worldLeft, _worldRight));

        UpdateMinimumDownPosition();
        AlignBottomToMinimum(GamePlayController.Instance.playerContain.levelController.levelRoot, _worldDown, minimumDown.position.y);
        TryRefreshBoardBoundaries();
        pinchZoomSensitivity = GetTensDigitAsDecimal(panWhenZoomSmallerThan);
        panSensitivity += GetDigitAsDecimal(panWhenZoomSmallerThan- minOrthoSize);
    }

    private BlockController ResolveBlockController()
    {
        if (blockController != null)
            return blockController;

        return GamePlayController.Instance != null && GamePlayController.Instance.playerContain != null
            ? GamePlayController.Instance.playerContain.blockController
            : null;
    }

    private bool TryRefreshBoardBoundaries()
    {
        BlockController bc = ResolveBlockController();
        if (bc == null || bc.leftLimit == null || bc.rightLimit == null || bc.topLimit == null || bc.bottomLimit == null)
            return false;

        _worldLeft = GetBlockWorldPosition(bc.leftLimit);
        _worldRight = GetBlockWorldPosition(bc.rightLimit);
        _worldUp = GetBlockWorldPosition(bc.topLimit);
        _worldDown = GetBlockWorldPosition(bc.bottomLimit);
        _worldCenter = bc.centerPoint;
        _boundaryReady = true;
        return true;
    }

    private float ComputeMaxOrthoSizeFromBoardBounds()
    {
        if (cam == null)
            return maxOrthoSizeFallback;

        float minX = Mathf.Min(_worldLeft.x, _worldRight.x);
        float maxX = Mathf.Max(_worldLeft.x, _worldRight.x);
        float minY = Mathf.Min(_worldDown.y, _worldUp.y);
        float maxY = Mathf.Max(_worldDown.y, _worldUp.y);

        float boardWidth = Mathf.Max(maxX - minX, 0.01f);
        float boardHeight = Mathf.Max(maxY - minY, 0.01f);
        float boardCenterX = (minX + maxX) * 0.5f;
        float boardCenterY = (minY + maxY) * 0.5f;

        Vector3 camPos = cam.transform.position;
        float halfBoardW = boardWidth * 0.5f;
        float halfBoardH = boardHeight * 0.5f;
        float extentX = halfBoardW + Mathf.Abs(camPos.x - boardCenterX);
        float extentY = halfBoardH + Mathf.Abs(camPos.y - boardCenterY);

        float aspect = Mathf.Max(cam.aspect, 0.01f);
        float sizeForHeight = extentY;
        float sizeForWidth = extentX / aspect;
        float fit = Mathf.Max(sizeForHeight, sizeForWidth) * orthoFitPadding;

        fit = Mathf.Clamp(fit, minOrthoSize, maxOrthoSizeCap);
        if (fit < minOrthoSize)
            fit = maxOrthoSizeFallback;

        return fit;
    }

    public IEnumerator FixScreen(Vector3 left, Vector3 right)
    {
        if (maxOrthoSize > 0f)
            cam.orthographicSize = Mathf.Clamp(maxOrthoSize, minOrthoSize, maxOrthoSizeCap);

        float speed = Speed;
        while (!IsPointVisible(left) || !IsPointVisible(right))
        {
            cam.orthographicSize += speed;
            speed += 0.001f;

            if (cam.orthographicSize >= maxOrthoSize)
            {
                cam.orthographicSize = maxOrthoSize;
                break;
            }

            yield return null;
        }

        GamePlayController.Instance.tutorial_Level_1.StartTut();
    }

    private bool IsPointVisible(Vector3 worldPoint)
    {
        Vector3 vp = cam.WorldToViewportPoint(worldPoint);
        return vp.x >= 0f && vp.x <= 1f
            && vp.y >= 0f && vp.y <= 1f;
    }

    private void Update()
    {

        if(UseProfile.CurrentLevel == 0)
        {
            return;
        }
        if (cam == null || !_boundaryReady) return;

        MobileZoom();

        if (!isPinching && Input.touchCount == 1)
            HandlePan();
    }

    void MobileZoom()
    {
        wasPinching = isPinching;
        int currentTouchCount = Input.touchCount;

        if (currentTouchCount == 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);

            Vector2 t0Prev = t0.position - t0.deltaPosition;
            Vector2 t1Prev = t1.position - t1.deltaPosition;

            float oldDist = (t0Prev - t1Prev).magnitude;
            float newDist = (t0.position - t1.position).magnitude;
            float delta = newDist - oldDist;

            if (!isPinching)
            {
                _pinchActivateAccum += Mathf.Abs(delta);
                if (Mathf.Abs(delta) >= pinchInstantActivatePixels || _pinchActivateAccum >= pinchThreshold)
                {
                    // Trước khi vào pinch: chờ các circle hạ xuống xong rồi mới zoom.
                    if (TryClearInputSelectionOrBlock())
                    {
                        _pinchActivateAccum = 0f;
                        return;
                    }
                    isPinching = true;
                }
                else
                    return;
            }

            float oldSize = cam.orthographicSize;
            float nextSize = Mathf.Clamp(oldSize - delta * pinchZoomSensitivity, minOrthoSize, maxOrthoSize);
            Vector2 pinchMid = (t0.position + t1.position) * 0.5f;
            Vector2 focal = GetPinchZoomScreenFocal(pinchMid);
            ApplyOrthographicZoomAtScreenPoint(oldSize, nextSize, focal);

            cam.transform.position = ClampCameraZoomPosition(cam.transform.position);
        }
        else
        {
            _pinchActivateAccum = 0f;
            if (isPinching && currentTouchCount < 2)
                pinchEndTime = Time.time;

            isPinching = false;
        }

        previousTouchCount = currentTouchCount;
    }

    private Vector2 GetPinchZoomScreenFocal(Vector2 pinchMid)
    {
        if (blockController != null)
        {
            Vector3 s = cam.WorldToScreenPoint(blockController.centerPoint);
            return new Vector2(s.x, s.y);
        }

        return zoomAroundPinchMidpoint
            ? pinchMid
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
    }

    private void ApplyOrthographicZoomAtScreenPoint(float fromSize, float toSize, Vector2 screenFocal)
    {
        if (Mathf.Approximately(fromSize, toSize)) return;

        cam.orthographicSize = fromSize;
        float zDist = OrthoScreenToWorldZDistance();
        Vector3 worldBefore = cam.ScreenToWorldPoint(new Vector3(screenFocal.x, screenFocal.y, zDist));
        cam.orthographicSize = toSize;
        Vector3 worldAfter = cam.ScreenToWorldPoint(new Vector3(screenFocal.x, screenFocal.y, zDist));
        Vector3 fix = worldBefore - worldAfter;
        cam.transform.position += new Vector3(fix.x, fix.y * zoomVerticalPositionScale, 0f);
    }

    private float OrthoScreenToWorldZDistance()
    {
        Vector3 o = cam.transform.position;
        Vector3 f = cam.transform.forward;
        if (Mathf.Abs(f.z) > 1e-5f)
            return (gameplayPlaneZ - o.z) / f.z;

        return Mathf.Abs(o.z - gameplayPlaneZ);
    }

    private bool HandlePan()
    {
        if (cam.orthographicSize >= panWhenZoomSmallerThan) return false;

        if (Time.time - pinchEndTime < panAfterPinchCooldown) return false;

        Touch touch = Input.GetTouch(0);
        if (touch.phase != TouchPhase.Moved) return false;

        // Trước khi pan: nếu đang select hoặc các circle còn đang hạ xuống thì chặn pan tới khi xong.
        if (TryClearInputSelectionOrBlock())
        {
            return false;
        }

        float worldWidth = cam.orthographicSize * 2f * cam.aspect;
        float worldHeight = cam.orthographicSize * 2f;
        Vector2 delta = touch.deltaPosition;

        Vector3 move = new Vector3(
            -(delta.x / Mathf.Max(1f, Screen.width)) * worldWidth,
            -(delta.y / Mathf.Max(1f, Screen.height)) * worldHeight,
            0f
        ) * panSensitivity;

        Vector3 next = cam.transform.position + move;
        cam.transform.position = ClampCameraZoomPosition(next);
        return true;
    }

    private Vector3 ClampCameraZoomPosition(Vector3 pos)
    {
        if (cam == null || !_boundaryReady) return pos;

        // minLeft..maxRight, minBottom..maxTop-12 — nội dần về 0 theo zoom (tránh giật khi đổi nhánh if/else cũ).
        float easedMinX = GetEffectiveCameraMinWorldX();
        float easedMaxX = GetEffectiveCameraMaxWorldX();
        float easedMinY = GetEffectiveCameraMinWorldY();
        float easedMaxY = GetEffectiveCameraMaxWorldY();

        pos.x = Mathf.Clamp(pos.x, easedMinX, easedMaxX);
        pos.y = Mathf.Clamp(pos.y, easedMinY, easedMaxY);

        return pos;
    }
    private static Vector3 GetBlockWorldPosition(Block block)
    {
        if (block == null)
            return Vector3.zero;

        Transform t = block.transform;
        if (t.parent != null)
            return t.parent.TransformPoint(t.localPosition);

        return t.position;
    }

    private float GetZoomOutEaseT()
    {
        if (!easeMinYToZeroWhenZoomedOut || cam == null)
            return 0f;

        float t = Mathf.InverseLerp(minOrthoSize, maxOrthoSize, cam.orthographicSize);
        return Mathf.SmoothStep(0f, 1f, t);
    }

    private float GetEffectiveCameraMinWorldY()
    {
        return Mathf.Lerp(_worldDown.y, 0f, GetZoomOutEaseT());
    }

    private float GetEffectiveCameraMinWorldX()
    {
        return Mathf.Lerp(_worldLeft.x, 0f, GetZoomOutEaseT());
    }

    private float GetEffectiveCameraMaxWorldX()
    {
        float minX = GetEffectiveCameraMinWorldX();
        float maxX = Mathf.Lerp(_worldRight.x, 0f, GetZoomOutEaseT());
        return maxX < minX ? minX : maxX;
    }

    private float GetEffectiveCameraMaxWorldY()
    {
        float minY = GetEffectiveCameraMinWorldY();
        float maxY = Mathf.Lerp(_worldUp.y - 12f, 0f, GetZoomOutEaseT());
        return maxY < minY ? minY : maxY;
    }
    private static bool TryClearInputSelectionOrBlock()
    {
        InputController input = GamePlayController.Instance != null
            && GamePlayController.Instance.playerContain != null
                ? GamePlayController.Instance.playerContain.inputController
                : null;
        if (input == null)
        {
            return false;
        }

        return input.IsAnimatingBoardMoves;
    }
    private void UpdateMinimumDownPosition()
    {
        if (minimumDown == null || cam == null)
            return;

        minimumDown.position = CanvasToWorldPoint(minimumDown);
    }

    private Vector3 CanvasToWorldPoint(RectTransform rectTransform)
    {
        Canvas canvas = rectTransform.GetComponentInParent<Canvas>();
        Camera canvasCamera = canvas.worldCamera;

        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(canvasCamera, rectTransform.position);

        RectTransformUtility.ScreenPointToWorldPointInRectangle(
            rectTransform,
            screenPoint,
            canvasCamera,
            out Vector3 worldPoint
        );

        return worldPoint;
    }
    private void AlignBottomToMinimum(Transform anchorRoot, Vector3 bottomLimit, float minimumBottomY)
    {
        float offsetY = minimumBottomY - bottomLimit.y;
        anchorRoot.position += new Vector3(0f, offsetY, 0f);
    }
    float GetTensDigitAsDecimal(float number)
    {
        int tens = ((int)number / 10) % 10;
        return tens / 100f;
    }
    float GetDigitAsDecimal(float number)
    {
        int tens = ((int)number / 10) % 10;
        return tens / 10f;
    }
}