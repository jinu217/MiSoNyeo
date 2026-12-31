using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MiSoNyeo
{
    /// <summary>마우스 커서를 깃펜으로 바꾸고, 클릭한 자리에 원형 문양을 띄운다.</summary>
    public class QuillPointer : MonoBehaviour
    {
        [SerializeField] Image quill;
        [SerializeField] Sprite normalSprite;
        [SerializeField] Sprite hoverSprite;
        [SerializeField] Sprite lockedSprite;
        [Tooltip("화면 전체를 덮는 대화창 버튼. 버튼 위로 치지 않는다. 대화창이 없는 씬에서는 비워 둔다.")]
        [SerializeField] Button dialogue;
        [SerializeField] SoundPlayer sound;

        [Header("클릭 문양")]
        [Tooltip("꺼 둔 원본. 클릭할 때마다 복제한다.")]
        [SerializeField] Image sigil;
        [SerializeField] float sigilTime = 0.5f;
        [SerializeField] float sigilAngle = 180f;

        readonly List<RaycastResult> hits = new();
        PointerEventData pointerData;
        Selectable hovered;

        /// <summary>연출 중이라 입력을 받지 않는 상태. 음량 설정은 연출 중에도 쓸 수 있다.</summary>
        public bool Locked { get; set; }

        void OnDisable() => Cursor.visible = true;

        void Update()
        {
            // 웹에서는 첫 씬이 열린 뒤 엔진이 커서를 다시 켜므로 한 번만 숨기면 타이틀에 커서가 두 개 보인다.
            Cursor.visible = false;

            var mouse = Mouse.current;
            quill.enabled = mouse != null;
            if (mouse == null) return;

            // Screen Space - Overlay 캔버스라 화면 좌표를 그대로 쓴다.
            var position = mouse.position.ReadValue();
            quill.transform.position = position;
            var button = FindSelectable(position);
            if (Locked && button && !button.GetComponentInParent<VolumePanel>()) button = null;
            if (button && button != hovered) sound.Play(Sfx.ButtonHover);
            hovered = button;
            quill.sprite = button ? hoverSprite : Locked ? lockedSprite : normalSprite;
            if (mouse.leftButton.wasPressedThisFrame) StartCoroutine(ShowSigil(position));
        }

        Selectable FindSelectable(Vector2 position)
        {
            pointerData ??= new PointerEventData(EventSystem.current);
            pointerData.position = position;
            EventSystem.current.RaycastAll(pointerData, hits);
            if (hits.Count == 0) return null;

            var selectable = hits[0].gameObject.GetComponentInParent<Selectable>();
            return selectable && selectable.IsInteractable() && selectable != dialogue ? selectable : null;
        }

        IEnumerator ShowSigil(Vector2 position)
        {
            var image = Instantiate(sigil, position, Quaternion.identity, sigil.transform.parent);
            image.transform.localScale = Vector3.zero;
            image.gameObject.SetActive(true);
            for (var time = 0f; time < sigilTime; time += Time.unscaledDeltaTime)
            {
                var t = time / sigilTime;
                image.transform.localScale = Vector3.one * (1 - (1 - t) * (1 - t));
                image.transform.localRotation = Quaternion.Euler(0, 0, -sigilAngle * t);
                image.color = new Color(1, 1, 1, 1 - t * t * t);
                yield return null;
            }
            Destroy(image.gameObject);
        }
    }
}
