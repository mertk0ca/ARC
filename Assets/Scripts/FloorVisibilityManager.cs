using System.Collections.Generic;
using UnityEngine;

public class FloorVisibilityManager : MonoBehaviour
{
    public enum FloorZone
    {
        Floor1 = 1,
        Stairs = 2,
        Floor2 = 3
    }

    [System.Serializable]
    public class FloorGroup
    {
        public string label = "Kat Mobilyalarý";

        [Tooltip("Gizlenecek/gösterilecek mobilyalarýn ana objelerini (parent) buraya sürükle.")]
        public List<GameObject> furnitureRoots = new List<GameObject>();

        [HideInInspector] public List<Renderer> cachedRenderers = new List<Renderer>();
        [HideInInspector] public bool? lastVisibleState = null;
    }

    [Header("Kamera ve Kat Ayarlarý")]
    [Tooltip("Boþ býrakýlýrsa Camera.main kullanýlýr.")]
    public Camera targetCamera;

    [Tooltip("Bu Y deðerinin altý 1. kat kabul edilir (merdiven alt baþlangýcý).")]
    public float floor1MaxY = 1.0f;

    [Tooltip("Bu Y deðerinin üstü 2. kat kabul edilir (merdiven üst bitiþi / 2. kat zemini).")]
    public float floor2MinY = 2.8f;

    [Tooltip("Eþik geçiþlerinde ani gidip gelmeyi önlemek için tolerans (metre).")]
    public float hysteresisMargin = 0.15f;

    [Header("Ýsteðe Baðlý Merdiven Alaný (Trigger)")]
    [Tooltip("Doldurulursa kameranýn bu Box Collider içinde olmasý da merdiven sayýlýr.")]
    public Collider stairsZoneCollider;

    [Header("Performans Ayarlarý")]
    [Tooltip("Gizlenen objelerin gölge üretmesini de kapatýr.")]
    public bool disableShadowsWhenHidden = true;

    [Header("Kat Gruplarý")]
    public FloorGroup floor1Group = new FloorGroup { label = "1. Kat" };
    public FloorGroup floor2Group = new FloorGroup { label = "2. Kat" };

    private Transform _camTransform;
    private FloorZone _currentZone = FloorZone.Floor1;
    private bool _hasInitializedZone = false;

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera != null)
        {
            _camTransform = targetCamera.transform;
        }

        CacheGroupRenderers(floor1Group);
        CacheGroupRenderers(floor2Group);
    }

    private void Start()
    {
        if (_camTransform != null)
        {
            _currentZone = DetermineZone(_camTransform.position, FloorZone.Floor1);
            _hasInitializedZone = true;
            ApplyVisibilityForZone(_currentZone, force: true);
        }
    }

    private void LateUpdate()
    {
        if (_camTransform == null)
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null) _camTransform = targetCamera.transform;
            if (_camTransform == null) return;
        }

        FloorZone detectedZone = DetermineZone(_camTransform.position, _currentZone);

        if (!_hasInitializedZone || detectedZone != _currentZone)
        {
            _currentZone = detectedZone;
            _hasInitializedZone = true;
            ApplyVisibilityForZone(_currentZone, force: false);
        }
    }

    private FloorZone DetermineZone(Vector3 camPos, FloorZone current)
    {
        if (stairsZoneCollider != null && stairsZoneCollider.bounds.Contains(camPos))
        {
            return FloorZone.Stairs;
        }

        float y = camPos.y;
        float lowThreshold = floor1MaxY;
        float highThreshold = floor2MinY;

        if (current == FloorZone.Floor1)
        {
            lowThreshold += hysteresisMargin;
        }
        else if (current == FloorZone.Floor2)
        {
            highThreshold -= hysteresisMargin;
        }

        if (y <= lowThreshold)
        {
            return FloorZone.Floor1;
        }

        if (y >= highThreshold)
        {
            return FloorZone.Floor2;
        }

        return FloorZone.Stairs;
    }

    private void CacheGroupRenderers(FloorGroup group)
    {
        group.cachedRenderers.Clear();
        if (group.furnitureRoots == null) return;

        for (int i = 0; i < group.furnitureRoots.Count; i++)
        {
            GameObject root = group.furnitureRoots[i];
            if (root == null) continue;

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                if (renderers[r] != null && !group.cachedRenderers.Contains(renderers[r]))
                {
                    group.cachedRenderers.Add(renderers[r]);
                }
            }
        }
    }

    private void ApplyVisibilityForZone(FloorZone zone, bool force)
    {
        bool showFloor1 = (zone == FloorZone.Floor1) || (zone == FloorZone.Stairs);
        bool showFloor2 = (zone == FloorZone.Floor2) || (zone == FloorZone.Stairs);

        SetGroupVisible(floor1Group, showFloor1, force);
        SetGroupVisible(floor2Group, showFloor2, force);
    }

    private void SetGroupVisible(FloorGroup group, bool visible, bool force)
    {
        if (!force && group.lastVisibleState.HasValue && group.lastVisibleState.Value == visible)
        {
            return;
        }

        group.lastVisibleState = visible;

        for (int i = 0; i < group.cachedRenderers.Count; i++)
        {
            Renderer rend = group.cachedRenderers[i];
            if (rend == null) continue;

            rend.enabled = visible;

            if (disableShadowsWhenHidden)
            {
                rend.shadowCastingMode = visible
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }

    [ContextMenu("Refresh Renderer Cache")]
    public void RefreshRendererCache()
    {
        CacheGroupRenderers(floor1Group);
        CacheGroupRenderers(floor2Group);
        if (_camTransform != null)
        {
            ApplyVisibilityForZone(_currentZone, force: true);
        }
    }
}