using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LGH.Runtime
{
    /// <summary>
    /// The row of seed packets above the garden. Choosing one decides what the
    /// next empty plot gets planted with.
    ///
    /// Cells are built at runtime from the catalogue rather than laid out in
    /// the scene, so adding a fifth crop is an asset change and not a scene
    /// edit. The chosen cell is marked by scale AND a tick, never by colour
    /// alone - a colour-blind child has to be able to see which is selected.
    /// </summary>
    public class SeedPicker : MonoBehaviour
    {
        [Header("Cell template pieces")]
        [SerializeField] private RectTransform row;
        [SerializeField] private Sprite cellSprite;
        [SerializeField] private Sprite selectedMarkSprite;

        [Header("Layout")]
        [SerializeField] private Vector2 cellSize = new Vector2(180, 180);
        [SerializeField] private float selectedScale = 1.12f;

        private readonly List<Button> _cells = new List<Button>();
        private readonly List<string> _ids = new List<string>();
        private readonly List<GameObject> _marks = new List<GameObject>();

        private int _selected;

        /// <summary>Raised when the child picks a different seed.</summary>
        public event Action<string> SelectionChanged;

        public string SelectedId => _selected >= 0 && _selected < _ids.Count ? _ids[_selected] : "";

        /// <summary>
        /// Builds one cell per crop and selects <paramref name="preferredId"/>
        /// if it is still a crop we know about, otherwise the first one.
        /// </summary>
        public void Initialise(IReadOnlyList<PlantDefinitionAsset> crops, string preferredId)
        {
            Clear();

            if (crops == null || crops.Count == 0)
            {
                Debug.LogError("[SeedPicker] No crops in the catalogue; nothing to plant.");
                return;
            }

            for (int i = 0; i < crops.Count; i++)
            {
                BuildCell(crops[i], i);
            }

            int index = _ids.IndexOf(preferredId ?? "");
            Select(index >= 0 ? index : 0, notify: false);
        }

        private void Clear()
        {
            foreach (Button cell in _cells)
            {
                if (cell != null) Destroy(cell.gameObject);
            }
            _cells.Clear();
            _ids.Clear();
            _marks.Clear();
        }

        private void BuildCell(PlantDefinitionAsset crop, int index)
        {
            var cellGo = new GameObject($"Seed_{crop.id}", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rect = cellGo.GetComponent<RectTransform>();
            rect.SetParent(row, false);
            rect.sizeDelta = cellSize;

            Image background = cellGo.GetComponent<Image>();
            background.sprite = cellSprite;
            background.type = Image.Type.Sliced;

            var button = cellGo.GetComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;

            // The seed sprite is stage 0 of the crop, so the packet always shows
            // the thing it grows without needing separate icon art.
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.SetParent(rect, false);
            iconRect.anchorMin = new Vector2(0.5f, 1f);
            iconRect.anchorMax = new Vector2(0.5f, 1f);
            iconRect.pivot = new Vector2(0.5f, 1f);
            iconRect.anchoredPosition = new Vector2(0, -14);
            iconRect.sizeDelta = new Vector2(110, 110);

            Image icon = iconGo.GetComponent<Image>();
            icon.sprite = crop.SpriteForStage(crop.StageSpriteCount - 1);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var labelGo = new GameObject("Name", typeof(RectTransform));
            RectTransform labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = new Vector2(0.5f, 0f);
            labelRect.anchorMax = new Vector2(0.5f, 0f);
            labelRect.pivot = new Vector2(0.5f, 0f);
            labelRect.anchoredPosition = new Vector2(0, 12);
            labelRect.sizeDelta = new Vector2(cellSize.x - 16, 40);

            var label = labelGo.AddComponent<TextMeshProUGUI>();
            label.text = crop.displayName;
            label.fontSize = 26;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.22f, 0.28f, 0.20f);
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;

            var markGo = new GameObject("Chosen", typeof(RectTransform), typeof(Image));
            RectTransform markRect = markGo.GetComponent<RectTransform>();
            markRect.SetParent(rect, false);
            markRect.anchorMin = new Vector2(1f, 1f);
            markRect.anchorMax = new Vector2(1f, 1f);
            markRect.pivot = new Vector2(1f, 1f);
            markRect.anchoredPosition = new Vector2(-4, -4);
            markRect.sizeDelta = new Vector2(56, 56);

            Image mark = markGo.GetComponent<Image>();
            mark.sprite = selectedMarkSprite;
            mark.preserveAspect = true;
            mark.raycastTarget = false;

            int captured = index;
            // The sound belongs to the press, not to Select. Initialise calls
            // Select to restore the seed the child last chose, and that must
            // not chirp on every boot.
            button.onClick.AddListener(() =>
            {
                AudioManager.Play(SoundId.UiSeed);
                Select(captured, notify: true);
            });

            _cells.Add(button);
            _ids.Add(crop.id);
            _marks.Add(markGo);
        }

        public void Select(int index, bool notify = true)
        {
            if (index < 0 || index >= _cells.Count) return;

            _selected = index;

            for (int i = 0; i < _cells.Count; i++)
            {
                bool chosen = i == _selected;
                if (_cells[i] != null)
                    _cells[i].transform.localScale = Vector3.one * (chosen ? selectedScale : 1f);
                if (_marks[i] != null)
                    _marks[i].SetActive(chosen);
            }

            if (notify) SelectionChanged?.Invoke(SelectedId);
        }
    }
}
