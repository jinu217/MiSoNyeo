using TMPro;
using UnityEngine;

namespace MiSoNyeo
{
    /// <summary>이미지가 들어갈 자리. 이미지가 없으면 임시 이미지 위에 넣어야 할 이미지의 이름을 보여준다.</summary>
    public class ImageSlot : MonoBehaviour
    {
        [SerializeField] SpriteRenderer image;
        [SerializeField] TMP_Text label;
        [SerializeField] Sprite placeholder;

        [Tooltip("켜져 있으면 자리를 꽉 채우고, 꺼져 있으면 이미지 전체가 보이게 맞춘다.")]
        [SerializeField] bool cover;

        [Tooltip("자리 밖으로 넘친 이미지를 잘라야 할 때만 연결한다.")]
        [SerializeField] SpriteMask mask;

        [Tooltip("배경이 투명한 이미지 뒤를 가려야 할 때만 연결한다.")]
        [SerializeField] SpriteRenderer backdrop;

        [Tooltip("0보다 크면 자리가 넓어지거나 좁아져도 이미지를 이 높이로 유지하고, 기준점(얼굴)을 자리 가운데에 둔다.")]
        [SerializeField] float fixedHeight;

        [SerializeField] Vector2 size;

        public SpriteRenderer Image => image;

        public void Show(Sprite sprite, string imageName)
        {
            image.sprite = sprite ? sprite : placeholder;
            label.text = imageName;
            label.enabled = !sprite;
            Resize(size);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>자리는 그대로 두고 이미지만 옆으로 민다.</summary>
        public void Nudge(float x)
        {
            Resize(size);
            image.transform.localPosition += new Vector3(x, 0);
            label.transform.localPosition = new Vector3(x, 0);
        }

        public void Resize(Vector2 newSize)
        {
            size = newSize;
            label.rectTransform.sizeDelta = size;
            if (mask) mask.transform.localScale = size / (Vector2)mask.sprite.bounds.size;
            if (backdrop) backdrop.transform.localScale = size / (Vector2)backdrop.sprite.bounds.size;

            if (fixedHeight > 0 && image.sprite != placeholder)
            {
                image.transform.localScale = Vector2.one * (fixedHeight / image.sprite.bounds.size.y);
                image.transform.localPosition = Vector3.zero;
                return;
            }

            var scale = size / (Vector2)image.sprite.bounds.size;
            // 임시 이미지는 비율과 상관없이 자리 전체를 표시한다.
            if (image.sprite != placeholder) scale = Vector2.one * (cover ? Mathf.Max(scale.x, scale.y) : Mathf.Min(scale.x, scale.y));
            image.transform.localScale = scale;

            // 스프라이트의 기준점(얼굴)을 가운데에 두되, 자리에 빈틈이 생기지 않는 만큼만 옮긴다.
            var center = image.sprite.bounds.center * scale;
            var spare = Vector2.Max(Vector2.zero, image.sprite.bounds.size * scale - size) / 2;
            image.transform.localPosition = Vector2.Max(-spare, Vector2.Min(spare, center)) - center;
        }
    }
}
