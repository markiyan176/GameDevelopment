using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class HoverOutline : MonoBehaviour
{
    [Header("Умови та візуал")]
    [Tooltip("Якщо вказано предмет, взаємодія з'явиться тільки коли гравець тримає його в руках")]
    public PickableItem RequiredItem;

    [Tooltip("Необов'язково: матеріал обводки. Залиш порожнім, якщо потрібна лише іконка руки")]
    public Material OutlineMaterial;

    private static bool _suppressAllHover;
    private static readonly HashSet<HoverOutline> _highlightedOutlines = new HashSet<HoverOutline>();

    public static bool SuppressAllHover
    {
        get => _suppressAllHover;
        set
        {
            if (_suppressAllHover == value) return;
            _suppressAllHover = value;

            if (_suppressAllHover)
            {
                var activeList = new List<HoverOutline>(_highlightedOutlines);
                foreach (HoverOutline outline in activeList)
                {
                    if (outline != null)
                        outline.SetHighlighted(false);
                }
            }
        }
    }

    public bool IsHighlighted { get; private set; }

    private readonly Dictionary<Renderer, Material[]> _originalMaterials = new Dictionary<Renderer, Material[]>();
    private readonly List<Renderer> _overlayRenderers = new List<Renderer>();
    private Renderer[] _renderers;

    private void Start()
    {
        _renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer rend in _renderers)
        {
            if (rend == null) continue;

            Material[] mats = rend.sharedMaterials;
            if (mats.Length > 1 && OutlineMaterial != null && rend.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null)
            {
                // Для об'єктів із кількома матеріалами створюємо дублікат рендерера для обводки всіх сабмешів
                GameObject overlayObj = new GameObject("OutlineOverlay");
                overlayObj.transform.SetParent(rend.transform, false);
                overlayObj.layer = rend.gameObject.layer;

                MeshFilter overlayMf = overlayObj.AddComponent<MeshFilter>();
                overlayMf.sharedMesh = mf.sharedMesh;

                MeshRenderer overlayMr = overlayObj.AddComponent<MeshRenderer>();
                Material[] outlineMats = new Material[mf.sharedMesh.subMeshCount];
                for (int i = 0; i < outlineMats.Length; i++)
                    outlineMats[i] = OutlineMaterial;

                overlayMr.sharedMaterials = outlineMats;
                overlayMr.shadowCastingMode = ShadowCastingMode.Off;
                overlayMr.receiveShadows = false;
                overlayMr.enabled = false;

                _overlayRenderers.Add(overlayMr);
            }
            else
            {
                _originalMaterials[rend] = mats;
            }
        }
    }

    public void SetHighlighted(bool highlighted)
    {
        if (highlighted && (!enabled || _suppressAllHover)) return;
        if (IsHighlighted == highlighted) return;
        IsHighlighted = highlighted;

        if (highlighted)
            _highlightedOutlines.Add(this);
        else
            _highlightedOutlines.Remove(this);

        if (OutlineMaterial == null) return;

        foreach (Renderer overlay in _overlayRenderers)
        {
            if (overlay != null)
                overlay.enabled = highlighted;
        }

        foreach (KeyValuePair<Renderer, Material[]> pair in _originalMaterials)
        {
            Renderer rend = pair.Key;
            Material[] origMats = pair.Value;
            if (rend == null) continue;

            if (highlighted)
            {
                Material[] newMats = new Material[origMats.Length + 1];
                origMats.CopyTo(newMats, 0);
                newMats[origMats.Length] = OutlineMaterial;
                rend.sharedMaterials = newMats;
            }
            else
            {
                rend.sharedMaterials = origMats;
            }
        }
    }

    private void OnDisable()
    {
        if (IsHighlighted)
            SetHighlighted(false);
    }
}