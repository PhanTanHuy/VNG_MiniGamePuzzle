
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class ParkingPlanet : MonoBehaviour
{
    [Header("Initial Parking Animation")]
    [SerializeField] private float initialScaleDuration = 0.5f;
    [SerializeField] private float initialRotationSpeed = 1440f;
    [SerializeField] private float initialRotationDuration = 1.5f;
    [SerializeField] private float initialRadiusDuration = 1.5f;

    private Coroutine initialAnimationCoroutine;
    private Vector2[] targetPositions;
    [Header("Circle Settings")]
    [SerializeField] private float radius = 200f;
    [SerializeField] private float startAngle = 90f;
    [SerializeField] private bool clockwise = true;

    [Header("Rotation Settings")]
    [SerializeField] private bool rotateContinuously = false;
    [SerializeField] private float rotationSpeed = 30f;

    [Header("Physics-like Rotation")]
    [SerializeField] private float forceMultiplier = 2f;
    [SerializeField] private float angularDamping = 2f;
    [SerializeField] private float stopThreshold = 0.1f;
    [SerializeField] private float minTorque = 0.01f;

    [Header("Match Animation")]
    [SerializeField] private float formationDuration = 0.35f;
    [SerializeField] private float orbitDuration = 0.65f;
    [SerializeField] private float orbitRadius = 80f;
    [SerializeField] private float startOrbitSpeed = 180f;
    [SerializeField] private float maxOrbitSpeed = 1080f;
    [SerializeField] private float mergeBounceScale = 1.15f;
    [SerializeField] private float mergeBounceDuration = 0.15f;
    [SerializeField] private float mergeShrinkDuration = 0.2f;

    [Header("Last Parking Warning")]
    [SerializeField] private Color warningColor = Color.red;
    [SerializeField] private float blinkSpeed = 3f;

    private Coroutine warningCoroutine;
    private readonly List<Image> warningImages = new List<Image>();

    private RectTransform rectTransform;
    private RectTransform[] parkingSlots;
    private bool[] parkingOccupied;

    private float angularVelocity;
    private Coroutine rotationCoroutine;

    private readonly List<Planet> parkedPlanets = new List<Planet>();

    public int SlotCount => parkingSlots != null ? parkingSlots.Length : 0;

    public bool IsFull
    {
        get
        {
            if (parkingOccupied == null || parkingOccupied.Length == 0) return false;

            foreach (bool occupied in parkingOccupied)
            {
                if (!occupied) return false;
            }

            return true;
        }
    }

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        InitializeParking();
        CacheTargetPositions();
    }
    private void Start()
    {
        PlayInitialAnimation();
    }
    private void UpdateParkingWarning()
    {
        int availableCount = 0;

        foreach (bool occupied in parkingOccupied)
        {
            if (!occupied)
                availableCount++;
        }

        if (availableCount <= 2 && availableCount > 0)
        {
            List<Image> images = new List<Image>();

            for (int i = 0; i < parkingSlots.Length; i++)
            {
                if (parkingOccupied[i]) continue;

                Image image = parkingSlots[i].GetComponentInChildren<Image>(true);

                if (image != null)
                    images.Add(image);
            }

            StartParkingWarning(images);
        }
        else
        {
            StopParkingWarning();
        }
    }

    private void StartFullParkingWarning()
    {
        List<Image> images = new List<Image>();

        foreach (RectTransform slot in parkingSlots)
        {
            if (slot == null) continue;

            Planet planet = slot.GetComponentInChildren<Planet>(true);

            if (planet == null) continue;

            Image[] planetImages = planet.GetComponentsInChildren<Image>(true);

            foreach (Image image in planetImages)
            {
                if (image != null && !images.Contains(image))
                    images.Add(image);
            }
        }

        StartParkingWarning(images);
    }

    private void StartParkingWarning(List<Image> images)
    {
        StopParkingWarning();

        if (images == null || images.Count == 0) return;

        warningImages.AddRange(images);
        warningCoroutine = StartCoroutine(BlinkWarningImages());
    }

    private IEnumerator BlinkWarningImages()
    {
        while (true)
        {
            float t = Mathf.PingPong(Time.time * blinkSpeed, 1f);
            Color currentColor = Color.Lerp(Color.white, warningColor, t);

            foreach (Image image in warningImages)
            {
                if (image != null)
                    image.color = currentColor;
            }

            yield return null;
        }
    }

    private void StopParkingWarning()
    {
        if (warningCoroutine != null)
        {
            StopCoroutine(warningCoroutine);
            warningCoroutine = null;
        }

        foreach (Image image in warningImages)
        {
            if (image != null)
                image.color = Color.white;
        }

        warningImages.Clear();
    }
    public void PlayInitialAnimation()
    {
        if (initialAnimationCoroutine != null)
            StopCoroutine(initialAnimationCoroutine);

        initialAnimationCoroutine = StartCoroutine(InitialParkingAnimation());
    }

    private IEnumerator InitialParkingAnimation()
    {
        if (parkingSlots == null || parkingSlots.Length == 0)
            yield break;

        int count = parkingSlots.Length;

        // 1. Đưa tất cả ô về tâm và scale từ 0 lên 1
        for (int i = 0; i < count; i++)
        {
            parkingSlots[i].anchoredPosition = Vector2.zero;
            parkingSlots[i].localScale = Vector3.zero;
        }

        float elapsed = 0f;

        while (elapsed < initialScaleDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / initialScaleDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            for (int i = 0; i < count; i++)
                parkingSlots[i].localScale = Vector3.one * smoothT;

            yield return null;
        }

        for (int i = 0; i < count; i++)
            parkingSlots[i].localScale = Vector3.one;

        // 2. Xoay nhanh và từ từ giảm tốc, đồng thời mở rộng bán kính
        float[] angles = new float[count];

        for (int i = 0; i < count; i++)
            angles[i] = Mathf.Atan2(targetPositions[i].y, targetPositions[i].x) * Mathf.Rad2Deg;

        elapsed = 0f;
        float currentRotationAngle = 0f;

        float totalDuration = Mathf.Max(initialRotationDuration, initialRadiusDuration);

        while (elapsed < totalDuration)
        {
            elapsed += Time.deltaTime;

            float rotationT = Mathf.Clamp01(elapsed / initialRotationDuration);
            float radiusT = Mathf.Clamp01(elapsed / initialRadiusDuration);

            float rotationSmoothT = Mathf.SmoothStep(0f, 1f, rotationT);
            float radiusSmoothT = Mathf.SmoothStep(0f, 1f, radiusT);

            float currentSpeed = Mathf.Lerp(initialRotationSpeed, 0f, rotationSmoothT);
            currentRotationAngle += currentSpeed * Time.deltaTime;

            float currentRadius = Mathf.Lerp(0f, radius, radiusSmoothT);

            for (int i = 0; i < count; i++)
            {
                float angle = (angles[i] + currentRotationAngle) * Mathf.Deg2Rad;

                parkingSlots[i].anchoredPosition = new Vector2(
                    Mathf.Cos(angle) * currentRadius,
                    Mathf.Sin(angle) * currentRadius
                );
            }

            yield return null;
        }

        //// 3. Đưa các ô về đúng vị trí cuối cùng
        //for (int i = 0; i < count; i++)
        //    parkingSlots[i].anchoredPosition = targetPositions[i];

        initialAnimationCoroutine = null;
    }
    private void CacheTargetPositions()
    {
        targetPositions = new Vector2[parkingSlots.Length];

        for (int i = 0; i < parkingSlots.Length; i++)
            targetPositions[i] = parkingSlots[i].anchoredPosition;
    }
    public void InitializeParking()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

        int childCount = rectTransform.childCount;

        parkingSlots = new RectTransform[childCount];
        parkingOccupied = new bool[childCount];

        for (int i = 0; i < childCount; i++)
            parkingSlots[i] = rectTransform.GetChild(i) as RectTransform;
    }

    public bool TryGetAvailableSlot(out RectTransform target)
    {
        target = null;

        if (parkingSlots == null) InitializeParking();

        for (int i = 0; i < parkingSlots.Length; i++)
        {
            if (parkingOccupied[i]) continue;

            parkingOccupied[i] = true;
            target = parkingSlots[i];

            UpdateParkingWarning();

            return true;
        }

        Debug.Log("Parking is full!");
        return false;
    }

    public bool OnPlanetParked(Planet planet)
    {
        if (planet == null) return IsFull;

        parkedPlanets.Add(planet);

        LevelVisualEffect.Instance.PlayParticle(LevelVisualEffect.EffectType.Parked, planet.rectTransform.position);
        ShakeCam.Instance.Shake(0.2f, 1f);
        SFXManager.Instance.Play(SFXType.Parked);

        List<Planet> matched = new List<Planet>();

        foreach (Planet p in parkedPlanets)
        {
            if (p.PlanetID == planet.PlanetID)
                matched.Add(p);

            if (matched.Count == 3) break;
        }

        if (matched.Count == 3)
        {
            StopParkingWarning();

            foreach (Planet p in matched)
                ReleaseSlot(p);

            foreach (Planet p in matched)
                parkedPlanets.Remove(p);

            StartCoroutine(MergePlanetsAnimation(matched));

            Debug.Log("Matched 3 planets!");
        }

        if (IsFull)
        {
            StartFullParkingWarning();
            Debug.Log("PARKING FULL - NO MATCH!");
        }

        return IsFull;
    }

    private void ReleaseSlot(Planet planet)
    {
        for (int i = 0; i < parkingSlots.Length; i++)
        {
            if (planet.transform.parent != parkingSlots[i]) continue;

            parkingOccupied[i] = false;
            UpdateParkingWarning();

            return;
        }
    }

    // =====================================================
    // MATCH ANIMATION
    // =====================================================

    private IEnumerator MergePlanetsAnimation(List<Planet> planets)
    {
        List<RectTransform> transforms = new List<RectTransform>();
        List<Vector3> originalScales = new List<Vector3>();
        List<Vector3> originalPositions = new List<Vector3>();
        SFXManager.Instance.Play(SFXType.beforeMatch);
        // 1. Tách hành tinh khỏi các parking slot
        foreach (Planet planet in planets)
        {
            if (planet == null) continue;

            RectTransform planetRect = planet.GetComponent<RectTransform>();
            if (planetRect == null) continue;

            planetRect.SetParent(rectTransform, true);

            transforms.Add(planetRect);
            originalScales.Add(planetRect.localScale);
            originalPositions.Add(planetRect.localPosition);
        }

        if (transforms.Count != 3) yield break;

        // 2. Chọn ngẫu nhiên hướng xoay
        float direction = Random.value < 0.5f ? -1f : 1f;

        // 3. Tính góc ban đầu và góc đích của 3 hành tinh
        float baseAngle = Mathf.Atan2(originalPositions[0].y, originalPositions[0].x) * Mathf.Rad2Deg;

        float[] startAngles = new float[3];
        float[] targetAngles = new float[3];

        for (int i = 0; i < 3; i++)
        {
            startAngles[i] = Mathf.Atan2(originalPositions[i].y, originalPositions[i].x) * Mathf.Rad2Deg;
            targetAngles[i] = baseAngle + direction * 120f * i;
        }

        // 4. Tạo vòng tròn đều dần
        float elapsed = 0f;

        while (elapsed < formationDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / formationDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            for (int i = 0; i < 3; i++)
            {
                float angle = Mathf.LerpAngle(startAngles[i], targetAngles[i], smoothT);
                float initialRadius = new Vector2(originalPositions[i].x, originalPositions[i].y).magnitude;
                float currentRadius = Mathf.Lerp(initialRadius, orbitRadius, smoothT);

                float radian = angle * Mathf.Deg2Rad;

                transforms[i].localPosition = new Vector3(
                    Mathf.Cos(radian) * currentRadius,
                    Mathf.Sin(radian) * currentRadius,
                    originalPositions[i].z
                );
            }

            yield return null;
        }

        // 5. Xoay nhanh dần và hút vào tâm
        elapsed = 0f;

        while (elapsed < orbitDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / orbitDuration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            float currentSpeed = Mathf.Lerp(startOrbitSpeed, maxOrbitSpeed, smoothT);
            float rotationAngle = direction * currentSpeed * elapsed;

            float currentRadius = Mathf.Lerp(orbitRadius, 0f, smoothT);

            for (int i = 0; i < 3; i++)
            {
                float angle = (targetAngles[i] + rotationAngle) * Mathf.Deg2Rad;

                transforms[i].localPosition = new Vector3(
                    Mathf.Cos(angle) * currentRadius,
                    Mathf.Sin(angle) * currentRadius,
                    0f
                );
            }

            yield return null;
        }

        // 6. Chồng cả 3 hành tinh vào tâm
        for (int i = 0; i < 3; i++)
        {
            transforms[i].localPosition = Vector3.zero;
        }

        // 7. Nảy to lên
        yield return ScaleMergeAnimation(transforms, originalScales, 1f, mergeBounceScale, mergeBounceDuration);

        // 8. Thu nhỏ về 0
        yield return ScaleMergeAnimation(transforms, originalScales, mergeBounceScale, 0f, mergeShrinkDuration);

        LevelVisualEffect.Instance.PlayParticle(LevelVisualEffect.EffectType.Matched, rectTransform.position);
        ShakeCam.Instance.Shake(0.35f, 2f);
        SFXManager.Instance.Play(SFXType.Matched);

        // 9. Xóa 3 hành tinh
        foreach (RectTransform planetTransform in transforms)
        {
            if (planetTransform != null)
                Destroy(planetTransform.gameObject);
        }
    }

    private IEnumerator ScaleMergeAnimation(List<RectTransform> transforms, List<Vector3> originalScales, float startMultiplier, float endMultiplier, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.SmoothStep(0f, 1f, t);
            float multiplier = Mathf.Lerp(startMultiplier, endMultiplier, smoothT);

            for (int i = 0; i < transforms.Count; i++)
            {
                if (transforms[i] != null)
                    transforms[i].localScale = originalScales[i] * multiplier;
            }

            yield return null;
        }

        for (int i = 0; i < transforms.Count; i++)
        {
            if (transforms[i] != null)
                transforms[i].localScale = originalScales[i] * endMultiplier;
        }
    }

    // =====================================================
    // CLEAR PARKING
    // =====================================================

    public void ClearParking()
    {
        if (parkingSlots == null) InitializeParking();
        if (initialAnimationCoroutine != null)
        {
            StopCoroutine(initialAnimationCoroutine);
            initialAnimationCoroutine = null;
        }
        StopAllCoroutines();
        rotationCoroutine = null;
        angularVelocity = 0f;

        // Xóa hành tinh đang nằm trong slot
        foreach (RectTransform slot in parkingSlots)
        {
            if (slot == null) continue;

            for (int i = slot.childCount - 1; i >= 0; i--)
                Destroy(slot.GetChild(i).gameObject);
        }

        // Xóa hành tinh đang chạy hiệu ứng merge
        for (int i = rectTransform.childCount - 1; i >= 0; i--)
        {
            Transform child = rectTransform.GetChild(i);

            bool isParkingSlot = false;

            foreach (RectTransform slot in parkingSlots)
            {
                if (child == slot)
                {
                    isParkingSlot = true;
                    break;
                }
            }

            if (!isParkingSlot)
                Destroy(child.gameObject);
        }

        ResetParking();
    }

    public void ResetParking()
    {
        parkedPlanets.Clear();

        if (parkingOccupied == null) return;

        for (int i = 0; i < parkingOccupied.Length; i++)
            parkingOccupied[i] = false;

        UpdateParkingWarning();
    }

    // =====================================================
    // ROTATION
    // =====================================================

    private void Update()
    {
        if (!rotateContinuously) return;

        float direction = clockwise ? -1f : 1f;
        rectTransform.Rotate(0f, 0f, direction * rotationSpeed * Time.deltaTime);
    }

    [ContextMenu("Arrange Circle")]
    public void ArrangeCircle()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

        int childCount = rectTransform.childCount;
        if (childCount == 0) return;

        float angleStep = 360f / childCount;

        for (int i = 0; i < childCount; i++)
        {
            float angle = startAngle + (clockwise ? -1f : 1f) * angleStep * i;
            float radian = angle * Mathf.Deg2Rad;

            float x = Mathf.Cos(radian) * radius;
            float y = Mathf.Sin(radian) * radius;

            RectTransform child = rectTransform.GetChild(i) as RectTransform;
            if (child == null) continue;

            child.anchoredPosition = new Vector2(x, y);
        }
    }

    public void AddSpinForce(Vector2 incomingDirection, Vector2 impactPoint)
    {
        if (rotateContinuously || incomingDirection.sqrMagnitude <= 0.001f) return;

        incomingDirection.Normalize();

        float torque = impactPoint.x * incomingDirection.y - impactPoint.y * incomingDirection.x;
        if (Mathf.Abs(torque) < minTorque) return;

        angularVelocity += torque * forceMultiplier;

        if (rotationCoroutine != null)
        {
            StopCoroutine(rotationCoroutine);
            rotationCoroutine = null;
        }

        rotationCoroutine = StartCoroutine(RotateWithInertia());
    }

    private IEnumerator RotateWithInertia()
    {
        while (Mathf.Abs(angularVelocity) > stopThreshold)
        {
            float rotation = angularVelocity * Time.deltaTime;
            rectTransform.Rotate(0f, 0f, rotation);

            angularVelocity *= Mathf.Exp(-angularDamping * Time.deltaTime);

            yield return null;
        }

        angularVelocity = 0f;
        rotationCoroutine = null;
    }

    public void SetContinuousRotation(bool enabled)
    {
        rotateContinuously = enabled;

        if (enabled)
        {
            angularVelocity = 0f;

            if (rotationCoroutine != null)
            {
                StopCoroutine(rotationCoroutine);
                rotationCoroutine = null;
            }
        }
    }

    private void OnValidate()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

        if (rectTransform != null && rectTransform.childCount > 0)
            ArrangeCircle();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        rotationCoroutine = null;
    }
}
